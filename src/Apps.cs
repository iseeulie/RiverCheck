using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace RiverCheck
{
    public class AppGroup
    {
        public string Name, Key;
        public List<Proc> Processes = new List<Proc>();
        public Rule Rule;
    }

    public static class Apps
    {
        // These identities are for display, never for granting permission to close a PID.
        static readonly Regex CodexPackage = new Regex(@"\\openai\.codex(?:primaryruntime)?(?:[._-][^\\]*)?\\");
        static readonly Regex CodexRuntime = new Regex(@"\\(?:codex-runtimes|@openai\\codex|chatgpt|codex\\app|\.codex)\\");
        static readonly Regex WindowsProduct = new Regex(@"windows.*operating system|operating system.*windows|операционная система.*windows|windows.*операционная система",
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
        static readonly Regex WindowsPath = new Regex(@"^[a-z]:\\windows\\|\\(?:system32|syswow64|winsxs|driverstore)\\");
        static readonly Regex SharedProduct = new Regex(@"^(?:microsoft (?:office|365)(?:\s|$)|electron$|\.net(?: framework)?$|java\(tm\)|microsoft windows$)",
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
        static readonly string WinDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows).ToLowerInvariant() + "\\";
        static readonly HashSet<string> Hosts = new HashSet<string>(new[] {
            "svchost", "taskhostw", "dllhost", "conhost", "sihost", "ctfmon", "runtimebroker",
            "applicationframehost", "backgroundtaskhost", "searchhost", "startmenuexperiencehost",
            "shellexperiencehost", "shellhost", "textinputhost", "audiodg", "fontdrvhost",
            "csrss", "dwm", "winlogon", "services", "lsass", "wininit", "smss", "wmiprvse",
            "system", "system idle process", "registry", "memory compression", "secure system"
        });

        static string Stem(Proc p)
        {
            var name = (p.Name ?? "").Trim().ToLowerInvariant();
            return name.EndsWith(".exe", StringComparison.Ordinal) ? name.Substring(0, name.Length - 4) : name;
        }
        static string Location(Proc p)
        {
            return (p.Path ?? "").Replace('/', '\\').ToLowerInvariant();
        }
        static bool WindowsFile(string path)
        {
            return path.StartsWith(WinDir, StringComparison.Ordinal) || WindowsPath.IsMatch(path);
        }
        static bool IsApplication(Proc p)
        {
            if (p.HasWindow) return true;
            if (!p.Owned) return false;
            string path = Location(p), name = Stem(p);
            if (name.Length == 0 || WindowsFile(path)) return false;
            if (path.Length == 0 && Hosts.Contains(name)) return false;
            if (name == "msedgewebview2" && path.Contains(@"\microsoft\edgewebview\")) return false;
            if (name == "nvcontainer" && path.Contains(@"\nvidia corporation\nvcontainer\")) return false;
            return !WindowsProduct.IsMatch(p.Product ?? "");
        }

        // Only join known helper binaries with their parent product. A browser, VPN,
        // chat or runtime category is not an application identity.
        static string Family(string name, string path, string product)
        {
            if (name=="codex-windows-sandbox-service") return "Служба Codex Sandbox";
            if (CodexPackage.IsMatch(path)) return "ChatGPT / Codex";
            if (name.StartsWith("lghub", StringComparison.Ordinal) ||
                name.StartsWith("logi_lamparray_service", StringComparison.Ordinal)) return "Logitech G HUB";
            switch (name)
            {
                case "chatgpt": case "chatgpt-desktop": case "openai.chatgpt": case "openai.codex":
                case "codex": case "codex-code-mode-host": case "codex-computer-use-swift":
                case "codex-app-server": case "codex-exec": case "codex-command-runner":
                case "codex-windows-sandbox": case "codex-windows-sandbox-service": return "ChatGPT / Codex";
                case "node": case "node_repl": case "nodejs": case "bun": case "deno":
                case "uv": case "uvx": case "pwsh": case "powershell":
                    if (CodexRuntime.IsMatch(path)) return "ChatGPT / Codex";
                    break;
                case "sotavpn": case "sotaconnect": case "sota connect": case "kittend": return "Sota Connect";
                case "mullvad": case "mullvad vpn": case "mullvad-daemon": return "Mullvad VPN";
                case "chrome": case "chrome_proxy": return "Google Chrome";
                case "msedge": case "msedge_proxy": return "Microsoft Edge";
                case "brave": case "bravecrashhandler": case "bravecrashhandler64": return "Brave";
                case "firefox": return "Mozilla Firefox";
                case "discord": return "Discord";
                case "discordcanary": return "Discord Canary";
                case "discordptb": return "Discord PTB";
                case "steam": case "steamwebhelper": case "steamservice": return "Steam";
                case "onedrive": case "onedrivestandaloneupdater": return "Microsoft OneDrive";
                case "filecoauth": case "onedrivesyncservice":
                    if (path.Contains(@"\microsoft\onedrive\")) return "Microsoft OneDrive";
                    break;
                case "teams": case "ms-teams": return "Microsoft Teams";
                case "telegram": return "Telegram Desktop";
                case "obs": case "obs32": case "obs64": return "OBS Studio";
                case "bdcam": case "bdcam64": case "bandicam": return "Bandicam";
                case "hvk": case "hvkcm": case "hvkcm64": return "Hot Virtual Keyboard";
                case "yasb": case "yasbc": case "yasb_themes": case "yasb_cloud": return "YASB";
                case "thide": return "THide";
                case "hrc": case "holdemresources": case "holdemresourcescalculator": return "HoldemResources Calculator";
                case "hand2note": case "h2nhost": case "h2nhud": case "h2nimporter": return "Hand2Note";
                case "pokertracker4": case "pokertracker4hud": return "PokerTracker 4";
                case "hm3": case "hm3hud": case "holdemmanager3": return "Holdem Manager 3";
                case "explorer": return "Проводник Windows";
                case "notepad": return "Блокнот";
                case "taskmgr": return "Диспетчер задач";
                case "cmd": return "Командная строка";
            }
            switch (product.ToLowerInvariant())
            {
                case "discord": case "discord system helper":
                    if (path.Contains(@"\discordcanary\")) return "Discord Canary";
                    if (path.Contains(@"\discordptb\")) return "Discord PTB";
                    return "Discord";
                case "google chrome": return "Google Chrome";
                case "logitech g hub": return "Logitech G HUB";
                case "sota connect": return "Sota Connect";
                case "chatgpt": case "openai codex": case "openai.codex": return "ChatGPT / Codex";
            }
            if (name == "update" || name == "updater" || name == "helper" || name == "launcher" ||
                name == "server" || name == "java" || name == "javaw" || name == "electron" || name == "app")
            {
                if (path.Contains(@"\discord\")) return "Discord";
                if (path.Contains(@"\discordcanary\")) return "Discord Canary";
                if (path.Contains(@"\discordptb\")) return "Discord PTB";
                if (path.Contains(@"\google\chrome\application\")) return "Google Chrome";
                if (path.Contains(@"\lghub\")) return "Logitech G HUB";
                if (path.Contains(@"\sota connect\") || path.Contains(@"\sotaconnect\")) return "Sota Connect";
                if (path.Contains(@"\holdemresources\")) return "HoldemResources Calculator";
                if (path.Contains(@"\hand2note\")) return "Hand2Note";
                if (path.Contains(@"\pokertracker 4\")) return "PokerTracker 4";
                if (path.Contains(@"\holdem manager 3\")) return "Holdem Manager 3";
            }
            return null;
        }

        // Keep paths out of the display name and persistent comparison key.
        static string LocalKey(string identity)
        {
            using (var hash = SHA256.Create())
                return "local:" + Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(identity)));
        }
        public static AppGroup Single(Proc p)
        {
            AppGroup row=Identify(p);
            if (Policy.Marked(row.Key) && row.Rule.Level!=Level.Close)
                row.Rule=new Rule {Level=Level.Review,Title=I18n.T("Личная отметка","Personal reminder"),
                    Why=I18n.T("Вы отметили эту программу для проверки перед игрой. ","You marked this app for a check before playing. ")+row.Rule.Why};
            return row;
        }
        static AppGroup Identify(Proc p)
        {
            if (p == null) throw new ArgumentNullException("p");
            string name = Stem(p), path = Location(p);
            string product = (p.Product ?? "").Trim();
            string family = Family(name, path, product);
            var row = new AppGroup { Rule = Policy.Match(p) };
            row.Processes.Add(p);
            if (family != null)
            {
                row.Name = I18n.Display(family);
                row.Key = "app:" + family.ToLowerInvariant();
                return row;
            }

            // A shared OS/runtime product string is not enough to identify an app.
            bool specific = product.Length > 0 && !WindowsProduct.IsMatch(product) && !SharedProduct.IsMatch(product) &&
                !WindowsFile(path) && product.IndexOfAny(new[] { '\\', '/', '\r', '\n', '\t' }) < 0;
            int slash = path.LastIndexOf('\\');
            string directory = slash < 0 ? "" : path.Substring(0, slash);
            row.Name = specific ? product : p.Name;
            if (String.IsNullOrWhiteSpace(row.Name)) row.Name = I18n.T("Без имени","Unnamed");
            row.Key = LocalKey(specific && directory.Length > 0
                ? "product:" + directory + "|" + product.ToLowerInvariant()
                : "file:" + directory + "|" + name);
            return row;
        }

        public static List<AppGroup> List(Snapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            var groups = new Dictionary<string, AppGroup>(StringComparer.Ordinal);
            // At equal severity prefer the explanation for the visible process.
            foreach (Proc p in snapshot.Items.OrderByDescending(x => x.HasWindow))
            {
                var row = Single(p);
                AppGroup group;
                if (!groups.TryGetValue(row.Key, out group)) groups.Add(row.Key, row);
                else
                {
                    group.Processes.Add(p);
                    if (row.Rule.Level < group.Rule.Level) group.Rule = row.Rule;
                }
            }
            // Consider direct children only, with confirmed process identity and ownership.
            // Windows shells and shared hosts launch unrelated software.
            var children=groups.Values.Where(g=>g.Rule.Level<=Level.Review)
                .SelectMany(g=>g.Processes.Where(p=>p.Owned && p.ParentPid>0).Select(p=>new {Parent=p.ParentPid,App=g}))
                .ToLookup(x=>x.Parent);
            foreach (var group in groups.Values.Where(g=>g.Rule.Level==Level.Other)) {
                foreach (Proc proc in group.Processes.Where(p=>p.Owned && IsApplication(p) && !WindowsFile(Location(p)) &&
                    !Hosts.Contains(Stem(p)) && Stem(p)!="explorer" && !Rules.IsRoom(p))) {
                    var child=children[proc.Pid].FirstOrDefault(x=>x.App!=group);
                    if(child==null) continue;
                    group.Rule=new Rule {Level=Level.Review, Title=I18n.T("Связанный процесс","Related process"),
                        Why=I18n.T("Программа запустила ","This app started ")+child.App.Name+
                            I18n.T(". Проверьте дочерний процесс отдельно. Связь сама по себе не указывает на нарушение.",". Check this child process separately. The link alone does not imply a violation.")};
                    break;
                }
            }
            return groups.Values.Where(g => g.Rule.Level != Level.Other || g.Processes.Any(IsApplication))
                .OrderBy(g => g.Rule.Level)
                .ThenByDescending(g => g.Processes.Any(p => p.HasWindow))
                .ThenBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(g => g.Key, StringComparer.Ordinal).ToList();
        }
    }
}
