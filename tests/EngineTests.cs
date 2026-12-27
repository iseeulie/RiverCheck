using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;

namespace RiverCheck
{
    // Read-only smoke tests. No fixtures need to be launched or installed.
    public static class EngineTests
    {
        static void Check(bool ok, string description)
        {
            if (!ok) throw new InvalidOperationException(description);
            Console.WriteLine("OK  " + description);
        }

        public static void Main()
        {
            var api = typeof(Engine).GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.Static);
            Check(api.Length == 1 && api[0].Name == "Scan" && api[0].ReturnType == typeof(Snapshot),
                "Only the scan operation is public");
            Check(Engine.ProductName(null) == "" && Engine.ProductName("relative.exe") == "",
                "Missing and relative paths are ignored");
            Check(Engine.ProductName(@"\\example.invalid\share\app.exe") == "" &&
                Engine.ProductName(@"\\?\UNC\example.invalid\share\app.exe") == "",
                "Network paths are rejected before file access");
            Check(Engine.ProductName(Path.Combine(Environment.SystemDirectory, Guid.NewGuid() + ".exe")) == "",
                "Missing local metadata is optional");
            Check(!String.IsNullOrWhiteSpace(Engine.ProductName(Path.Combine(Environment.SystemDirectory, "kernel32.dll"))),
                "Local version metadata can be read");
            Check(new Proc().Signature == "unknown" && new Proc().Modules.Length == 0, "Default state is unknown");
            Check(ExecutableInfo.Read(@"\\example.invalid\share\app.exe", "app") == null &&
                ExecutableInfo.Read("relative.exe", "relative") == null, "Signature checks refuse non-local paths");
            Check(ExecutableInfo.TrustStatus(0, 0) == "valid" && ExecutableInfo.TrustStatus(1, 0) == "unverified",
                "Only an exact WinVerifyTrust success is accepted");
            Check(ExecutableInfo.TrustStatus(unchecked((int)0x800B0100), unchecked((int)0x800B0100)) == "unsigned" &&
                ExecutableInfo.TrustStatus(unchecked((int)0x800B0100), 0) == "unverified",
                "No embedded signature is distinct from a failed verification");
            Check(ExecutableInfo.TrustStatus(unchecked((int)0x80070005), 0) == "unknown" &&
                ExecutableInfo.TrustStatus(unchecked((int)0x80092013), 0) == "unverified" &&
                ExecutableInfo.TrustStatus(unchecked((int)0x80096010), 0) == "unverified",
                "Denied access, offline revocation and bad digests cannot produce a valid result");
            string ownPath = Assembly.GetExecutingAssembly().Location;
            if (Engine.IsLocalFile(ownPath))
            {
                var ownFile = ExecutableInfo.Read(ownPath, "EngineTests");
                Check(ownFile != null && ownFile.Signature == "unsigned" && ownFile.Publisher.Length == 0,
                    "Test binary has no embedded Authenticode signature");
            }
            var parents = new List<Proc> {
                new Proc { Pid = 101, Owned = true, Started = 1 },
                new Proc { Pid = 102, Owned = true, Started = 2, ParentPid = 101 },
                new Proc { Pid = 103, Owned = true, Started = 1, ParentPid = 102 },
                new Proc { Pid = 104, Owned = false, Started = 4, ParentPid = 101 },
                new Proc { Pid = 105, Owned = true, Started = 5, ParentPid = 104 },
                new Proc { Pid = 106, Owned = true, Started = 6, ParentPid = 999 },
                new Proc { Pid = 107, Owned = true, Started = 7, ParentPid = 107 }
            };
            Engine.ValidateParents(parents);
            Check(parents[1].ParentPid == 101 && parents.Skip(2).All(p => p.ParentPid == 0),
                "Reject reused PID, another owner, vanished parent and loops");
            var modules = Engine.FilterModules(new[] {
                "python312.dll", "PYTHON312.DLL", "graphics-hook64.dll", "obs.dll", "other.dll",
                @"C:\app\python311.dll", "notpython.dll", "python-helper-fake.dll", "obs.dll\n", null
            });
            Check(modules.SequenceEqual(new[] { "python312.dll", "graphics-hook64.dll", "obs.dll" }),
                "Only distinct relevant module basenames are retained");

            var snap = Engine.Scan();
            int self;
            using (var current = Process.GetCurrentProcess()) self = current.Id;
            Check(snap.Items.Count > 0 && snap.Items.All(x => x.Pid != self), "Process list excludes the scanner");
            Check(snap.Items.Select(x => x.Pid).Distinct().Count() == snap.Items.Count, "One row per PID");
            Check(snap.Items.Any(x => x.Pid == 4), "The system process is retained");
            Check(snap.Items.All(x => x.Path != null && x.Product != null && x.Name != null),
                "Rows remain usable when metadata is missing");
            Check(snap.Items.All(x => !x.Owned || (x.Started > 0 && x.Path.Length > 0)),
                "User rows have identity metadata");
            Check(snap.Items.All(x => x.Owned || (!x.Python && x.Product.Length == 0)),
                "Extra file and DLL checks are limited to the current user");
            Check(snap.Items.All(x => x.Owned || (x.Description == "" && x.Company == "" && x.Publisher == "" &&
                x.Signature == "unknown" && x.Modules.Length == 0 && x.ParentPid == 0)),
                "No extra metadata for system or inaccessible processes");
            Check(snap.Items.All(x => new[] { "unknown", "unsigned", "unverified", "valid" }.Contains(x.Signature)),
                "Only documented trust states are returned");
            Check(snap.Items.All(x => x.ParentPid == 0 || snap.Items.Any(parent => parent.Pid == x.ParentPid &&
                parent.Owned && parent.Started > 0 && parent.Started < x.Started)), "Parents are present and older");
            Check(snap.Items.All(x => x.Modules.Length <= 16 && x.Modules.All(n => n == Path.GetFileName(n))),
                "Module lists are bounded and contain no paths");
            Check(snap.ModulesRead >= snap.Items.Count(x => x.Python) && snap.ModulesRead <= snap.Items.Count(x => x.Owned),
                "Module coverage is bounded");
            Check(!snap.Items.Any(Rules.IsRoom) || snap.RoomOpen, "Passive guard is reflected in scan status");
            Check(!snap.RoomOpen || (snap.ModulesRead == 0 && !snap.Items.Any(x => x.Python || x.Modules.Length > 0)),
                "No module results when the passive guard applies");
            Check(snap.At != default(DateTime) && !String.IsNullOrWhiteSpace(snap.Network), "Snapshot has time and network status");
            Console.WriteLine("Snapshot: {0} processes, {1} with a visible window, {2} with product metadata.",
                snap.Items.Count, snap.Items.Count(x => x.HasWindow), snap.Items.Count(x => x.Product.Length > 0));
        }
    }
}
