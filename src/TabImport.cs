using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace RiverCheck
{
    public sealed class TabImport
    {
        public int Total, Neutral;
        // Version 1 reports do not carry a scan time. Never substitute the import time.
        public DateTime? ScannedUtc { get; private set; }
        public List<Entry> Items = new List<Entry>();
        public sealed class Entry
        {
            public Level Level;
            public string Service;
            public int Count;
        }

        const int Limit = 64 * 1024;
        static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        // Only these tools can be recommended for closing. A title-only match
        // for the same service can independently appear in the Review group.
        static readonly HashSet<string> Study = new HashSet<string>(StringComparer.Ordinal)
        {
            "GTO Wizard", "GTOBase", "DTO Poker", "PLO Mastermind", "ICMIZER",
            "PokerSnowie", "HoldemResources", "Flopzilla", "PioSOLVER", "Equilab",
            "GTO+", "Hand2Note", "PokerTracker", "SharkScope", "PokerCoaching",
            "Upswing Poker", "BBZ Poker", "Preflop Academy", "Poker Fighter",
            "Zeno Solver", "Apex Solver"
        };

        static Dictionary<string, string> Catalog()
        {
            // Deserialize only the bundled array. User input never reaches a general deserializer.
            using (var stream = typeof(TabImport).Assembly.GetManifestResourceStream("RiverCheck.Services"))
            using (var reader = new StreamReader(stream, Utf8))
            {
                var services = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (string name in new JavaScriptSerializer().Deserialize<string[]>(reader.ReadToEnd()))
                    services.Add(name, name);
                return services;
            }
        }

        static InvalidDataException Invalid()
        {
            return new InvalidDataException("Invalid RiverCheck tabs report.");
        }

        public static TabImport Read(string path)
        {
            try
            {
                using (var f = new FileStream(Updates.LocalPath(path, false, ".json"), FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    if (f.Length < 1 || f.Length > Limit) throw Invalid();
                    byte[] data = new byte[(int)f.Length];
                    for (int i = 0; i < data.Length;)
                    {
                        int read = f.Read(data, i, data.Length - i);
                        if (read == 0) throw Invalid();
                        i += read;
                    }
                    if (f.ReadByte() != -1) throw Invalid();
                    string json = Utf8.GetString(data);
                    return new Reader(json).Parse();
                }
            }
            // Never include file names, labels from the input or parser diagnostics.
            catch (Exception) { throw Invalid(); }
        }

        // The extension's schema contains only objects, a single array, fixed
        // ASCII labels and unsigned decimal integers. Parse that subset strictly,
        // reject duplicate or extra fields and never instantiate arbitrary types.
        sealed class Reader
        {
            readonly string text;
            int position;
            readonly Dictionary<string, string> names = Catalog();
            readonly HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            readonly TabImport result = new TabImport();

            internal Reader(string input)
            {
                text = input;
                if (text.Length != 0 && text[0] == '\ufeff') position++;
            }
            void Skip()
            {
                while (position < text.Length && " \t\r\n".IndexOf(text[position]) >= 0) position++;
            }
            bool Take(char c)
            {
                Skip();
                if (position == text.Length || text[position] != c) return false;
                position++;
                return true;
            }
            void Need(char c) { if (!Take(c)) throw Invalid(); }

            string Label()
            {
                Need('"');
                var value = new StringBuilder();
                while (position < text.Length)
                {
                    char c = text[position++];
                    if (c == '"') return value.ToString();
                    if (c == '\\')
                    {
                        // No legal label contains a quote, slash or control character.
                        if (position + 5 > text.Length || text[position++] != 'u') throw Invalid();
                        int code = 0;
                        for (int j = 0; j < 4; j++)
                        {
                            int digit = "0123456789abcdef".IndexOf(Char.ToLowerInvariant(text[position++]));
                            if (digit < 0) throw Invalid();
                            code = 16 * code + digit;
                        }
                        c = (char)code;
                    }
                    if (c < ' ' || c > '~' || value.Length >= 64) throw Invalid();
                    value.Append(c);
                }
                throw Invalid();
            }

            long Unsigned()
            {
                Skip();
                int start = position;
                long value = 0;
                while (position < text.Length && text[position] >= '0' && text[position] <= '9')
                {
                    if (position > start && text[start] == '0') throw Invalid();
                    value = checked(value * 10 + (text[position++] - '0'));
                }
                if (position == start) throw Invalid();
                return value;
            }
            int Number() { return checked((int)Unsigned()); }

            int Fields(Action<string> read)
            {
                Need('{');
                var keys = new HashSet<string>(StringComparer.Ordinal);
                do
                {
                    string key = Label();
                    if (!keys.Add(key)) throw Invalid();
                    Need(':');
                    read(key);
                } while (Take(','));
                Need('}');
                return keys.Count;
            }
            void Row()
            {
                var entry = new Entry();
                string category = "";
                int fields = Fields(delegate(string key)
                {
                    switch (key)
                    {
                        case "category": category = Label(); break;
                        case "service":
                            if (!names.TryGetValue(Label(), out entry.Service)) throw Invalid();
                            break;
                        case "count": entry.Count = Number(); break;
                        default: throw Invalid();
                    }
                });
                if (fields != 3 || entry.Count < 1 || !seen.Add(category + ":" + entry.Service)) throw Invalid();
                if ((entry.Service == "Unidentified") != (category == "Unknown")) throw Invalid();
                switch (category)
                {
                    case "Close":
                        if (!Study.Contains(entry.Service)) throw Invalid();
                        entry.Level = Level.Close; break;
                    case "Review": entry.Level = Level.Review; break;
                    case "Unknown": entry.Level = Level.Other; break;
                    default: throw Invalid();
                }
                result.Items.Add(entry);
            }
            internal TabImport Parse()
            {
                string format = null;
                int fields = Fields(delegate(string key)
                {
                    switch (key)
                    {
                        case "format": format = Label(); break;
                        case "scannedMinute":
                            var epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                            result.ScannedUtc = epoch.AddTicks(checked(Unsigned() * TimeSpan.TicksPerMinute));
                            break;
                        case "total": result.Total = Number(); break;
                        case "neutral": result.Neutral = Number(); break;
                        case "items":
                            Need('[');
                            if (!Take(']'))
                            {
                                do { Row(); } while (Take(','));
                                Need(']');
                            }
                            break;
                        default: throw Invalid();
                    }
                });
                // Reject hybrids, missing fields and unknown versions, regardless of key order.
                if (result.ScannedUtc.HasValue) {
                    if (format != "rivercheck-tabs-v2" || fields != 5) throw Invalid();
                } else if (format != "rivercheck-tabs-v1" || fields != 4) throw Invalid();
                Skip();
                long total = result.Neutral;
                foreach (var row in result.Items) total += row.Count;
                if (position != text.Length || total != result.Total) throw Invalid();
                return result;
            }
        }
    }
}
