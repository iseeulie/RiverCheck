using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Cache;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace RiverCheck
{
    // Data only. Neither a local catalog nor a remote one can supply display text,
    // an endpoint, a regular expression, an action, or a severity higher than Review.
    public static class Updates
    {
        internal const int Limit = 131072;
        static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        static readonly Regex Repo = new Regex(@"\A[A-Za-z0-9](?:[A-Za-z0-9-]{0,37}[A-Za-z0-9])?/[A-Za-z0-9][A-Za-z0-9_.-]{0,99}\z");
        static readonly Regex Release = new Regex(@"\A(?:0|[1-9][0-9]{0,3})(?:\.(?:0|[1-9][0-9]{0,3})){2}(?:-rc\.[1-9][0-9]{0,3})?\z");
        static readonly Regex Domain = new Regex(@"\A(?:[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?\.)+[a-z]{2,24}\z");
        static readonly Regex Brand = new Regex(@"\A[a-zA-Z0-9а-яА-ЯёЁ][a-zA-Z0-9а-яА-ЯёЁ +_-]{1,63}\z");
        static readonly Regex Vendor = new Regex(@"\A[a-zA-Z0-9а-яА-ЯёЁ][a-zA-Z0-9а-яА-ЯёЁ ,_-]{1,79}(?:\.| L\.L\.C\.)?\z");
        static readonly Regex Exe = new Regex(@"\A[a-zA-Z0-9а-яА-ЯёЁ][a-zA-Z0-9а-яА-ЯёЁ ._+-]{0,74}\.exe\z");
        static readonly Regex Sections = new Regex(@"\s+[–—\-:]\s+|[|·•»›]");
        static readonly string Repository = ReadRepository();

        static string Say(bool english, string ru, string en) { return english ? I18n.Translate(en) : ru; }

        // Only the executable's embedded resource selects the repository.
        internal static string RepositoryId(string value)
        {
            string s = (value ?? "").Trim();
            return Repo.IsMatch(s) && !s.Contains("..") && !s.EndsWith(".", StringComparison.Ordinal) ? s : "";
        }
        static string ReadRepository()
        {
            using (var stream = typeof(Updates).Assembly.GetManifestResourceStream("RiverCheck.Repository"))
                return stream == null || stream.Length > 256 ? "" :
                    RepositoryId(Encoding.UTF8.GetString(Bounded(stream)).TrimStart('\uFEFF'));
        }

        internal static byte[] Bounded(Stream input)
        {
            using (var data = new MemoryStream())
            {
                var block = new byte[8192];
                int read;
                while ((read = input.Read(block, 0, block.Length)) != 0)
                {
                    if (data.Length + read > Limit) throw new InvalidDataException();
                    data.Write(block, 0, read);
                }
                return data.ToArray();
            }
        }

        internal sealed class Catalog
        {
            internal long Revision;
            internal string Latest;
            readonly Dictionary<string,string> records = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);

            internal static Catalog Parse(byte[] bytes)
            {
                if (bytes == null || bytes.Length == 0 || bytes.Length > Limit) throw new InvalidDataException();
                string text = Utf8.GetString(bytes).Replace("\r\n", "\n");
                if (text.StartsWith("\uFEFF", StringComparison.Ordinal)) text = text.Substring(1);
                if (text.EndsWith("\n", StringComparison.Ordinal)) text = text.Substring(0, text.Length-1);
                string[] lines = text.Split('\n');
                if (lines.Length < 2 || lines.Length > 2049) throw new InvalidDataException();
                var result = new Catalog();
                string[] h = lines[0].Split('\t');
                DateTime date;
                if (h.Length != 3 || h[0] != "RiverCheck/1" || !Regex.IsMatch(h[1], @"\A[0-9]{10}\z") ||
                    !DateTime.TryParseExact(h[1].Substring(0, 8), "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date)
                    || !Release.IsMatch(h[2])) throw new InvalidDataException();
                result.Revision = Int64.Parse(h[1], CultureInfo.InvariantCulture);
                result.Latest = h[2];
                for (int i=1; i<lines.Length; i++)
                {
                    var f = lines[i].Split('\t');
                    if (f.Length != 3) throw new InvalidDataException();
                    string kind = f[0], category = f[1], value = f[2];
                    switch (category)
                    {
                        case "study": case "ai": case "capture": case "remote": case "macro": break;
                        default: throw new InvalidDataException();
                    }
                    bool valid = kind == "exe" ? Exe.IsMatch(value) :
                        kind == "brand" ? Brand.IsMatch(value) :
                        kind == "vendor" ? Vendor.IsMatch(value) :
                        kind == "domain" && value.Length <= 128 && Domain.IsMatch(value);
                    string key = kind + ":" + value;
                    if (!valid || value.Trim() != value || value.Contains("..") || value.Contains("  ") ||
                        result.records.ContainsKey(key)) throw new InvalidDataException();
                    result.records.Add(key, category);
                }
                return result;
            }
            Rule Find(string kind, string value, bool english)
            {
                string category;
                if (String.IsNullOrEmpty(value) || value.Length > 128 || !records.TryGetValue(kind + ":" + value, out category)) return null;
                string title;
                switch (category)
                {
                    case "study": title = Say(english, "Покерная аналитика", "Poker analysis"); break;
                    case "ai": title = Say(english, "ИИ-помощник", "AI assistant"); break;
                    case "capture": title = Say(english, "Захват экрана", "Screen capture"); break;
                    case "remote": title = Say(english, "Удалённый доступ", "Remote access"); break;
                    default: title = Say(english, "Макросы и кликеры", "Macros and clickers"); break;
                }
                return new Rule { Level = Level.Review, Title = title, Why = Say(english,
                    "Совпадение с локальной базой. Проверьте назначение и активные функции программы или вкладки.",
                    "Local catalog match. Check the purpose and active features of this app or tab.") };
            }
            internal Rule Match(Proc p, bool english)
            {
                if (p == null) return null;
                string file = p.Name ?? "";
                if (!file.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) file += ".exe";
                return Find("exe", file, english) ?? Find("brand", (p.Product ?? "").Trim(), english)
                    ?? (p.Signature == "valid" ? Find("vendor", (p.Publisher ?? "").Trim(), english) : null);
            }
            internal Rule Tab(string title, bool english)
            {
                if (String.IsNullOrWhiteSpace(title) || title.Length > 512) return null;
                foreach (string part in Sections.Split(title))
                {
                    var s = part.Trim();
                    var brand = Find("brand", s, english);
                    if (brand != null) return brand;
                    if (s.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) s = s.Substring(8);
                    else if (s.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) s = s.Substring(7);
                    int end = s.IndexOfAny(new[] { '/', '?', '#' });
                    if (end >= 0) s = s.Substring(0, end);
                    var match = Find("domain", s, english);
                    if (match == null && s.StartsWith("www.", StringComparison.OrdinalIgnoreCase))
                        match = Find("domain", s.Substring(4), english);
                    if (match != null) return match;
                }
                return null;
            }
        }

        internal static Catalog Embedded()
        {
            try
            {
                using (var stream = typeof(Updates).Assembly.GetManifestResourceStream("RiverCheck.Catalog"))
                    if (stream != null) return Catalog.Parse(Bounded(stream));
            }
            catch (InvalidDataException) {}
            catch (DecoderFallbackException) {}
            catch (IOException) {}
            // A missing or malformed build resource must not disable static rules.
            return new Catalog();
        }

        // Never follow a UNC path, a mapped share, a symlink, or a cloud placeholder.
        internal static string LocalPath(string path, bool creating, string extension = ".tsv")
        {
            if (String.IsNullOrEmpty(path) || !Regex.IsMatch(path, @"\A[A-Za-z]:\\") || path.IndexOf(':', 2) != -1 ||
                !path.EndsWith(extension, StringComparison.OrdinalIgnoreCase) ||
                !String.Equals(path, Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException();
            var drive = new DriveInfo(path.Substring(0,3));
            if (drive.DriveType != DriveType.Fixed && drive.DriveType != DriveType.Removable) throw new InvalidDataException();
            const FileAttributes block = FileAttributes.ReparsePoint | FileAttributes.Offline | (FileAttributes)0x40000 | (FileAttributes)0x400000;
            int end = 2;
            do
            {
                end = path.IndexOf('\\', end + 1);
                string part = end < 0 ? path : path.Substring(0,end);
                try { if ((File.GetAttributes(part) & block) != 0) throw new InvalidDataException(); }
                catch (FileNotFoundException) { if (!creating) throw; }
                catch (DirectoryNotFoundException) { if (!creating) throw; }
            } while (end >= 0);
            return path;
        }
        internal static byte[] ReadFile(string path)
        {
            using (var file = new FileStream(LocalPath(path, false), FileMode.Open, FileAccess.Read, FileShare.Read))
                return Bounded(file);
        }

        internal sealed class Store
        {
            readonly Catalog builtIn;
            readonly string path;
            readonly object gate = new object();
            internal volatile Catalog Active;
            internal Store(Catalog builtIn, string cache)
            {
                this.builtIn = Active = builtIn;
                path = cache;
                try
                {
                    var cached = Catalog.Parse(ReadFile(cache));
                    if (cached.Revision > builtIn.Revision) Active = cached;
                }
                catch (Exception) { /* An absent, unreadable or invalid cache never prevents startup. */ }
            }
            internal bool Install(byte[] bytes)
            {
                Catalog next = Catalog.Parse(bytes);
                lock (gate)
                {
                    if (next.Revision <= Active.Revision) return false;
                    string dir = Path.GetDirectoryName(LocalPath(path, true));
                    Directory.CreateDirectory(dir);
                    string temp = Path.Combine(dir, Guid.NewGuid().ToString("N") + ".tmp");
                    try
                    {
                        using (var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                        {
                            file.Write(bytes, 0, bytes.Length);
                            file.Flush(true);
                        }
                        if (File.Exists(path)) File.Replace(temp, path, null);
                        else File.Move(temp, path);
                        Active = next;
                        return true;
                    }
                    finally { try { File.Delete(temp); } catch (IOException) {} catch (UnauthorizedAccessException) {} }
                }
            }
            internal void Reset()
            {
                lock (gate)
                {
                    if (File.Exists(LocalPath(path, true))) File.Delete(path);
                    Active = builtIn;
                }
            }
        }
        static class Local
        {
            internal static readonly Store Database = new Store(Embedded(), Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RiverCheck", "catalog.tsv"));
        }
        static volatile string reported = "";
        public static bool Configured { get { return Repository.Length > 0; } }
        public static string ReleasesUrl { get { return Configured ? "https://github.com/" + Repository + "/releases" : ""; } }
        public static string DatabaseVersion { get { return Local.Database.Active.Revision.ToString("D10", CultureInfo.InvariantCulture); } }
        public static string LatestVersion { get { return reported; } }
        static string InstalledVersion()
        {
            var assembly = typeof(Updates).Assembly;
            var info = (AssemblyInformationalVersionAttribute)Attribute.GetCustomAttribute(assembly,
                typeof(AssemblyInformationalVersionAttribute));
            if (info != null && Release.IsMatch(info.InformationalVersion ?? "")) return info.InformationalVersion;
            var v = assembly.GetName().Version;
            return new Version(v.Major, v.Minor, Math.Max(0, v.Build)).ToString();
        }
        static int Candidate(string s)
        {
            int dash = s.IndexOf('-');
            return dash < 0 ? Int32.MaxValue : Int32.Parse(s.Substring(dash+4), CultureInfo.InvariantCulture);
        }
        internal static bool IsNewer(string available, string installed)
        {
            if (!Release.IsMatch(available ?? "") || !Release.IsMatch(installed ?? "")) return false;
            int cmp = new Version(available.Split('-')[0]).CompareTo(new Version(installed.Split('-')[0]));
            return cmp > 0 || (cmp == 0 && Candidate(available) > Candidate(installed));
        }
        public static bool NewRelease { get { return IsNewer(reported, InstalledVersion()); } }
        public static Rule Match(Proc p, bool english = false) { return Local.Database.Active.Match(p, english); }
        public static Rule Tab(string title, bool english = false) { return Local.Database.Active.Tab(title, english); }

        static byte[] Fetch()
        {
            if (!Configured) throw new InvalidOperationException();
            // Legacy csc builds may otherwise default to TLS 1.0. This is the
            // standalone application's only HTTP client. Keep modern OS defaults.
            if (ServicePointManager.SecurityProtocol != SecurityProtocolType.SystemDefault)
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            var request = (HttpWebRequest)WebRequest.Create("https://raw.githubusercontent.com/" + Repository + "/main/data/catalog.tsv");
            request.Proxy = null;
            request.AllowAutoRedirect = false;
            request.UseDefaultCredentials = false;
            request.UserAgent = "RiverCheck";
            request.AutomaticDecompression = DecompressionMethods.None;
            request.CachePolicy = new RequestCachePolicy(RequestCacheLevel.NoCacheNoStore);
            request.Timeout = request.ReadWriteTimeout = 5000;
            request.MaximumResponseHeadersLength = 32;
            request.KeepAlive = false;
            // A hard caller deadline also covers DNS and a server sending one byte at a time.
            // The worker only returns bytes. It cannot install anything after a timeout.
            var job = Task.Factory.StartNew(delegate
            {
                try
                {
                    using (var response = (HttpWebResponse)request.GetResponse())
                    {
                        if (response.StatusCode != HttpStatusCode.OK || response.ContentLength > Limit ||
                            !String.IsNullOrEmpty(response.ContentEncoding)) throw new InvalidDataException();
                        using (var stream = response.GetResponseStream()) return Bounded(stream);
                    }
                }
                catch (WebException e)
                {
                    if (e.Response != null) e.Response.Close();
                    return null;
                }
                catch (Exception) { return null; }
            }, CancellationToken.None, TaskCreationOptions.None, TaskScheduler.Default);
            if (job.Wait(6500)) return job.Result;
            ThreadPool.QueueUserWorkItem(delegate { try { request.Abort(); } catch (Exception) {} });
            return null;
        }

        static string Installed(bool changed, bool english)
        {
            return Say(english, changed ? "База обновлена до версии " : "Новой версии базы нет. Активна версия ",
                changed ? "Catalog updated to " : "No newer catalog. Active version ") + DatabaseVersion + ".";
        }
        // UI calls these operations only after an explicit user action.
        public static string Check(bool english)
        {
            if (!Configured) return Say(english, "Репозиторий не задан. Используйте импорт файла TSV.",
                "No repository is configured. Import a TSV file instead.");
            try
            {
                byte[] bytes = Fetch();
                var latest = Catalog.Parse(bytes).Latest;
                bool changed = Local.Database.Install(bytes);
                reported = latest;
                return Installed(changed, english) + " " + (NewRelease
                    ? String.Format(CultureInfo.InvariantCulture, Say(english, "Доступна версия RiverCheck {0}.", "RiverCheck {0} is available."), latest)
                    : Say(english, "Более новой версии приложения в базе нет.", "The catalog lists no newer app version."));
            }
            catch (Exception)
            {
                return Say(english, "Не удалось проверить обновления. Текущая база сохранена.",
                    "Could not check for updates. The current catalog was kept.");
            }
        }
        public static string Import(string path, bool english)
        {
            try { return Installed(Local.Database.Install(ReadFile(path)), english); }
            catch (Exception)
            {
                return Say(english, "Импорт не выполнен. Проверьте формат TSV, локальный путь и доступ к файлу. Текущая база сохранена.",
                    "Import failed. Check the TSV format, local path and file access. The current catalog was kept.");
            }
        }
        public static string Reset(bool english)
        {
            try
            {
                Local.Database.Reset();
                return Say(english, "Восстановлена встроенная база ", "Restored the bundled catalog ") + DatabaseVersion + ".";
            }
            catch (Exception)
            {
                return Say(english, "Не удалось удалить кэш. Текущая база сохранена.",
                    "Could not delete the cache. The current catalog was kept.");
            }
        }
    }
}
