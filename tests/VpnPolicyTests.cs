using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace RiverCheck
{
    // Synthetic data only. Never start a CLI, open a real connection or call Scan / Disconnect.
    public static class VpnPolicyTests
    {
        static int count;
        static void Check(bool value, string label)
        {
            if (!value) throw new Exception(label);
            count++;
        }

        static VpnTarget Example(bool mullvad = false)
        {
            return new VpnTarget {
                Name = mullvad ? "Mullvad VPN" : "Test VPN",
                Provider = mullvad ? "Mullvad" : "Windows",
                State = VpnState.Connected, CheckedUtc = DateTime.UtcNow,
                Daemon = 500, Started = 200, Revision = "A",
                Handle = new IntPtr(100), Entry = new Guid(1, 0, 0, new byte[8]),
                Connection = new Guid(2, 0, 0, new byte[8])
            };
        }

        static void Selection()
        {
            Check(!VpnControl.Fresh(null), "nothing selected");
            foreach (bool provider in new[] { false, true })
            {
                var a = Example(provider);
                var b = Example(provider);
                Check(VpnControl.Matches(a, b), "same connection");
                foreach (VpnState state in Enum.GetValues(typeof(VpnState)))
                {
                    if (state == VpnState.Connected) continue;
                    b.State = state;
                    Check(!VpnControl.Matches(a, b) && !VpnControl.Matches(b, a), state.ToString());
                }
                b = Example(provider);
                b.CheckedUtc = DateTime.UtcNow.AddMinutes(-2);
                Check(!VpnControl.Matches(b, a), "stale");
                b.CheckedUtc = DateTime.UtcNow.AddMinutes(1);
                Check(!VpnControl.Matches(a, b), "future");
                b = Example(provider);
                b.Name += " 2";
                Check(!VpnControl.Matches(a, b), "renamed");
                b.Name = a.Name;
                b.Provider = "Sota";
                Check(!VpnControl.Matches(a, b) && !VpnControl.Matches(b, b), "no provider fallback");
            }
            var selected = Example(true);
            var current = Example(true);
            current.Daemon++;
            Check(!VpnControl.Matches(selected, current), "replaced daemon");
            current = Example(true);
            current.Started++;
            Check(!VpnControl.Matches(selected, current), "reused PID");
            current = Example(true);
            current.Revision = "B";
            Check(!VpnControl.Matches(selected, current), "changed tunnel");
            current.Revision = "";
            Check(!VpnControl.Matches(current, current), "missing comparison");
            selected = Example();
            current = Example();
            current.Handle = new IntPtr(101);
            Check(!VpnControl.Matches(selected, current), "replaced handle");
            current = Example();
            current.Entry = Guid.NewGuid();
            Check(!VpnControl.Matches(selected, current), "changed entry");
            current = Example();
            current.Connection = Guid.NewGuid();
            Check(!VpnControl.Matches(selected, current), "reconnected instance");
        }

        static void Native()
        {
            Check(Marshal.SizeOf(typeof(VpnControl.RasConnection)) == 1388, "RAS x64 connection size");
            Check(Marshal.SizeOf(typeof(VpnControl.RasStatus)) == 608, "RAS x64 status size");
            Check(Marshal.OffsetOf(typeof(VpnControl.RasConnection), "Connection").ToInt32() == 1372, "correlation ID offset");
            var a = Example();
            var row = new VpnControl.RasConnection {
                DeviceType = "VPN", Name = a.Name, Handle = a.Handle, Entry = a.Entry, Connection = a.Connection
            };
            var status = new VpnControl.RasStatus { State = 0x2000 };
            foreach (uint flags in new uint[] { 0, 4, 8, 13 })
            {
                row.Flags = flags;
                Check(VpnControl.WindowsPolicy(row, status) == VpnState.Denied, "shared or unknown owner");
            }
            row.Flags = 12;
            Check(VpnControl.WindowsPolicy(row, status) == VpnState.Connected, "owned connected");
            status.Substate = 0x2000;
            Check(VpnControl.WindowsPolicy(row, status) == VpnState.Connected, "owned reconnected");
            status.Substate = 2;
            Check(VpnControl.WindowsPolicy(row, status) == VpnState.Pending, "reconnecting");
            status.Substate = 0;
            status.Error = 5;
            Check(VpnControl.WindowsPolicy(row, status) == VpnState.Unknown, "status error");
            status.Error = 0;
            row.DeviceType = "modem";
            Check(VpnControl.WindowsPolicy(row, status) == VpnState.Unsupported, "dial up excluded");
            row.DeviceType = "vpn";
            row.Connection = Guid.Empty;
            Check(VpnControl.WindowsPolicy(row, status) == VpnState.Unknown, "missing identity");
            row.Connection = a.Connection;
            foreach (string name in new[] { "", "   ", " VPN", "VPN\r\n", "VPN\u202E", new string('a', 257) })
            {
                row.Name = name;
                Check(VpnControl.WindowsPolicy(row, status) == VpnState.Unsupported, "unsafe name");
            }
            var b = Example();
            b.Handle = new IntPtr(102);
            b.Name = "Other";
            b.Entry = Guid.NewGuid();
            b.Connection = Guid.NewGuid();
            Check(VpnControl.WindowsOutcome(a, null) == VpnState.Unknown, "failed enumeration");
            var others = new List<VpnTarget> { b };
            Check(VpnControl.WindowsOutcome(a, others) == VpnState.Disconnected, "target gone");
            b.Name = a.Name.ToUpperInvariant();
            Check(VpnControl.WindowsOutcome(a, others) == VpnState.Changed, "reappeared");
            others.Add(a);
            VpnControl.MarkAmbiguous(others);
            Check(a.State == VpnState.Unsupported && b.State == VpnState.Unsupported, "ambiguous names");
        }

        static void Provider()
        {
            var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"Mullvad VPN\resources");
            var command = "\"" + Path.Combine(root, "mullvad-daemon.exe") + "\" --run-as-service";
            Check(VpnControl.ServiceMatches(command + " -v", "LocalSystem", "Own Process", "Running"), "official service");
            Check(!VpnControl.ServiceMatches(command + " --other", "LocalSystem", "Own Process", "Running"), "unexpected arguments");
            Check(!VpnControl.ServiceMatches(command, "LocalSystem", "Own Process", "Stopped"), "not running");
            Check(!VpnControl.ServiceMatches(command, "Guest", "Own Process", "Running"), "wrong account");
            var info = new ExecutableInfo { Signature = "valid", Publisher = "Mullvad VPN AB",
                Product = "Mullvad VPN", Description = "mullvad-cli" };
            Check(VpnControl.Official(info, "mullvad-cli"), "valid metadata");
            Check(!VpnControl.Official(info, "mullvad-daemon"), "different executable");
            info.Publisher += " LTD";
            Check(!VpnControl.Official(info, "mullvad-cli"), "different publisher");
            info.Publisher = "Mullvad VPN AB";
            info.Signature = "unknown";
            Check(!VpnControl.Official(info, "mullvad-cli"), "untrusted signature");
            foreach (bool action in new[] { true, false })
            {
                var request = VpnControl.Command(action);
                Check(request.FileName == Path.Combine(root, "mullvad.exe") && request.WorkingDirectory == root &&
                    !request.UseShellExecute && request.CreateNoWindow && request.RedirectStandardOutput &&
                    request.RedirectStandardError && request.Arguments == (action ? "disconnect" : "status --json"),
                    "fixed direct command");
            }
            string revision, next;
            const string active = "{\"state\":\"connected\",\"details\":{\"endpoint\":{\"address\":\"192.0.2.1:51820\",\"protocol\":\"udp\"}}}";
            string legacy = active.Replace("\"address\":","\"tunnel_type\":\"wireguard\",\"address\":");
            Check(VpnControl.ParseStatus(legacy, out revision)==VpnState.Connected, "legacy endpoint");
            Check(VpnControl.ParseStatus(active, out revision) == VpnState.Connected && !String.IsNullOrEmpty(revision)
                && !revision.Contains("192.0.2.1"), "connected without tunnel type");
            Check(VpnControl.ParseStatus(active.Replace("192.0.2.1","[2001:db8::1]").Replace("udp","tcp"), out next)
                == VpnState.Connected, "IPv6 TCP");
            foreach(string value in new[]{"127.0.0.1", "192.0.2.10:65536", "192.0.2.10:0", "unknown:123", "[::1]:", ""})
                Check(VpnControl.ParseStatus(active.Replace("192.0.2.1:51820",value),out next)==VpnState.Unknown,"invalid socket");
            Check(VpnControl.ParseStatus(active.Replace("udp","unknown"),out next)==VpnState.Unknown,"unknown protocol");
            Check(VpnControl.ParseStatus(active + "\r\n", out next) == VpnState.Connected && next == revision, "same status");
            Check(VpnControl.ParseStatus(active.Replace("192.0.2.1", "192.0.2.2"), out next) == VpnState.Connected && next != revision, "changed status");
            Check(VpnControl.ParseStatus("{\"state\":\"disconnecting\",\"details\":\"nothing\"}", out next)
                == VpnState.Pending && next == null, "pending");
            Check(VpnControl.ParseStatus("{\"state\":\"disconnected\",\"details\":{\"locked_down\":true}}", out next)
                == VpnState.Disconnected && next == null, "lockdown does not mean connected");
            foreach (string invalid in new[] { null, "connected", "{}", active + " warning", new string('x', 32769),
                "{\"state\":\"connected\"}", "{\"state\":\"connected\",\"details\":{\"endpoint\":{}}}",
                "{\"state\":\"error\",\"details\":{}}", "{\"state\":\"disconnected\",\"details\":{}}" })
                Check(VpnControl.ParseStatus(invalid, out next) == VpnState.Unknown && next == null, "unverified status");
        }

        public static int Main()
        {
            try
            {
                Selection();
                Native();
                Provider();
                Console.WriteLine("VPN policy checks passed: " + count);
                return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex.Message); return 1; }
        }
    }
}
