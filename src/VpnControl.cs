using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace RiverCheck
{
    public enum VpnState { Connected, Disconnected, Unknown, Changed, Pending, Unsupported, Denied, Failed, Blocked }

    // These records stay in the explicit VPN check. They never enter reports or the process catalog.
    public sealed class VpnTarget
    {
        public string Name, Provider;
        public VpnState State;
        internal DateTime CheckedUtc;
        internal IntPtr Handle;
        internal Guid Entry, Connection;
        internal int Daemon;
        internal long Started;
        internal string Revision;
    }

    // Use only after an explicit request, on a worker thread. Standard VPN interfaces
    // only: no adapter changes, firewall changes, service stops, or account access.
    public static class VpnControl
    {
        const string Windows = "Windows", Mullvad = "Mullvad", MullvadName = "Mullvad VPN";
        const StringComparison IgnoreCase = StringComparison.OrdinalIgnoreCase;
        static int busy;

        static VpnTarget Summary(string provider, VpnState state)
        {
            return new VpnTarget {
                Provider = provider, State = state,
                Name = provider == Windows ? "Windows VPN" : provider == Mullvad ? MullvadName : "Sota Connect"
            };
        }

        public static List<VpnTarget> Scan()
        {
            var targets = new List<VpnTarget>();
            if (Interlocked.CompareExchange(ref busy, 1, 0) != 0)
                return new List<VpnTarget> { Summary(Windows, VpnState.Pending) };
            try
            {
                if (Engine.ClientStarted()) return new List<VpnTarget> { Summary(Windows, VpnState.Blocked) };
                var native = ReadWindows();
                if (native == null) targets.Add(Summary(Windows, VpnState.Unknown));
                else targets.AddRange(native);
                if (File.Exists(CliPath)) targets.Add(ReadMullvad());
                if (File.Exists(Path.Combine(Programs, @"SotaConnect\SotaVPN.exe")))
                    targets.Add(Summary("Sota", VpnState.Unsupported));
                return targets;
            }
            catch (Exception) { return new List<VpnTarget> { Summary(Windows, VpnState.Unknown) }; }
            finally { Interlocked.Exchange(ref busy, 0); }
        }

        // Called after a separate confirmation for this one connection. Never fall
        // back to another target, retry the mutation, or launch a shell.
        public static VpnState Disconnect(VpnTarget selected)
        {
            if (!Fresh(selected)) return VpnState.Changed;
            if (Interlocked.CompareExchange(ref busy, 1, 0) != 0) return VpnState.Blocked;
            try
            {
                if (Engine.ClientStarted()) return VpnState.Blocked;
                if (selected.Provider == Windows) return DisconnectWindows(selected);
                if (selected.Provider == Mullvad) return DisconnectMullvad(selected);
                return VpnState.Unsupported;
            }
            catch (UnauthorizedAccessException) { return VpnState.Denied; }
            catch (Exception) { return VpnState.Unknown; }
            finally { Interlocked.Exchange(ref busy, 0); }
        }

        internal static bool Fresh(VpnTarget target)
        {
            if (target == null || target.State != VpnState.Connected || !SafeName(target.Name)) return false;
            var age = DateTime.UtcNow - target.CheckedUtc;
            return age >= TimeSpan.Zero && age < TimeSpan.FromMinutes(2);
        }

        internal static bool Matches(VpnTarget a, VpnTarget b)
        {
            if (!Fresh(a) || !Fresh(b) || a.Name != b.Name || a.Provider != b.Provider) return false;
            if (a.Provider == Windows)
                return a.Handle != IntPtr.Zero && a.Handle == b.Handle && a.Entry != Guid.Empty &&
                    a.Entry == b.Entry && a.Connection != Guid.Empty && a.Connection == b.Connection;
            if (a.Provider == Mullvad)
                return a.Name == MullvadName && a.Daemon > 4 && a.Daemon == b.Daemon &&
                    a.Started > 0 && a.Started == b.Started && !String.IsNullOrEmpty(a.Revision) &&
                    a.Revision == b.Revision;
            return false;
        }

        static bool SafeName(string name)
        {
            return !String.IsNullOrWhiteSpace(name) && name.Length <= 256 && name == name.Trim() &&
                !name.Any(c => Char.IsControl(c) || Char.GetUnicodeCategory(c) == UnicodeCategory.Format);
        }

        // ras.h uses 4-byte packing even on x64. Skip device paths, phone numbers and addresses.
        [StructLayout(LayoutKind.Sequential, Pack = 4, CharSet = CharSet.Unicode)]
        internal struct RasConnection
        {
            internal int Size;
            internal IntPtr Handle;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 257)] internal string Name;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 17)] internal string DeviceType;
            [StructLayout(LayoutKind.Sequential, Size = (129 + 260) * 2)]
            struct UnusedNames { }
            UnusedNames names;
            uint subEntry;
            internal Guid Entry;
            internal uint Flags;
            long luid;
            internal Guid Connection;
        }

        [StructLayout(LayoutKind.Explicit, Size = 608)]
        internal struct RasStatus
        {
            [FieldOffset(0)] internal int Size;
            [FieldOffset(4)] internal int State;
            [FieldOffset(8)] internal int Error;
            [FieldOffset(604)] internal int Substate;
        }

        [DllImport("rasapi32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern int RasEnumConnectionsW(IntPtr buffer, ref int bytes, out int count);
        [DllImport("rasapi32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern int RasGetConnectStatusW(IntPtr handle, ref RasStatus status);
        [DllImport("rasapi32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern int RasHangUpW(IntPtr handle);

        internal static VpnState WindowsPolicy(RasConnection row, RasStatus status)
        {
            const uint allUsers = 1, ownerKnown = 4, ownerMatches = 8;
            const int connected = 0x2000;
            if (!String.Equals(row.DeviceType, "vpn", IgnoreCase) || !SafeName(row.Name))
                return VpnState.Unsupported;
            if ((row.Flags & (allUsers | ownerKnown | ownerMatches)) != (ownerKnown | ownerMatches))
                return VpnState.Denied;
            if (row.Handle == IntPtr.Zero || row.Entry == Guid.Empty || row.Connection == Guid.Empty ||
                status.Error != 0) return VpnState.Unknown;
            return status.State == connected && (status.Substate == 0 || status.Substate == connected)
                ? VpnState.Connected : VpnState.Pending;
        }

        static int Status(IntPtr handle, out RasStatus status)
        {
            status = new RasStatus { Size = Marshal.SizeOf(typeof(RasStatus)) };
            return RasGetConnectStatusW(handle, ref status);
        }

        static List<VpnTarget> ReadWindows()
        {
            const int limit = 128;
            int size = Marshal.SizeOf(typeof(RasConnection));
            if (IntPtr.Size != 8 || size != 1388) return null;
            int bytes = size * limit, count;
            IntPtr data = Marshal.AllocHGlobal(bytes);
            try
            {
                Marshal.WriteInt32(data, size);
                if (RasEnumConnectionsW(data, ref bytes, out count) != 0 || count < 0 || count > limit ||
                    bytes < count * size) return null;
                var result = new List<VpnTarget>();
                bool otherOwner = false;
                for (int i = 0; i < count; i++)
                {
                    var row = (RasConnection)Marshal.PtrToStructure(IntPtr.Add(data, i * size), typeof(RasConnection));
                    if (!String.Equals(row.DeviceType, "vpn", IgnoreCase)) continue;
                    var state = WindowsPolicy(row, new RasStatus());
                    if (state == VpnState.Denied) { otherOwner = true; continue; }
                    if (state == VpnState.Unsupported) { result.Add(Summary(Windows, state)); continue; }
                    RasStatus status;
                    if (row.Handle == IntPtr.Zero || Status(row.Handle, out status) != 0)
                        state = VpnState.Unknown;
                    else state = WindowsPolicy(row, status);
                    result.Add(new VpnTarget { Name = row.Name, Provider = Windows, State = state,
                        Handle = row.Handle, Entry = row.Entry, Connection = row.Connection, CheckedUtc = DateTime.UtcNow });
                }
                if (otherOwner) result.Add(Summary(Windows, VpnState.Denied));
                MarkAmbiguous(result);
                return result;
            }
            catch (Exception) { return null; }
            finally { Marshal.FreeHGlobal(data); }
        }

        internal static void MarkAmbiguous(List<VpnTarget> rows)
        {
            foreach (var row in rows)
                if (row.State == VpnState.Connected &&
                    rows.Count(t => String.Equals(t.Name, row.Name, IgnoreCase) || t.Handle == row.Handle ||
                        t.Connection == row.Connection) != 1) row.State = VpnState.Unsupported;
        }

        static VpnState DisconnectWindows(VpnTarget selected)
        {
            var rows = ReadWindows();
            if (rows == null) return VpnState.Unknown;
            if (!rows.Any(t => Matches(selected, t))) return VpnState.Changed;
            if (Engine.ClientStarted()) return VpnState.Blocked;
            RasStatus status;
            if (!Fresh(selected) || Status(selected.Handle, out status) != 0 || status.State != 0x2000 ||
                status.Error != 0 || (status.Substate != 0 && status.Substate != 0x2000)) return VpnState.Changed;
            int code = RasHangUpW(selected.Handle);
            if (code != 0) return code == 5 ? VpnState.Denied : code == 6 ? VpnState.Changed : VpnState.Failed;
            // RasHangUp is asynchronous. Only ERROR_INVALID_HANDLE plus a clean
            // re-enumeration without the entry confirms the requested disconnection.
            for (int i = 0; i < 15; i++)
            {
                Thread.Sleep(120);
                code = Status(selected.Handle, out status);
                if (code == 6) return WindowsOutcome(selected, ReadWindows());
                if (code != 0) return VpnState.Unknown;
            }
            return VpnState.Pending;
        }

        internal static VpnState WindowsOutcome(VpnTarget selected, List<VpnTarget> after)
        {
            if (after == null || after.Any(t => t.Entry == Guid.Empty)) return VpnState.Unknown;
            return after.Any(t => t.Entry == selected.Entry || t.Handle == selected.Handle ||
                t.Connection == selected.Connection || String.Equals(t.Name, selected.Name, IgnoreCase))
                ? VpnState.Changed : VpnState.Disconnected;
        }

        static readonly string Programs = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        static readonly string Resources = Path.Combine(Programs, @"Mullvad VPN\resources");
        static readonly string CliPath = Path.Combine(Resources, "mullvad.exe");
        static readonly string DaemonPath = Path.Combine(Resources, "mullvad-daemon.exe");

        internal static bool Official(ExecutableInfo info, string description)
        {
            return info != null && info.Signature == "valid" && info.Publisher == "Mullvad VPN AB" &&
                info.Product == MullvadName && info.Description == description;
        }

        internal static bool ServiceMatches(string command, string account, string type, string state)
        {
            if (account != "LocalSystem" || type != "Own Process" || state != "Running") return false;
            string path = "\"" + DaemonPath + "\" --run-as-service";
            return String.Equals(command, path, IgnoreCase) || String.Equals(command, path + " -v", IgnoreCase);
        }

        // The daemon runs as SYSTEM. Query only its local service registration
        // and process identity. No process handle or elevated access is needed.
        static ManagementObjectSearcher LocalQuery(string query)
        {
            return new ManagementObjectSearcher(@"root\cimv2", query,
                new EnumerationOptions { Timeout = TimeSpan.FromSeconds(2), Rewindable = false });
        }

        internal static bool DaemonIdentity(out int pid, out long started)
        {
            pid = 0;
            started = 0;
            using (var query = LocalQuery("SELECT State, ProcessId, PathName, StartName, ServiceType " +
                "FROM Win32_Service WHERE Name='MullvadVPN'"))
            using (var services = query.Get())
                foreach (ManagementObject service in services)
                using (service)
                {
                    if (pid != 0 || !ServiceMatches(service["PathName"] as string, service["StartName"] as string,
                        service["ServiceType"] as string, service["State"] as string)) return false;
                    pid = Convert.ToInt32(service["ProcessId"], CultureInfo.InvariantCulture);
                }
            if (pid <= 4) return false;
            using (var query = LocalQuery("SELECT ProcessId, CreationDate FROM Win32_Process " +
                "WHERE Name='mullvad-daemon.exe' AND SessionId=0"))
            using (var processes = query.Get())
                foreach (ManagementObject process in processes)
                using (process)
                {
                    if (started != 0 || Convert.ToInt32(process["ProcessId"], CultureInfo.InvariantCulture) != pid)
                        return false;
                    started = ManagementDateTimeConverter.ToDateTime((string)process["CreationDate"]).ToUniversalTime().Ticks;
                }
            return started > 0;
        }

        static bool SameDaemon(VpnTarget target)
        {
            int pid;
            long started;
            return DaemonIdentity(out pid, out started) && target.Daemon == pid && target.Started == started;
        }

        static FileStream VerifiedCli()
        {
            if (String.IsNullOrEmpty(Programs) || !Engine.IsLocalFile(CliPath) || !Engine.IsLocalFile(DaemonPath))
                return null;
            var file = new FileStream(CliPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            bool trusted = false;
            try
            {
                trusted = Official(ExecutableInfo.Read(CliPath, "mullvad"), "mullvad-cli") &&
                    Official(ExecutableInfo.Read(DaemonPath, "mullvad-daemon"), "mullvad-daemon");
                return trusted ? file : null;
            }
            finally { if (!trusted) file.Dispose(); }
        }

        static VpnTarget ReadMullvad()
        {
            try
            {
                using (var file = VerifiedCli())
                    return file == null ? Summary(Mullvad, VpnState.Unsupported) : MullvadStatus();
            }
            catch (UnauthorizedAccessException) { return Summary(Mullvad, VpnState.Denied); }
            catch (Exception) { return Summary(Mullvad, VpnState.Unknown); }
        }

        // Mullvad 2026 removed tunnel_type. Verify the socket endpoint fields
        // shared by both generations, without keeping the address.
        static bool ValidEndpoint(object value)
        {
            var fields = value as Dictionary<string, object>;
            object socket, protocol;
            if (fields == null || !fields.TryGetValue("address", out socket) ||
                !fields.TryGetValue("protocol", out protocol) ||
                ((protocol as string) != "udp" && (protocol as string) != "tcp")) return false;
            string address = socket as string;
            if (String.IsNullOrEmpty(address) || address.Length > 90 || address.Any(Char.IsWhiteSpace)) return false;
            int colon = address.LastIndexOf(':');
            ushort port;
            if (colon <= 0 || !UInt16.TryParse(address.Substring(colon+1), NumberStyles.None,
                CultureInfo.InvariantCulture, out port) || port == 0) return false;
            string host = address.Substring(0, colon);
            bool ipv6 = host.StartsWith("[", StringComparison.Ordinal) && host.EndsWith("]", StringComparison.Ordinal);
            if (ipv6) host = host.Substring(1, host.Length-2);
            else if (host.Count(c=>c=='.') != 3) return false;
            System.Net.IPAddress ip;
            return System.Net.IPAddress.TryParse(host, out ip) &&
                ip.AddressFamily == (ipv6 ? System.Net.Sockets.AddressFamily.InterNetworkV6 : System.Net.Sockets.AddressFamily.InterNetwork);
        }

        // Never write status text, addresses or error output to reports or disk.
        // Keep only a transient comparison value to detect a changing tunnel.
        internal static VpnState ParseStatus(string output, out string revision)
        {
            revision = null;
            if (String.IsNullOrWhiteSpace(output) || output.Length > 32768) return VpnState.Unknown;
            try
            {
                var parser = new JavaScriptSerializer { MaxJsonLength = 32768, RecursionLimit = 24 };
                var root = parser.DeserializeObject(output) as Dictionary<string, object>;
                object state, data;
                if (root == null || !root.TryGetValue("state", out state) ||
                    !root.TryGetValue("details", out data)) return VpnState.Unknown;
                var details = data as Dictionary<string, object>;
                switch (state as string)
                {
                    case "disconnected":
                        object locked;
                        return details != null && details.TryGetValue("locked_down", out locked) && locked is bool
                            ? VpnState.Disconnected : VpnState.Unknown;
                    case "disconnecting":
                    case "connecting": return VpnState.Pending;
                    case "connected":
                        object endpoint;
                        if (details == null || !details.TryGetValue("endpoint", out endpoint) ||
                            !ValidEndpoint(endpoint)) return VpnState.Unknown;
                        using (var digest = SHA256.Create())
                            revision = Convert.ToBase64String(digest.ComputeHash(Encoding.UTF8.GetBytes(output.Trim())));
                        return VpnState.Connected;
                    default: return VpnState.Unknown;
                }
            }
            catch (Exception) { return VpnState.Unknown; }
        }

        static VpnTarget MullvadStatus()
        {
            var target = Summary(Mullvad, VpnState.Unknown);
            if (!DaemonIdentity(out target.Daemon, out target.Started)) return target;
            if (Engine.ClientStarted()) return Summary(Mullvad, VpnState.Blocked);
            string output;
            if (RunCli(false, out output) != CliResult.Success || !SameDaemon(target)) return target;
            target.State = ParseStatus(output, out target.Revision);
            target.CheckedUtc = DateTime.UtcNow;
            return target;
        }

        // The provider controls a single tunnel. No profile name or user-supplied
        // text can enter the command line. The caller pins the verified file.
        internal static ProcessStartInfo Command(bool disconnect)
        {
            return new ProcessStartInfo {
                FileName = CliPath, Arguments = disconnect ? "disconnect" : "status --json",
                WorkingDirectory = Resources, UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true
            };
        }

        enum CliResult { Success, Failed, TimedOut }

        static CliResult RunCli(bool disconnect, out string output)
        {
            output = null;
            using (var cli = new Process { StartInfo = Command(disconnect) })
            {
                if (!cli.Start()) return CliResult.Failed;
                var stdout = cli.StandardOutput.ReadToEndAsync();
                var stderr = cli.StandardError.ReadToEndAsync();
                if (!cli.WaitForExit(2000) || !Task.WaitAll(new Task[] { stdout, stderr }, 250))
                    return CliResult.TimedOut;
                if (cli.ExitCode != 0) return CliResult.Failed;
                output = stdout.Result;
                return CliResult.Success;
            }
        }

        static VpnState DisconnectMullvad(VpnTarget selected)
        {
            using (var file = VerifiedCli())
            {
                if (file == null) return VpnState.Unsupported;
                var current = MullvadStatus();
                if (current.State == VpnState.Blocked) return VpnState.Blocked;
                if (!Matches(selected, current)) return VpnState.Changed;
                if (Engine.ClientStarted()) return VpnState.Blocked;
                if (!SameDaemon(selected) || !Fresh(selected)) return VpnState.Changed;
                string ignored;
                CliResult sent = RunCli(true, out ignored);
                if (sent == CliResult.TimedOut) return VpnState.Pending;
                if (sent != CliResult.Success) return VpnState.Failed;
                for (int i = 0; i < 3; i++)
                {
                    Thread.Sleep(250);
                    var after = MullvadStatus();
                    if (after.State == VpnState.Unknown || after.State == VpnState.Blocked) return VpnState.Unknown;
                    if (after.Daemon != selected.Daemon || after.Started != selected.Started) return VpnState.Changed;
                    if (after.State == VpnState.Disconnected) return VpnState.Disconnected;
                    if (after.State == VpnState.Connected && !Matches(selected, after)) return VpnState.Changed;
                }
                return VpnState.Pending;
            }
        }
    }
}
