using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32.SafeHandles;

namespace RiverCheck
{
    // All operations are read-only. Names and PIDs come from a system snapshot.
    // Extra information is optional. Missing access never removes a row.
    public static class Engine
    {
        const int QueryLimitedInformation = 0x1000;
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct Entry
        {
            public uint Size, Usage;
            public int Pid;
            public IntPtr Heap;
            public uint Module, Threads;
            public int Parent, Priority;
            public uint Flags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string File;
        }
        [DllImport("kernel32", SetLastError = true)]
        static extern SafeFileHandle CreateToolhelp32Snapshot(int flags, int pid);
        [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool Process32FirstW(SafeFileHandle snapshot, ref Entry entry);
        [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool Process32NextW(SafeFileHandle snapshot, ref Entry entry);
        [DllImport("kernel32")] static extern SafeProcessHandle OpenProcess(int access, bool inherit, int pid);
        [DllImport("kernel32")] static extern bool ProcessIdToSessionId(int pid, out int session);
        [DllImport("kernel32")] static extern bool GetProcessTimes(SafeProcessHandle h, out long created,
            out long exited, out long kernel, out long user);
        [DllImport("kernel32", CharSet = CharSet.Unicode)]
        static extern bool QueryFullProcessImageName(SafeProcessHandle h, int flags, StringBuilder path, ref int length);
        [DllImport("advapi32")] static extern bool OpenProcessToken(SafeProcessHandle h, int access, out SafeFileHandle token);
        [DllImport("advapi32")] static extern bool GetTokenInformation(SafeFileHandle token, int kind, out int value, int size, out int written);
        [DllImport("kernel32")] static extern bool GetExitCodeProcess(SafeProcessHandle h, out uint result);
        [DllImport("kernel32")] static extern bool IsProcessCritical(SafeProcessHandle h, out bool critical);
        delegate bool WindowVisitor(IntPtr hwnd, IntPtr state);
        [DllImport("user32")] static extern bool EnumWindows(WindowVisitor visit, IntPtr state);
        [DllImport("user32")] static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32")] static extern bool IsWindowEnabled(IntPtr hwnd);
        [DllImport("user32")] static extern IntPtr GetWindow(IntPtr hwnd, int command);
        [DllImport("user32")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out int pid);
        const int WindowOwner = 4;

        static readonly int Self = Process.GetCurrentProcess().Id;
        static readonly int Session = Process.GetCurrentProcess().SessionId;
        static readonly string WindowsFolder = Environment.GetFolderPath(Environment.SpecialFolder.Windows) + "\\";
        static readonly Regex SystemHost = new Regex(
            @"^(?:system|registry|smss|winlogon|wininit|csrss|dwm|svchost|services|lsass|fontdrvhost|conhost|explorer|runtimebroker|sihost|taskhostw|dllhost|audiodg|searchhost|shellexperiencehost|startmenuexperiencehost)$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        static readonly Regex PythonDll = new Regex(@"\A(?:lib)?python(?:[0-9]+(?:\.[0-9]+)*)?(?:t|w|_d)?\.dll\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        static readonly Regex RelevantDll = new Regex(
            @"^(?:autohotkey(?:32|64)?|autoitx3(?:_x64)?|graphics-hook(?:32|64)|obs(?:32|64|-frontend-api|-outputs)?|discordhook(?:64)?|gameoverlayrenderer(?:64)?|nvspcap(?:64)?|rtsshooks(?:64)?|overwolf(?:overlay|helper)?(?:32|64)?|fraps(?:32|64)?|hand2note|h2n(?:hud|host)?|jurojin|pokertracker4hud|teamviewer_desktop|onnxruntime|llama|libllama)\.dll$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        static readonly Regex Tunnel = new Regex(@"tun[0-9]|sing-tun|wintun|wireguard|tap-windows|vpn|amnezia|mullvad|tailscale|cloudflare warp",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        // Keep any visible window for reporting. A close target must be the
        // only visible, unowned top-level window, and must be enabled.
        internal static void RecordWindow(Proc p, IntPtr hwnd, uint thread, bool unowned, bool enabled)
        {
            p.HasWindow = true;
            if (!unowned) return;
            p.WindowCount++;
            bool single = p.WindowCount == 1 && enabled && hwnd != IntPtr.Zero && thread != 0;
            p.WindowHandle = single ? hwnd : IntPtr.Zero;
            p.WindowThread = single ? thread : 0;
        }

        // Called once on fresh rows, including a single fresh probe immediately
        // before a close request. Do not read titles or send window messages.
        internal static void CaptureWindows(IEnumerable<Proc> items)
        {
            var rows = items.ToDictionary(p => p.Pid);
            bool complete = EnumWindows(delegate(IntPtr hwnd, IntPtr state)
            {
                if (!IsWindowVisible(hwnd)) return true;
                int pid;
                uint thread = GetWindowThreadProcessId(hwnd, out pid);
                Proc row;
                if (thread != 0 && rows.TryGetValue(pid, out row))
                    RecordWindow(row, hwnd, thread, GetWindow(hwnd, WindowOwner) == IntPtr.Zero, IsWindowEnabled(hwnd));
                return true;
            }, IntPtr.Zero);
            if (!complete)
                foreach (var row in rows.Values)
                {
                    row.WindowCount = -1;
                    row.WindowHandle = IntPtr.Zero;
                    row.WindowThread = 0;
                }
        }

        static List<Proc> Names()
        {
            var rows = new List<Proc>();
            using (var list = CreateToolhelp32Snapshot(2, 0))
            {
                var e = new Entry { Size = (uint)Marshal.SizeOf(typeof(Entry)) };
                if (list.IsInvalid || !Process32FirstW(list, ref e)) throw new Win32Exception();
                do
                {
                    if (e.Pid == Self) continue;
                    var name = e.File ?? "";
                    if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                        name = name.Substring(0, name.Length - 4);
                    rows.Add(new Proc { Pid = e.Pid, Name = name, ParentPid = e.Parent });
                } while (Process32NextW(list, ref e));
                int error = Marshal.GetLastWin32Error();
                if (error != 18) throw new Win32Exception(error); // ERROR_NO_MORE_FILES
            }
            return rows;
        }

        static void ReadIdentity(Proc p, SecurityIdentifier user)
        {
            int session;
            if (p.Pid <= 4 || Rules.IsRoom(p) || SystemHost.IsMatch(p.Name) ||
                Session <= 0 || !ProcessIdToSessionId(p.Pid, out session) || session != Session) return;
            using (var h = OpenProcess(QueryLimitedInformation, false, p.Pid))
            {
                if (h.IsInvalid) return;
                int size = 1024;
                var path = new StringBuilder(size);
                if (!QueryFullProcessImageName(h, 0, path, ref size)) return;
                p.Path = path.ToString();
                if (Rules.IsRoom(p) || p.Path.StartsWith(WindowsFolder, StringComparison.OrdinalIgnoreCase)) return;
                long start, exit, kernel, cpu;
                if (!GetProcessTimes(h, out start, out exit, out kernel, out cpu) || start <= 0 || exit != 0) return;
                p.Started = DateTime.FromFileTimeUtc(start).Ticks;
                uint result;
                if (!GetExitCodeProcess(h, out result)) return;
                if (result != 259) { p.Exiting = true; return; }
                SafeFileHandle token;
                if (!OpenProcessToken(h, 8, out token)) return;
                using (token)
                using (var owner = new WindowsIdentity(token.DangerousGetHandle()))
                {
                    p.Owned = user != null && user.Equals(owner.User);
                    int elevated, written;
                    bool critical;
                    p.Restricted = !GetTokenInformation(token, 20, out elevated, 4, out written) ||
                        written != 4 || elevated != 0 || !IsProcessCritical(h, out critical) || critical;
                }
            }
        }

        // A parent is only a hint. Discard stale PIDs and links outside this user's session.
        internal static void ValidateParents(List<Proc> items)
        {
            var map = new Dictionary<int, Proc>();
            foreach (var p in items) map[p.Pid] = p;
            foreach (var p in items)
            {
                Proc parent;
                if (!p.Owned || p.Pid == p.ParentPid || !map.TryGetValue(p.ParentPid, out parent) ||
                    !parent.Owned || parent.Started <= 0 || parent.Started >= p.Started ||
                    Rules.IsRoom(p) || Rules.IsRoom(parent)) p.ParentPid = 0;
            }
        }

        // Do not follow junctions, cloud placeholders, UNC paths or mapped shares.
        internal static bool IsLocalFile(string path)
        {
            if (String.IsNullOrEmpty(path) || path.Length < 4 || path.Length >= 260 ||
                !Regex.IsMatch(path, @"^[A-Za-z]:\\") || path.IndexOf(':', 2) >= 0) return false;
            try
            {
                if (!String.Equals(path, Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase)
                    || new DriveInfo(path.Substring(0, 3)).DriveType != DriveType.Fixed) return false;
                const FileAttributes skip = FileAttributes.ReparsePoint | FileAttributes.Offline |
                    (FileAttributes)0x40000 | (FileAttributes)0x400000;
                int end = 2;
                do
                {
                    end = path.IndexOf('\\', end + 1);
                    var part = end < 0 ? path : path.Substring(0, end);
                    if ((File.GetAttributes(part) & skip) != 0) return false;
                } while (end >= 0);
                return true;
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (System.Security.SecurityException) { }
            catch (Win32Exception) { }
            catch (ArgumentException) { }
            catch (NotSupportedException) { }
            catch (BadImageFormatException) { }
            return false;
        }

        internal static string ProductName(string path)
        {
            return IsLocalFile(path) ? ExecutableInfo.ReadVersion(path).Product : "";
        }

        static string NetworkStatus()
        {
            try
            {
                int count = NetworkInterface.GetAllNetworkInterfaces().Count(n =>
                    n.OperationalStatus == OperationalStatus.Up &&
                    (n.NetworkInterfaceType == NetworkInterfaceType.Ppp || Tunnel.IsMatch(n.Name + " " + n.Description)));
                return count == 0 ? "Активных VPN-адаптеров по известным признакам не видно."
                    : "Активных адаптеров с признаками VPN — " + count + ".";
            }
            catch (NetworkInformationException) { return "Состояние VPN-адаптеров неизвестно."; }
        }

        internal static string[] FilterModules(IEnumerable<string> names)
        {
            return names.Where(n => !String.IsNullOrEmpty(n) && n.Length <= 80 && !n.Any(Char.IsControl) &&
                (PythonDll.IsMatch(n) || RelevantDll.IsMatch(n)))
                .Distinct(StringComparer.OrdinalIgnoreCase).OrderByDescending(n => PythonDll.IsMatch(n))
                .ThenBy(n => n, StringComparer.OrdinalIgnoreCase).Take(16).ToArray();
        }

        static void ReadModules(Snapshot snap, HashSet<string> localFiles)
        {
            if (snap.RoomOpen) return;
            var guard = Stopwatch.StartNew();
            bool first = true;
            foreach (var p in snap.Items.Where(x => x.Owned && localFiles.Contains(x.Path)))
            {
                // Recheck the system list during a slow scan. Never inspect a known client.
                if (first || guard.ElapsedMilliseconds >= 100)
                {
                    if (Names().Any(Rules.IsRoom))
                    {
                        snap.RoomOpen = true;
                        snap.ModulesRead = 0;
                        foreach (var row in snap.Items) { row.Python = false; row.Modules = new string[0]; }
                        return;
                    }
                    first = false;
                    guard.Restart();
                }
                try
                {
                    using (var process = Process.GetProcessById(p.Pid))
                    {
                        if (process.StartTime.ToUniversalTime().Ticks != p.Started) continue;
                        var modules = process.Modules;
                        if (modules.Count == 0) continue;
                        p.Modules = FilterModules(modules.Cast<ProcessModule>().Select(m => m.ModuleName));
                        p.Python = p.Modules.Any(PythonDll.IsMatch);
                        snap.ModulesRead++;
                    }
                }
                catch (Win32Exception) { }
                catch (ArgumentException) { }
                catch (InvalidOperationException) { }
                catch (UnauthorizedAccessException) { }
                catch (System.Security.SecurityException) { }
            }
        }

        internal static bool ClientStarted() { return Names().Any(Rules.IsRoom); }

        public static Snapshot Scan()
        {
            var snap = new Snapshot { At = DateTime.Now };
            snap.Items.AddRange(Names());
            CaptureWindows(snap.Items);
            var products = new Dictionary<string, ExecutableInfo>(StringComparer.OrdinalIgnoreCase);
            var local = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var me = WindowsIdentity.GetCurrent())
            {
                var user = me.User;
                foreach (var p in snap.Items)
                {
                    try { ReadIdentity(p, user); }
                    catch (UnauthorizedAccessException) { }
                    catch (System.Security.SecurityException) { }
                    catch (ArgumentException) { }
                    catch (Win32Exception) { }
                    if (Rules.IsRoom(p)) { snap.RoomOpen = true; continue; }
                    if (!p.Owned || !p.Path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) continue;
                    ExecutableInfo details;
                    if (!products.TryGetValue(p.Path, out details))
                    {
                        details = ExecutableInfo.Read(p.Path, p.Name);
                        if (details != null) local.Add(p.Path);
                        products[p.Path] = details;
                    }
                    if (details == null) continue;
                    p.Product = details.Product;
                    p.Description = details.Description;
                    p.Company = details.Company;
                    p.Publisher = details.Publisher;
                    p.Signature = details.Signature;
                    if (Rules.IsRoom(p)) snap.RoomOpen = true;
                }
            }
            ValidateParents(snap.Items);
            ReadModules(snap, local);
            snap.Network = NetworkStatus();
            return snap;
        }
    }

    // Product, company and description are self-reported version resources. The
    // publisher is taken separately from the signer selected by Windows.
    internal sealed class ExecutableInfo
    {
        internal string Product = "", Description = "", Company = "", Publisher = "", Signature = "unknown";
        static readonly Dictionary<string, ExecutableInfo> Cache =
            new Dictionary<string, ExecutableInfo>(StringComparer.OrdinalIgnoreCase);
        long changed, length;
        DateTime expires;

        [StructLayout(LayoutKind.Sequential)]
        struct BasicInfo
        {
            public long Creation, Access, Write, Change;
            public uint Attributes;
        }
        [DllImport("kernel32")]
        static extern bool GetFileInformationByHandleEx(SafeFileHandle h, int kind, out BasicInfo info, int size);
        [DllImport("kernel32", CharSet = CharSet.Unicode)]
        static extern uint GetFinalPathNameByHandle(SafeFileHandle h, StringBuilder path, uint size, uint flags);

        static string Clean(string s)
        {
            return new string((s ?? "").Where(c => !Char.IsControl(c) &&
                Char.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.Format).Take(160).ToArray()).Trim();
        }

        internal static ExecutableInfo ReadVersion(string path)
        {
            var info = new ExecutableInfo();
            try
            {
                var v = FileVersionInfo.GetVersionInfo(path);
                info.Product = Clean(v.ProductName);
                info.Description = Clean(v.FileDescription);
                info.Company = Clean(v.CompanyName);
            }
            catch (Exception) { } // Malformed, missing or inaccessible resource.
            return info;
        }

        // Caller has excluded network paths and reparse points. Pin the disk file
        // while checking it. Cache only for this app session and a short interval.
        internal static ExecutableInfo Read(string path, string name)
        {
            if (!Engine.IsLocalFile(path) || !path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ||
                Rules.IsRoom(new Proc { Name = name, Path = path })) return null;
            try
            {
                using (var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    var handle = file.SafeFileHandle;
                    var finalPath = new StringBuilder(512);
                    uint n = GetFinalPathNameByHandle(handle, finalPath, (uint)finalPath.Capacity, 0);
                    if (n == 0 || n >= finalPath.Capacity || !String.Equals(finalPath.ToString(), @"\\?\" + path,
                        StringComparison.OrdinalIgnoreCase)) return null;
                    BasicInfo stat;
                    bool cacheable = GetFileInformationByHandleEx(handle, 0, out stat, Marshal.SizeOf(typeof(BasicInfo)))
                        && stat.Change > 0;
                    DateTime now = DateTime.UtcNow;
                    long size = file.Length;
                    ExecutableInfo info;
                    lock (Cache)
                    {
                        if (cacheable && Cache.TryGetValue(path, out info) && info.changed == stat.Change &&
                            info.length == size && now < info.expires) return info;
                    }
                    info = ReadVersion(path);
                    if (Rules.IsRoom(new Proc { Name = name, Path = path, Product = info.Product })) return info;
                    try { info.Verify(path, handle); }
                    catch (Exception) { info.Signature = "unknown"; info.Publisher = ""; }
                    if (cacheable)
                    {
                        info.changed = stat.Change;
                        info.length = size;
                        info.expires = now.AddSeconds(90);
                        lock (Cache)
                        {
                            if (Cache.Count >= 256) Cache.Clear();
                            Cache[path] = info;
                        }
                    }
                    return info;
                }
            }
            catch (Exception) { return null; } // Access denied, missing file, replacement or unsupported path.
        }

        [StructLayout(LayoutKind.Sequential)]
        struct TrustFile
        {
            public uint Size;
            public IntPtr Path, Handle, Subject;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct TrustData
        {
            public uint Size;
            public IntPtr Policy, Client;
            public uint UserInterface, Revocation, Choice;
            public IntPtr File;
            public uint Action;
            public IntPtr State, Url;
            public uint Flags, Context;
            public IntPtr Settings;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct ProviderCertificateHeader
        {
            public uint Size;
            public IntPtr Certificate;
        }
        [DllImport("wintrust.dll", ExactSpelling = true, SetLastError = true)]
        static extern int WinVerifyTrust(IntPtr hwnd, ref Guid action, ref TrustData data);
        [DllImport("wintrust.dll")] static extern IntPtr WTHelperProvDataFromStateData(IntPtr state);
        [DllImport("wintrust.dll")] static extern IntPtr WTHelperGetProvSignerFromChain(IntPtr data, uint index, bool counter, uint counterIndex);
        [DllImport("wintrust.dll")] static extern IntPtr WTHelperGetProvCertFromChain(IntPtr signer, uint index);
        [DllImport("crypt32.dll", CharSet = CharSet.Unicode)]
        static extern uint CertGetNameString(IntPtr cert, uint type, uint flags, IntPtr typeData, StringBuilder text, uint size);

        static string Signer(IntPtr state)
        {
            if (state == IntPtr.Zero) return "";
            var provider = WTHelperProvDataFromStateData(state);
            if (provider == IntPtr.Zero) return "";
            var signer = WTHelperGetProvSignerFromChain(provider, 0, false, 0);
            if (signer == IntPtr.Zero) return "";
            var cert = WTHelperGetProvCertFromChain(signer, 0);
            if (cert == IntPtr.Zero || Marshal.ReadInt32(cert) < Marshal.SizeOf(typeof(ProviderCertificateHeader))) return "";
            var header = (ProviderCertificateHeader)Marshal.PtrToStructure(cert, typeof(ProviderCertificateHeader));
            if (header.Certificate == IntPtr.Zero) return "";
            var display = new StringBuilder(512);
            return CertGetNameString(header.Certificate, 4, 0, IntPtr.Zero, display, (uint)display.Capacity) > 1
                ? Clean(display.ToString()) : "";
        }

        internal static string TrustStatus(int code, int error)
        {
            const int NoSignature = unchecked((int)0x800B0100);
            if (code == 0) return "valid";
            if (code == NoSignature && (error == NoSignature || error == unchecked((int)0x800B0003)
                || error == unchecked((int)0x800B0001))) return "unsigned";
            if (code == unchecked((int)0x80070005) || code == unchecked((int)0x80070002))
                return "unknown"; // Access denied or file no longer present.
            return "unverified";
        }

        // Embedded Authenticode only. No catalog search, network retrieval or UI.
        // https://learn.microsoft.com/windows/win32/api/wintrust/ns-wintrust-wintrust_data
        void Verify(string path, SafeFileHandle handle)
        {
            const uint CacheOnlyUrlRetrieval = 0x1000, DisableMd2Md4 = 0x2000, CheckChainExceptRoot = 0x80;
            var action = new Guid("00AAC56B-CD44-11D0-8CC2-00C04FC295EE");
            var data = new TrustData {
                Size = (uint)Marshal.SizeOf(typeof(TrustData)), UserInterface = 2, Choice = 1, Action = 1,
                Flags = CacheOnlyUrlRetrieval | DisableMd2Md4 | CheckChainExceptRoot
            };
            var file = new TrustFile { Size = (uint)Marshal.SizeOf(typeof(TrustFile)), Handle = handle.DangerousGetHandle() };
            try
            {
                file.Path = Marshal.StringToHGlobalUni(path);
                data.File = Marshal.AllocHGlobal((int)file.Size);
                Marshal.StructureToPtr(file, data.File, false);
                try
                {
                    int code = WinVerifyTrust(new IntPtr(-1), ref action, ref data);
                    int error = Marshal.GetLastWin32Error();
                    Signature = TrustStatus(code, error);
                    if (Signature == "valid" || Signature == "unverified") Publisher = Signer(data.State);
                }
                finally
                {
                    data.Action = 2; // WTD_STATEACTION_CLOSE releases the provider state.
                    WinVerifyTrust(new IntPtr(-1), ref action, ref data);
                }
            }
            finally
            {
                if (data.File != IntPtr.Zero) Marshal.FreeHGlobal(data.File);
                if (file.Path != IntPtr.Zero) Marshal.FreeHGlobal(file.Path);
                GC.KeepAlive(handle);
            }
        }
    }
}
