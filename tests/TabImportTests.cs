using System;
using System.IO;
using System.Text;

namespace RiverCheck
{
    public static class TabImportTests
    {
        static string path;
        static int checks;
        const string Empty = "{\"format\":\"rivercheck-tabs-v1\",\"total\":0,\"neutral\":0,\"items\":[]}";
        const string Timed = "{\"format\":\"rivercheck-tabs-v2\",\"scannedMinute\":1,\"total\":0,\"neutral\":0,\"items\":[]}";
        const string Study = "{\"service\":\"Zeno Solver\",\"count\":2,\"category\":\"Close\"}";
        const string Review = "{\"service\":\"ChatGPT\",\"category\":\"Review\",\"count\":1}";
        const string Unknown = "{\"category\":\"Unknown\",\"service\":\"Unidentified\",\"count\":1}";
        const string Valid = "{\"items\":[" + Study + "," + Review + "," + Unknown + "], \"neutral\":2,\r\n \"total\":6, \"format\":\"rivercheck-tabs-v1\"}";

        static void Check(bool condition)
        {
            checks++;
            if (!condition) throw new Exception("Import test failed at check " + checks);
        }
        static TabImport Parse(string data)
        {
            File.WriteAllText(path, data, new UTF8Encoding(false));
            return TabImport.Read(path);
        }
        static void Reject(string data)
        {
            try { Parse(data); }
            catch (InvalidDataException e)
            {
                Check(e.InnerException == null && !e.Message.Contains("secret") && !e.Message.Contains(path));
                return;
            }
            throw new Exception("Invalid data accepted at check " + checks);
        }
        public static void Main()
        {
            path = Path.Combine(Path.GetTempPath(), "rivercheck-" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                var sample = Parse(Valid);
                Check(sample.ScannedUtc == null);
                var timed = Parse(Timed);
                Check(timed.ScannedUtc == new DateTime(1970, 1, 1, 0, 1, 0, DateTimeKind.Utc));
                Check(timed.ScannedUtc.Value.Kind == DateTimeKind.Utc);
                var reordered = Parse(Valid.Replace("-v1", "-v2").Insert(1, "\"scannedMinute\":0,"));
                Check(reordered.ScannedUtc == new DateTime(1970, 1, 1) && reordered.Total == 6 && reordered.Items.Count == 3);
                Check(Parse(Timed.Replace(":1,", ":4223371679,")).ScannedUtc == new DateTime(9999, 12, 31, 23, 59, 0));
                Reject(Timed.Replace("-v2", "-v1"));
                Reject(Timed.Replace("-v2", "-v3"));
                Reject(Timed.Replace("\"format\":\"rivercheck-tabs-v2\",", ""));
                Reject(Timed.Replace("\"total\":0,", ""));
                Reject(Timed.Replace("\"neutral\":0,", ""));
                Reject(Timed.Replace(",\"items\":[]", ""));
                Reject(Timed.Replace("\"scannedMinute\"", "\"timestamp\""));
                Reject(Timed.Replace("\"scannedMinute\"", "\"scannedMinute\":1,\"\\u0073cannedMinute\""));
                Reject(Timed.Replace("\"items\":[]", "\"items\":[],\"url\":\"secret\""));
                Reject(Timed.Replace("\"items\":[]", "\"items\":[],"));
                foreach (string value in new [] { "01", "-1", "-0", "+1", "1.5", "1e0", "\"1\"", "null", "true",
                    "4223371680", "9223372036854775807", "9223372036854775808" })
                    Reject(Timed.Replace(":1,", ":" + value + ","));
                Check(sample.Total == 6 && sample.Neutral == 2 && sample.Items.Count == 3);
                Check(sample.Items[0].Service == "Zeno Solver" && sample.Items[0].Level == Level.Close && sample.Items[0].Count == 2);
                Check(sample.Items[1].Service == "ChatGPT" && sample.Items[1].Level == Level.Review);
                Check(sample.Items[2].Level == Level.Other);
                Check(Parse(Valid.Replace("Zeno Solver", "Apex Solver")).Items[0].Service == "Apex Solver");
                Check(Parse(Valid.Replace("Zeno Solver", "GTO Wizard")).Items[0].Level == Level.Close);
                Check(Parse(Valid.Replace("Zeno Solver", "GTO+")).Items[0].Service == "GTO+");
                Check(Parse(Valid.Replace("ChatGPT", "Zeno Solver")).Items.Count == 3);
                Check(Parse("\ufeff\t" + Valid.Replace("ChatGPT", "\\u0043hatGPT")).Items[1].Service == "ChatGPT");
                Check(Parse(Empty).Items.Count == 0);
                Check(Parse(Empty.PadRight(65536)).Total == 0);
                Reject(Empty.PadRight(65537));
                Reject(""); Reject("null"); Reject("[]"); Reject("{}"); Reject(Valid + "{}");
                Reject(Valid.Replace("\"format\"", "\"url\""));
                Reject(Valid.Replace("rivercheck-tabs-v1", "rivercheck-tabs-v2"));
                Reject(Valid.Replace("ChatGPT", "https://secret.test/id"));
                Reject(Valid.Replace("ChatGPT", "chatgpt"));
                Reject(Valid.Replace("ChatGPT", "Unidentified"));
                Reject(Valid.Replace("Unidentified", "ChatGPT"));
                Reject(Valid.Replace("Zeno Solver", "Claude"));
                Reject(Valid.Replace("Review", "Unknown"));
                Reject(Valid.Replace("Unknown", "Other"));
                Reject(Valid.Replace("Review", "review"));
                Reject(Valid.Replace("Review", "secret"));
                Reject(Valid.Replace("count", "id"));
                Reject(Valid.Replace("ChatGPT", "secret\\nnotes"));
                Reject(Valid.Replace("ChatGPT", "\\uZZZZ"));
                Reject(Valid.Replace(Review, Review + "," + Review).Replace("\"total\":6", "\"total\":7"));
                Reject(Valid.Replace(Review, "null"));
                Reject(Valid.Replace(Review, "[" + Review + "]"));
                Reject(Valid.Replace("],", ",],"));
                Reject(Valid.Replace("\"total\":6", "\"total\":5"));
                Reject(Valid.Replace("\"total\":6", "\"neutral\":6"));
                Reject(Valid.Replace("\"total\":6", "\"\\u006Eeutral\":6"));
                Reject(Valid.Replace("\"neutral\":2", "\"neutral\":2,\"total\":6"));
                Reject(Valid.Replace("\"count\":2", "\"count\":2,\"url\":\"secret\""));
                Reject(Valid.Replace("\"count\":2", "\"count\":2,\"count\":2"));
                Reject(Valid.Replace("\"count\":2", "\"count\":0").Replace("\"total\":6", "\"total\":4"));
                Reject(Valid.Replace("\"", "'"));
                Reject(Empty.Replace("[]", "{}"));
                foreach (string malformed in new [] { "00", "0.0", "-0", "-1", "+0", "0e0", "null", "true", "\"0\"", "2147483648", "1/*a*/" })
                    Reject(Empty.Replace(":0", ":" + malformed));
                File.WriteAllBytes(path, new byte[] { 0xff, 0xfe, 0 });
                bool failed = false;
                try { TabImport.Read(path); }
                catch (InvalidDataException) { failed = true; }
                Check(failed);
                Console.WriteLine("TabImport: " + checks + " checks passed.");
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }
    }
}
