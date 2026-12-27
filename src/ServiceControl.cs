using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace RiverCheck
{
    public enum ServiceState
    {
        Ready, Protected, Shared, Dependent, Denied, Unsupported, Changed,
        Vpn, Pending, Stopped, Failed, Unknown
    }

    public sealed class ServiceTarget
    {
        public string Name = "", DisplayName = "", Path = "";
        public int Pid;
        public long Started;
        public ServiceState State = ServiceState.Unknown;
    }

    // SCM records are separate from process eligibility. Never end a service's
    // process, start services, change their configuration, or stop dependents.
    public static class ServiceControl
    {
        const StringComparison IgnoreCase = StringComparison.OrdinalIgnoreCase;
        const uint Own = 0x10, Shared = 0x20, Running = 4, Stopped = 1, StopPending = 3;
        const uint AcceptStop = 1, ServiceActive = 1, StopControl = 1;
        const uint ManagerConnect = 1, ManagerEnumerate = 4;
        const uint ReadConfig = 1, ReadStatus = 4, EnumerateDependents = 8, StopRight = 0x20;
        const uint QueryLimited = 0x1000, Synchronize = 0x100000;
        const int AccessDenied = 5, MoreData = 234;
        static int busy;

        static readonly Regex Protected = new Regex(
            @"codex|sandbox|windows|microsoft|security|antivirus|firewall|defender|remote|accessibility|network|anti[- ]?cheat|poker|rivercheck",
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
        static readonly Regex Tunnel = new Regex(
            @"vpn|wireguard|mullvad|sota[ _-]?(connect|tunnel)|prox(y|ies)",
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        // Each entry binds a fixed SCM name to an executable and an embedded
        // Authenticode publisher. An editable catalog or display name cannot
        // grant stop rights. Only optional search, metrics and lighting tools.
        static bool Utility(string key, string file, string publisher)
        {
            if (String.IsNullOrEmpty(key) || String.IsNullOrEmpty(file)) return false;
            string image;
            string[] vendors;
            switch (key.ToLowerInvariant())
            {
                case "everything": case "everything 1.5a": case "everything (1.5a)":
                    image = "Everything.exe";
                    vendors = new[] { "voidtools Pty Ltd", "voidtools", "David Carpenter" };
                    break;
                case "listaryservice": case "listary service":
                    image = "ListaryService.exe";
                    vendors = new[] { "Bopsoft" };
                    break;
                case "fvsvc":
                    image = "nvfvsdksvc_x64.exe";
                    vendors = new[] { "NVIDIA Corporation" };
                    break;
                case "presentmonservice":
                    image = "PresentMonService.exe";
                    vendors = new[] { "Intel Corporation" };
                    break;
                case "razer chroma sdk service": case "rzsdkservice":
                    image = "RzSDKService.exe";
                    vendors = new[] { "Razer Inc.", "Razer USA Ltd." };
                    break;
                default: return false;
            }
            return String.Equals(file, image, IgnoreCase) &&
                (publisher == null || vendors.Contains(publisher, StringComparer.OrdinalIgnoreCase));
        }

        // Ready here means it is worth inspecting this single service. The
        // public scan never marks it ready until all native checks also pass.
        internal static ServiceState Candidate(ServiceTarget s, Proc p, uint type, uint status,
            uint accepted, uint flags, bool shared)
        {
            if (s == null || p == null || s.Pid <= 4 || s.Pid != p.Pid ||
                String.IsNullOrWhiteSpace(s.Name) || String.IsNullOrWhiteSpace(p.Name))
                return ServiceState.Unknown;
            string labels = s.Name + " " + s.DisplayName + " " + p.Name + " " + p.Product;
            if (Rules.IsVpn(p) || String.Equals(s.Name, "MullvadVPN", IgnoreCase) ||
                String.Equals(s.Name, "SotaConnectDaemon", IgnoreCase)) return ServiceState.Vpn;
            if (Rules.IsRoom(p) || Protected.IsMatch(labels) || Tunnel.IsMatch(labels) || flags != 0 ||
                labels.Any(c => Char.IsControl(c) || Char.GetUnicodeCategory(c) ==
                    System.Globalization.UnicodeCategory.Format)) return ServiceState.Protected;
            if (shared || (type & Shared) != 0) return ServiceState.Shared;
            if (type != Own) return ServiceState.Protected;
            if (status != Running) return status == StopPending ? ServiceState.Pending : ServiceState.Unsupported;
            if ((accepted & AcceptStop) == 0 || !Utility(s.Name, p.Name + ".exe", null))
                return ServiceState.Unsupported;
            return ServiceState.Ready;
        }

        static bool UnderProgramFiles(string path, Environment.SpecialFolder folder)
        {
            string root = Environment.GetFolderPath(folder);
            return !String.IsNullOrEmpty(root) && path.StartsWith(root.TrimEnd('\\') + "\\", IgnoreCase);
        }

        internal static bool TrustedUtility(string key, string path, ExecutableInfo info)
        {
            if (info == null || info.Signature != "valid" || String.IsNullOrEmpty(info.Publisher) ||
                String.IsNullOrWhiteSpace(path) || path.Length < 7 || path.Length >= 260 || path.IndexOf('/') >= 0 ||
                path.IndexOf(':', 2) >= 0 || path.IndexOf('\\') != 2 || !path.EndsWith(".exe", IgnoreCase))
                return false;
            if (!UnderProgramFiles(path, Environment.SpecialFolder.ProgramFiles) &&
                !UnderProgramFiles(path, Environment.SpecialFolder.ProgramFilesX86)) return false;
            if (path.IndexOfAny(Path.GetInvalidPathChars()) >= 0 ||
                !String.Equals(path, Path.GetFullPath(path), IgnoreCase)) return false;
            string metadata = path + " " + info.Product + " " + info.Description;
            if (Protected.IsMatch(metadata) || Tunnel.IsMatch(metadata)) return false;
            var file = Path.GetFileName(path);
            if (!Utility(key, file, info.Publisher)) return false;
            string title = info.Product + " " + info.Description;
            switch (file.ToLowerInvariant())
            {
                case "everything.exe": return title.IndexOf("Everything", IgnoreCase) >= 0;
                case "listaryservice.exe": return title.IndexOf("Listary", IgnoreCase) >= 0;
                case "nvfvsdksvc_x64.exe": return title.IndexOf("FrameView", IgnoreCase) >= 0;
                case "presentmonservice.exe": return title.IndexOf("PresentMon", IgnoreCase) >= 0;
                case "rzsdkservice.exe": return title.IndexOf("Chroma SDK", IgnoreCase) >= 0;
                default: return false;
            }
        }

        // Compare the configured image against the actual process path. Never
        // pass the configured command line to a shell or store it in a snapshot.
        internal static bool MatchesConfig(string command, string path, uint serviceType,
            uint startType, uint errorControl)
        {
            if (serviceType != Own || (startType != 2 && startType != 3) || errorControl > 1 ||
                String.IsNullOrWhiteSpace(path) || String.IsNullOrEmpty(command)) return false;
            string image = command[0] == '"' ? "\"" + path + "\"" : path;
            return command.StartsWith(image, IgnoreCase) &&
                (command.Length == image.Length || command[image.Length] == ' ' || command[image.Length] == '\t');
        }

        internal static bool SameInstance(ServiceTarget a, ServiceTarget b)
        {
            return a != null && b != null && a.State == ServiceState.Ready && b.State == ServiceState.Ready &&
                a.Pid > 4 && a.Pid == b.Pid && a.Started > 0 && a.Started == b.Started &&
                !String.IsNullOrWhiteSpace(a.Name) && String.Equals(a.Name, b.Name, IgnoreCase) &&
                !String.IsNullOrEmpty(a.Path) && String.Equals(a.Path, b.Path, IgnoreCase) &&
                String.Equals(a.DisplayName, b.DisplayName, StringComparison.Ordinal);
        }

        internal static ServiceState Outcome(int expected, int current, uint state)
        {
            if (current != 0 && current != expected) return ServiceState.Changed;
            if (state == Stopped) return current == 0 ? ServiceState.Stopped : ServiceState.Unknown;
            return state == StopPending || state == Running ? ServiceState.Pending : ServiceState.Changed;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Status
        {
            public uint Type, State, Accepted, Error, SpecificError, Checkpoint, WaitHint;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct ProcessStatus
        {
            public Status Service;
            public int Pid;
            public uint Flags;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct ServiceRow
        {
            public IntPtr Name, Label;
            public ProcessStatus Current;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct ServiceConfig
        {
            public uint Type, StartType, ErrorControl;
            public IntPtr Command, Group;
            public uint Tag;
            public IntPtr Dependencies, Account, Label;
        }
        sealed class ServiceHandle : SafeHandleZeroOrMinusOneIsInvalid
        {
            public ServiceHandle() : base(true) {}
            protected override bool ReleaseHandle() { return CloseServiceHandle(handle); }
        }

        [DllImport("advapi32", SetLastError = true, ExactSpelling = true)]
        static extern ServiceHandle OpenSCManagerW(IntPtr machine, IntPtr database, uint access);
        [DllImport("advapi32", SetLastError = true, CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern ServiceHandle OpenServiceW(ServiceHandle manager, string name, uint access);
        [DllImport("advapi32")] static extern bool CloseServiceHandle(IntPtr handle);
        [DllImport("advapi32", SetLastError = true, ExactSpelling = true)]
        static extern bool EnumServicesStatusExW(ServiceHandle manager, int level, uint type, uint state,
            IntPtr buffer, int size, out int needed, out int count, ref int resume, IntPtr group);
        [DllImport("advapi32", SetLastError = true)]
        static extern bool QueryServiceStatusEx(ServiceHandle service, int level, out ProcessStatus status,
            int size, out int needed);
        [DllImport("advapi32", SetLastError = true, ExactSpelling = true)]
        static extern bool QueryServiceConfigW(ServiceHandle service, IntPtr buffer, int size, out int needed);
        [DllImport("advapi32", SetLastError = true, ExactSpelling = true)]
        static extern bool EnumDependentServicesW(ServiceHandle service, uint state, IntPtr buffer, int size,
            out int needed, out int count);
        [DllImport("advapi32", SetLastError = true)]
        static extern bool ControlService(ServiceHandle service, uint control, out Status result);
        [DllImport("kernel32", SetLastError = true)]
        static extern SafeProcessHandle OpenProcess(uint rights, bool inherit, int pid);
        [DllImport("kernel32")] static extern uint WaitForSingleObject(SafeProcessHandle process, uint timeout);
        [DllImport("kernel32")] static extern bool GetProcessTimes(SafeProcessHandle process, out long created,
            out long exited, out long kernel, out long user);
        [DllImport("kernel32", CharSet = CharSet.Unicode, ExactSpelling = true)]
        static extern bool QueryFullProcessImageNameW(SafeProcessHandle process, uint flags, StringBuilder path, ref int size);
        [DllImport("kernel32")] static extern bool IsProcessCritical(SafeProcessHandle process, out bool critical);
        [DllImport("kernel32")] static extern bool GetProcessInformation(SafeProcessHandle process, int kind,
            out uint value, int size);
        [DllImport("kernel32")] static extern bool ProcessIdToSessionId(int pid, out int session);

        sealed class Entry
        {
            internal ServiceTarget Target;
            internal ProcessStatus Status;
        }

        // Enumerate the local SCM once. Status and names are sufficient for
        // most rows. Skip the PID-less inactive records and reject partial sets.
        static List<Entry> Enumerate(ServiceHandle manager)
        {
            const int bytes = 256 * 1024;
            int stride = Marshal.SizeOf(typeof(ServiceRow));
            var records = new List<Entry>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var buffer = Marshal.AllocHGlobal(bytes);
            try
            {
                int resume = 0;
                for (int page = 0; page < 16; ++page)
                {
                    int count, needed;
                    bool done = EnumServicesStatusExW(manager, 0, Own | Shared, ServiceActive, buffer, bytes,
                        out needed, out count, ref resume, IntPtr.Zero);
                    if ((!done && (Marshal.GetLastWin32Error() != MoreData || resume == 0 || count == 0)) ||
                        count < 0 || count > bytes / stride) return null;
                    for (int n = 0; n < count; ++n)
                    {
                        var entry = (ServiceRow)Marshal.PtrToStructure(IntPtr.Add(buffer, n * stride), typeof(ServiceRow));
                        if (entry.Current.Pid <= 4) continue;
                        var key = Marshal.PtrToStringUni(entry.Name);
                        if (String.IsNullOrEmpty(key) || !seen.Add(key)) return null;
                        records.Add(new Entry {
                            Status = entry.Current,
                            Target = new ServiceTarget { Name = key, Pid = entry.Current.Pid,
                                DisplayName = Marshal.PtrToStringUni(entry.Label) ?? key }
                        });
                    }
                    if (done) return records;
                }
                return null;
            }
            finally { Marshal.FreeHGlobal(buffer); }
        }

        static ServiceState NativeError()
        {
            switch (Marshal.GetLastWin32Error())
            {
                case AccessDenied: return ServiceState.Denied;
                case 1051: return ServiceState.Dependent;
                case 1053: case 1061: return ServiceState.Pending;
                case 1060: case 1062: case 1072: return ServiceState.Changed;
                default: return ServiceState.Failed;
            }
        }

        static ServiceState ReadConfiguration(ServiceHandle service, string path)
        {
            const int bytes = 8192;
            var config = Marshal.AllocHGlobal(bytes);
            try
            {
                int needed;
                if (!QueryServiceConfigW(service, config, bytes, out needed)) return NativeError();
                var current = (ServiceConfig)Marshal.PtrToStructure(config, typeof(ServiceConfig));
                return MatchesConfig(Marshal.PtrToStringUni(current.Command), path, current.Type,
                    current.StartType, current.ErrorControl) ? ServiceState.Ready : ServiceState.Unsupported;
            }
            finally { Marshal.FreeHGlobal(config); }
        }

        static ServiceState CheckLive(ServiceHandle service, SafeProcessHandle process, int pid)
        {
            if (WaitForSingleObject(process, 0) != 258) return ServiceState.Changed;
            uint protection;
            bool critical;
            if (!IsProcessCritical(process, out critical) || critical ||
                !GetProcessInformation(process, 7, out protection, 4) || protection != 0xfffffffe)
                return ServiceState.Protected;
            int needed, count;
            if (!EnumDependentServicesW(service, ServiceActive, IntPtr.Zero, 0, out needed, out count))
                return Marshal.GetLastWin32Error() == MoreData ? ServiceState.Dependent : NativeError();
            if (count != 0) return ServiceState.Dependent;
            ProcessStatus current;
            if (!QueryServiceStatusEx(service, 0, out current, Marshal.SizeOf(typeof(ProcessStatus)), out needed))
                return NativeError();
            return current.Pid == pid && current.Service.Type == Own && current.Flags == 0 &&
                current.Service.State == Running && (current.Service.Accepted & AcceptStop) != 0 ?
                ServiceState.Ready : ServiceState.Changed;
        }

        // Both modes require the exact rights a stop would need. A read-only
        // scan only opens and closes handles. No commands or elevation prompts.
        static ServiceState Inspect(ServiceHandle manager, ServiceTarget target, ServiceTarget confirmed)
        {
            using (var service = OpenServiceW(manager, target.Name, ReadConfig | ReadStatus | EnumerateDependents | StopRight))
            {
                if (service.IsInvalid) return NativeError();
                using (var process = OpenProcess(QueryLimited | Synchronize, false, target.Pid))
                {
                    if (process.IsInvalid) return NativeError();
                    int session;
                    if (!ProcessIdToSessionId(target.Pid, out session) || session != 0) return ServiceState.Protected;
                    long created, exited, kernel, user;
                    if (!GetProcessTimes(process, out created, out exited, out kernel, out user) ||
                        created <= 0 || exited != 0) return ServiceState.Changed;
                    var image = new StringBuilder(512);
                    int size = image.Capacity;
                    if (!QueryFullProcessImageNameW(process, 0, image, ref size)) return ServiceState.Unknown;
                    string path = image.ToString();
                    if (!Utility(target.Name, Path.GetFileName(path), null) || !Engine.IsLocalFile(path))
                        return ServiceState.Unsupported;
                    var config = ReadConfiguration(service, path);
                    if (config != ServiceState.Ready) return config;
                    var info = ExecutableInfo.Read(path, Path.GetFileNameWithoutExtension(path));
                    if (!TrustedUtility(target.Name, path, info)) return ServiceState.Unsupported;
                    target.Path = path;
                    target.Started = DateTime.FromFileTimeUtc(created).Ticks;
                    if (confirmed == null) return CheckLive(service, process, target.Pid);

                    target.State = ServiceState.Ready;
                    if (!SameInstance(target, confirmed)) return ServiceState.Changed;
                    if (Engine.ClientStarted()) return ServiceState.Protected;
                    var live = CheckLive(service, process, target.Pid);
                    if (live != ServiceState.Ready) return live;
                    Status reply;
                    if (!ControlService(service, StopControl, out reply)) return NativeError();
                    for (int i = 0; i < 10; i++)
                    {
                        int needed;
                        ProcessStatus current;
                        if (!QueryServiceStatusEx(service, 0, out current,
                            Marshal.SizeOf(typeof(ProcessStatus)), out needed)) return ServiceState.Unknown;
                        var outcome = Outcome(target.Pid, current.Pid, current.Service.State);
                        if (outcome != ServiceState.Pending) return outcome;
                        Thread.Sleep(200);
                    }
                    return ServiceState.Pending;
                }
            }
        }

        // null means we could not enumerate SCM. An empty list is a successful
        // scan with no active service PIDs matching these process rows.
        public static List<ServiceTarget> Scan(List<Proc> items)
        {
            if (items == null) return null;
            var result = new List<ServiceTarget>();
            try
            {
                var map = items.ToDictionary(p => p.Pid);
                if (map.Count == 0) return result;
                using (var manager = OpenSCManagerW(IntPtr.Zero, IntPtr.Zero, ManagerConnect | ManagerEnumerate))
                {
                    if (manager.IsInvalid) return null;
                    var entries = Enumerate(manager);
                    if (entries == null) return null;
                    var count = entries.GroupBy(e => e.Target.Pid).ToDictionary(g => g.Key, g => g.Count());
                    foreach (var row in entries)
                    {
                        var target = row.Target;
                        Proc p;
                        if (!map.TryGetValue(target.Pid, out p)) continue;
                        var status = row.Status.Service;
                        target.State = Candidate(target, p, status.Type, status.State, status.Accepted,
                            row.Status.Flags, count[target.Pid] > 1);
                        if (target.State == ServiceState.Ready)
                        {
                            try { target.State = Inspect(manager, target, null); }
                            catch (Exception) { target.State = ServiceState.Unknown; }
                        }
                        result.Add(target);
                    }
                }
                return result;
            }
            catch (Exception) { return null; }
        }

        // Called off the UI thread after a separate confirmation. Never retry
        // or turn an SCM failure into forced process termination.
        public static ServiceState Stop(ServiceTarget selected)
        {
            if (selected == null || selected.State != ServiceState.Ready || selected.Pid <= 4 ||
                selected.Started <= 0 || String.IsNullOrEmpty(selected.Path)) return ServiceState.Unsupported;
            if (Interlocked.CompareExchange(ref busy, 1, 0) != 0) return ServiceState.Pending;
            try
            {
                var confirmed = new ServiceTarget { Name = selected.Name, DisplayName = selected.DisplayName,
                    Started = selected.Started, Path = selected.Path, Pid = selected.Pid, State = selected.State };
                if (!Utility(confirmed.Name, Path.GetFileName(confirmed.Path), null)) return ServiceState.Unsupported;
                if (Engine.ClientStarted()) return ServiceState.Protected;
                using (var manager = OpenSCManagerW(IntPtr.Zero, IntPtr.Zero, ManagerConnect | ManagerEnumerate))
                {
                    if (manager.IsInvalid) return NativeError();
                    var entries = Enumerate(manager);
                    if (entries == null) return ServiceState.Unknown;
                    var hits = entries.Where(e => e.Target.Pid == confirmed.Pid).ToList();
                    if (hits.Count > 1) return ServiceState.Shared;
                    if (hits.Count == 0 || !String.Equals(hits[0].Target.Name, confirmed.Name, IgnoreCase))
                        return ServiceState.Changed;
                    var row = hits[0];
                    var process = new Proc { Pid = confirmed.Pid, Name = Path.GetFileNameWithoutExtension(confirmed.Path) };
                    var status = row.Status.Service;
                    var state = Candidate(row.Target, process, status.Type, status.State, status.Accepted, row.Status.Flags, false);
                    if (state != ServiceState.Ready) return state;
                    return Inspect(manager, row.Target, confirmed);
                }
            }
            catch (Exception) { return ServiceState.Failed; }
            finally { Interlocked.Exchange(ref busy, 0); }
        }
    }
}
