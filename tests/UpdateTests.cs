using System;
using System.IO;
using System.Text;

namespace RiverCheck
{
    // Synthetic fixtures only. Do not issue requests or touch a user's real cache.
    public static class UpdateTests
    {
        const string Header = "RiverCheck/1\t2026122701\t1.0.0\n";
        const string Rows = "exe\tstudy\tStudyTool.exe\nbrand\tai\tПример ИИ\ndomain\tai\tchat.example.org\n";
        static byte[] Bytes(string s) { return Encoding.UTF8.GetBytes(s); }
        static void Check(bool ok, string name)
        {
            if (!ok) throw new InvalidOperationException(name);
            Console.WriteLine("OK  " + name);
        }
        static bool Reject(byte[] bytes)
        {
            try { Updates.Catalog.Parse(bytes); return false; }
            catch (InvalidDataException) { return true; }
            catch (DecoderFallbackException) { return true; }
        }
        public static void Main()
        {
            var builtin = Updates.Embedded();
            Check(builtin.Revision > 0 && builtin.Latest != null, "Bundled resource");
            Check(Updates.RepositoryId("Owner/river-check") == "Owner/river-check", "Build-time repository");
            foreach (string id in new[] {"https://github.com/a/b", "a/../b", "user@host/repo", "a/b?x", "a/b#c", "a//b", "a/b%2Fc", "a/b\\c", "a/.."})
                Check(Updates.RepositoryId(id) == "", "Rejected repository " + id);
            if (!Updates.Configured)
                Check(Updates.ReleasesUrl == "" && !Updates.NewRelease && Updates.Check(true).Contains("TSV"),
                    "An unconfigured build stays offline");
            else
            {
                var url = new Uri(Updates.ReleasesUrl);
                Check(url.Scheme == "https" && url.Host == "github.com" && url.Segments.Length == 4 &&
                    url.Segments[3] == "releases" && url.Query.Length == 0, "Fixed HTTPS releases page");
            }
            Check(Updates.IsNewer("1.0.0", "1.0.0-rc.1") && Updates.IsNewer("1.0.0-rc.10", "1.0.0-rc.2") &&
                Updates.IsNewer("1.10.0", "1.9.0") && !Updates.IsNewer("1.0.0-rc.1", "1.0.0") &&
                !Updates.IsNewer("1.0.0-rc.1", "1.0.0-rc.1") && !Updates.IsNewer("1.0.0-rc.0", "0.9.0"),
                "Numeric releases, RC order, final release promotion and invalid tags");

            var one = Updates.Catalog.Parse(Bytes("\uFEFF" + (Header + Rows).Replace("\n", "\r\n")));
            var p = new Proc { Name = "studytool" };
            Check(one.Match(p, false).Level == Level.Review && one.Match(p, true).Title == "Poker analysis",
                "Only manual review, localized labels");
            Check(one.Match(new Proc { Product = "пример ии" }, false).Title == "ИИ-помощник", "Exact product label");
            var vendor = Updates.Catalog.Parse(Bytes(Header + "vendor\tremote\tExample LLC"));
            var helper = new Proc { Name = "helper", Company = "Example LLC", Publisher = "Example LLC", Signature = "unverified" };
            Check(vendor.Match(helper, false) == null, "Company metadata alone is not a verified publisher");
            helper.Signature = "valid";
            Check(vendor.Match(helper, true).Title == "Remote access", "Verified publisher match");
            Check(one.Match(new Proc { Name = "MyStudyTool.exe" }, false) == null, "No executable substrings");
            Check(one.Tab("Demo | https://chat.example.org/path", true).Title == "AI assistant", "Exact domain");
            Check(one.Tab("chat.example.org.evil.org", false) == null &&
                one.Tab("https://chat.example.org@example.net", false) == null &&
                one.Tab("https://example.net/?chat.example.org", false) == null, "No host spoofing");
            foreach (string row in new[] {
                "domain\tai\thttps://example.org", "domain\tai\texample.org/path", "domain\tai\t*.org",
                "exe\tstudy\t.*.exe", "exe\tstudy\t..\\x.exe", "exe\tmacro\tx.cmd", "brand\tai\tRun; cmd",
                "exe\tclose\tthing.exe", "regex\tai\ttest", "brand\tai\tx\tannotation",
                "exe\tai\tStudyTool.exe\nexe\tstudy\tstudytool.exe" })
                Check(Reject(Bytes(Header + row)), "Invalid catalog entry rejected");
            Check(Reject(Bytes(Header)) && Reject(Bytes(Header.Replace("20261227","20261327") + Rows)) &&
                Reject(Bytes(Header.Replace("1.0.0","1.beta") + Rows)) && Reject(Bytes("RiverCheck/2\n" + Rows)),
                "Revision, schema, version and nonempty data");
            Check(Reject(new byte[]{0xff}) && Reject(new byte[Updates.Limit + 1]), "Invalid UTF-8 and oversized data");
            bool limited = false;
            try { Updates.Bounded(new MemoryStream(new byte[Updates.Limit + 1])); }
            catch (InvalidDataException) { limited = true; }
            Check(limited, "Size limit without a Content-Length");

            string dir = Path.Combine(Path.GetTempPath(), "RiverCheck-test-" + Guid.NewGuid().ToString("N"));
            string path = Path.Combine(dir, "catalog.tsv");
            try
            {
                var store = new Updates.Store(one, path);
                byte[] next = Bytes(Header.Replace("2701","2702") + Rows);
                byte[] third = Bytes(Header.Replace("2701","2703") + Rows);
                Check(store.Active == one && store.Install(next), "Cold start and first install");
                Check(Updates.Catalog.Parse(Updates.ReadFile(path)).Revision == 2026122702, "Local TSV import");
                foreach (string invalid in new[] { @"\\example.invalid\test.tsv", "relative.tsv", path + ":ads.tsv", path + ".exe" })
                {
                    bool denied = false;
                    try { Updates.ReadFile(invalid); }
                    catch (InvalidDataException) { denied = true; }
                    Check(denied, "Non-local or unexpected import path rejected");
                }
                Check(!store.Install(next) && !store.Install(Bytes(Header+Rows)), "No downgrade or duplicate");
                bool locked = false;
                using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                    try { store.Install(third); }
                    catch (IOException) { locked = true; }
                    catch (UnauthorizedAccessException) { locked = true; }
                Check(locked && store.Active.Revision == 2026122702 && Directory.GetFiles(dir).Length == 1,
                    "Failed atomic replacement preserves the old catalog");
                Check(store.Install(third) && new Updates.Store(one,path).Active.Revision == 2026122703, "Offline restart");
                File.WriteAllText(path, "invalid");
                Check(new Updates.Store(one,path).Active == one, "Corrupt cache fallback");
                store.Reset();
                Check(store.Active == one && !File.Exists(path), "Rollback to bundled database");
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
                if (Directory.Exists(dir)) Directory.Delete(dir);
            }
        }
    }
}
