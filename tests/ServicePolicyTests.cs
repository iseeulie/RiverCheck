using System;
using System.Collections.Generic;
using System.IO;

namespace RiverCheck
{
    // Synthetic metadata only. No test issues an SCM command, starts a service
    // or needs administrator rights.
    public static class ServicePolicyTests
    {
        static int count;
        static void Check(bool value, string label)
        {
            if (!value) throw new Exception(label);
            count++;
        }

        static readonly string Root = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        static readonly string Image = Path.Combine(Root, "Everything", "Everything.exe");

        static ServiceTarget Example()
        {
            return new ServiceTarget { Name = "Everything", DisplayName = "Everything", Path = Image,
                State = ServiceState.Ready, Pid = 190122, Started = 190122 };
        }

        static ServiceState Initial(string key, string exe, string display = "Search tool",
            uint type = 16, uint state = 4, uint accepts = 1, uint flags = 0, bool shared = false)
        {
            var target = Example();
            target.Name = key;
            target.DisplayName = display;
            return ServiceControl.Candidate(target, new Proc { Name = exe, Pid = target.Pid },
                type, state, accepts, flags, shared);
        }

        static bool Match(string command, uint type = 16, uint start = 2, uint severity = 1)
        {
            return ServiceControl.MatchesConfig(command, Image, type, start, severity);
        }

        static ExecutableInfo Signed(string product, string publisher)
        {
            return new ExecutableInfo { Product = product, Signature = "valid", Publisher = publisher };
        }

        static void VerifyProduct(string key, string exe, string product, string publisher)
        {
            var file = Path.Combine(Root, "Example", exe + ".exe");
            Check(Initial(key, exe) == ServiceState.Ready, key + " candidate");
            Check(ServiceControl.TrustedUtility(key, file, Signed(product, publisher)), key + " trusted image");
            Check(!ServiceControl.TrustedUtility(key, file, Signed(product, "Other Publisher")), key + " wrong signer");
            Check(!ServiceControl.TrustedUtility(key, file, Signed("Unrelated App", publisher)), key + " wrong product");
            Check(!ServiceControl.TrustedUtility("Other", file, Signed(product, publisher)), key + " wrong key");
            Check(!ServiceControl.TrustedUtility(key, file + ".exe", Signed(product, publisher)), key + " wrong file");
        }

        public static int Main()
        {
            try
            {
                Check(ServiceControl.Scan(null) == null, "scan not available");
                Check(ServiceControl.Scan(new List<Proc>()).Count == 0, "empty process list");
                Check(ServiceControl.Scan(new List<Proc> { new Proc {Pid=12}, new Proc {Pid=12} }) == null,
                    "ambiguous process list");
                Check(new ServiceTarget().State == ServiceState.Unknown, "no implicit readiness");
                Check(ServiceControl.Stop(null) == ServiceState.Unsupported, "missing target");
                foreach (ServiceState state in Enum.GetValues(typeof(ServiceState)))
                {
                    if (state == ServiceState.Ready) continue;
                    var target = Example();
                    target.State = state;
                    Check(ServiceControl.Stop(target) == ServiceState.Unsupported, "stop cannot bypass " + state);
                }

                VerifyProduct("Everything", "Everything", "Everything", "voidtools Pty Ltd");
                VerifyProduct("Everything 1.5a", "Everything", "Everything", "voidtools Pty Ltd");
                VerifyProduct("ListaryService", "ListaryService", "Listary", "Bopsoft");
                VerifyProduct("FvSvc", "nvfvsdksvc_x64", "FrameView", "NVIDIA Corporation");
                VerifyProduct("PresentMonService", "PresentMonService", "Intel PresentMon", "Intel Corporation");
                VerifyProduct("Razer Chroma SDK Service", "RzSDKService", "Razer Chroma SDK Service", "Razer Inc.");

                Check(Initial("CodexSandboxService.OpenAI.Codex","codex-windows-sandbox-service","ChatGPT") ==
                    ServiceState.Protected, "sandbox service is protected");
                Check(Initial("MullvadVPN","mullvad-daemon") == ServiceState.Vpn, "Mullvad");
                Check(Initial("SotaConnectDaemon","daemon") == ServiceState.Vpn, "Sota");
                Check(Initial("WinHttpAutoProxySvc","svchost") == ServiceState.Protected, "Windows proxy");
                Check(Initial("Search", "Everything") == ServiceState.Unsupported, "unknown key");
                Check(Initial("Everything", "Other") == ServiceState.Unsupported, "unknown executable");
                Check(Initial("Everything", "Everything", shared:true) == ServiceState.Shared, "shared PID");
                Check(Initial("Everything", "Everything", type:32) == ServiceState.Shared, "shared type");
                Check(Initial("Everything", "Everything", state:3) == ServiceState.Pending, "stopping");
                Check(Initial("Everything", "Everything", accepts:0) == ServiceState.Unsupported, "cannot stop");
                Check(Initial("Everything", "Everything", flags:1) == ServiceState.Protected, "system process");
                foreach (uint type in new uint[]{0, 1, 2, 4, 0x110, 0x50})
                    Check(Initial("Everything", "Everything", type:type) != ServiceState.Ready, "service type");
                foreach (uint state in new uint[]{0, 1, 2, 3, 5, 6, 7})
                    Check(Initial("Everything", "Everything", state:state) != ServiceState.Ready, "service state");
                foreach (var name in new[]{"Windows", "Microsoft", "security", "antivirus", "firewall", "VPN",
                    "sandbox", "WireGuard", "Remote control", "PokerStars", "Anti-cheat", "RiverCheck",
                    "Name\nSecond line", "Direction\u202e"})
                    Check(Initial("Everything", "Everything", name) != ServiceState.Ready, "protected display");
                foreach (string signature in new[]{"", "unsigned", "unknown", "unverified"})
                {
                    var info = Signed("Everything", "voidtools Pty Ltd");
                    info.Signature = signature;
                    Check(!ServiceControl.TrustedUtility("Everything", Image, info), "non-validated signature");
                }
                foreach (var path in new[]{null, "", "x", @"\\host\share\Everything.exe", @"C:\Tools\Everything.exe",
                    @"C:\Windows\Everything.exe", Image + ":stream", Image + @"\..\Everything.exe"})
                    Check(!ServiceControl.TrustedUtility("Everything", path, Signed("Everything","voidtools Pty Ltd")),
                        "untrusted image path");
                var vpn = Signed("Everything","voidtools Pty Ltd");
                vpn.Description = "VPN client";
                Check(!ServiceControl.TrustedUtility("Everything", Image, vpn), "sensitive image");

                Check(Match("\"" + Image + "\" -svc"), "quoted registered executable with arguments");
                Check(Match(Image.ToUpperInvariant()), "case-insensitive local executable");
                Check(Match(Image + " -svc", start:3), "manual service");
                Check(!Match(Image, type:32), "configuration changed to shared");
                Check(!Match(Image, severity:2), "severe startup failure setting");
                Check(!Match(Image, severity:3), "critical startup failure setting");
                foreach (uint start in new uint[]{0, 1, 4})
                    Check(!Match(Image, start:start), "boot, system or disabled startup");
                foreach (var command in new[]{null, "", "other.exe", "host.exe " + Image, Image + ".exe",
                    "\"" + Image + "\"suffix", "\"" + Image, Image + "\nother"})
                    Check(!Match(command), "misleading registration");

                var expected = Example();
                Check(ServiceControl.SameInstance(expected, Example()), "exact selection");
                foreach (Action<ServiceTarget> mutation in new Action<ServiceTarget>[]{
                    t=>t.Pid++, t=>t.Started++, t=>t.Path+="x", t=>t.Name+="x", t=>t.DisplayName+="x",
                    t=>t.Path="", t=>t.Started=0, t=>t.State=ServiceState.Unknown
                }){
                    var live = Example();
                    mutation(live);
                    Check(!ServiceControl.SameInstance(expected, live), "changed service or process");
                }
                Check(ServiceControl.Outcome(12, 0, 1) == ServiceState.Stopped, "stopped");
                Check(ServiceControl.Outcome(12, 12, 3) == ServiceState.Pending, "still stopping");
                Check(ServiceControl.Outcome(12, 12, 4) == ServiceState.Pending, "still running");
                Check(ServiceControl.Outcome(12, 17, 4) == ServiceState.Changed, "restarted");
                Check(ServiceControl.Outcome(12, 12, 1) == ServiceState.Unknown, "inconsistent status");
                Console.WriteLine("Service policy: " + count + " checks passed.");
                return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
        }
    }
}
