using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Automation;

namespace RiverCheck
{
    public class BrowserTab
    {
        public int Pid;
        public string Browser, Title;
        // Transient UI Automation identities. Never exported or read from a report.
        internal IntPtr Window;
        internal long Started;
        internal int Position, WindowNumber;
        internal int[] TabId, StripId, ButtonId;
        internal bool Complete;
        internal DateTime ObservedUtc;
    }

    public class TabSnapshot
    {
        public List<BrowserTab> Items = new List<BrowserTab>();
        public string Status = "";
        internal string ActionStatus = "";
        public bool Partial = true;
    }

    // One explicit request, restricted to the browser PIDs in the supplied snapshot.
    // No window text, selected-tab fallback, web documents, values or input events.
    public static partial class BrowserReader
    {
        const int MaxWindows = 16, MaxDepth = 18, MaxNodes = 3600, MaxTabs = 500;
        const int TotalMs = 6000, PerWindowMs = 1900;
        static int busy;
        delegate bool WindowVisitor(IntPtr window, IntPtr state);
        [DllImport("user32")] static extern bool EnumWindows(WindowVisitor visit, IntPtr state);
        [DllImport("user32")] static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32")] static extern bool IsWindowEnabled(IntPtr window);
        [DllImport("user32")] static extern bool IsIconic(IntPtr window);
        [DllImport("user32")] static extern bool IsHungAppWindow(IntPtr window);
        [DllImport("user32")] static extern int GetWindowThreadProcessId(IntPtr window, out int pid);
        [DllImport("user32")] static extern IntPtr GetWindow(IntPtr window, int command);

        static string Label(Proc p)
        {
            if (!p.Owned || p.Started <= 0 || p.Pid <= 0) return null;
            switch ((p.Name ?? "").ToLowerInvariant())
            {
                case "chrome": return "Chrome";
                case "firefox": return "Firefox";
                case "msedge": return "Edge";
                case "brave": return "Brave";
                case "opera": case "opera_gx": return "Opera";
                case "vivaldi": return "Vivaldi";
                case "chromium": return "Chromium";
                case "waterfox": return "Waterfox";
                case "librewolf": return "LibreWolf";
                case "floorp": return "Floorp";
                case "palemoon": return "Pale Moon";
                case "thorium": return "Thorium";
                case "arc": return "Arc";
                case "zen": return "Zen";
                case "yandex": return I18n.T("Яндекс Браузер","Yandex Browser");
                case "browser":
                    if (Regex.IsMatch(p.Product ?? "", "yandex|яндекс", RegexOptions.IgnoreCase)
                        || (p.Path ?? "").IndexOf(@"\YandexBrowser\", StringComparison.OrdinalIgnoreCase) >= 0)
                        return I18n.T("Яндекс Браузер","Yandex Browser");
                    return null;
                default: return null;
            }
        }

        static bool SameWindow(IntPtr hwnd, int pid)
        {
            int owner;
            return GetWindowThreadProcessId(hwnd, out owner) != 0 && owner == pid && IsWindowVisible(hwnd);
        }

        static bool SameProcess(Proc p)
        {
            using (var process = Process.GetProcessById(p.Pid))
                return process.StartTime.ToUniversalTime().Ticks == p.Started &&
                    String.Equals(process.ProcessName, p.Name, StringComparison.OrdinalIgnoreCase);
        }

        // Only return a fixed service name for recognized URL-shaped labels.
        // Never keep a URL, subdomain, path, or query string.
        static readonly Regex Address = new Regex(
            @"(?:[a-z][a-z0-9+.-]{0,24}://|(?:about|data|view-source|mailto|javascript|blob|file|chrome|edge):|\bwww\.|(?:^|\s)(?:[a-z]:\\|\\\\)|(?:^|\s)[^\s/]+\.[^\s/.]+(?:[/#?]|$))",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        static string Caption(string value)
        {
            if (String.IsNullOrWhiteSpace(value) || value.Length > 1000) return "";
            if (Address.IsMatch(value)) {
                var match = Regex.Match(value.Trim(), @"\A(?:https?://)?(?:[a-z0-9-]+\.)*(zenosolver\.com|gtowizard\.com|chatgpt\.com|claude\.ai|gemini\.google\.com)(?:[/?#]\S*)?\z",RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
                if (!match.Success) return "";
                switch(match.Groups[1].Value.ToLowerInvariant()) {
                    case "zenosolver.com": return "Zeno Solver";
                    case "gtowizard.com": return "GTO Wizard";
                    case "chatgpt.com": return "ChatGPT";
                    case "claude.ai": return "Claude";
                    case "gemini.google.com": return "Google Gemini";
                    default: return "";
                }
            }
            string title = Regex.Replace(value, @"[\p{Cc}\p{Cf}\p{Z}]+", " ").Trim();
            return title.Length <= 280 ? title : title.Substring(0, 279) + "…";
        }

        sealed partial class Read
        {
            readonly List<BrowserTab> found = new List<BrowserTab>();
            readonly Stopwatch time = Stopwatch.StartNew();
            volatile bool stopped, limited;
            volatile int windows, checkedWindows, empty, minimized, errors, filtered;
            int visited;
            long until;

            bool Expired()
            {
                if (stopped || visited >= MaxNodes || found.Count >= MaxTabs || time.ElapsedMilliseconds >= until)
                {
                    limited = true;
                    return true;
                }
                return false;
            }

            // Use raw, immediate-child navigation. A filtered walker or a descendant
            // query could cross a Document boundary while looking for matching nodes.
            void Visit(AutomationElement parent, CacheRequest cache, IntPtr hwnd, Proc p, int depth)
            {
                if (Expired()) return;
                if (depth >= MaxDepth) { limited = true; return; }
                var walker = TreeWalker.RawViewWalker;
                var node = walker.GetFirstChild(parent, cache);
                while (node != null && !Expired())
                {
                    visited++;
                    if (node.Cached.ProcessId == p.Pid)
                    {
                        var kind = node.Cached.ControlType;
                        if (kind == ControlType.TabItem)
                        {
                            if (!SameWindow(hwnd, p.Pid) || Expired()) return;
                            var text = node.GetCurrentPropertyValue(AutomationElement.NameProperty, true) as string;
                            string title = Caption(text);
                            position++;
                            if (title.Length == 0) filtered++;
                            else
                            {
                                var tab = new BrowserTab { Pid = p.Pid, Browser = Label(p), Title = title,
                                    Position = position, WindowNumber = checkedWindows + 1, Started = p.Started,
                                    Window = hwnd, ObservedUtc = DateTime.UtcNow };
                                Observe(tab, node, parent, cache, text == title);
                                lock (found)
                                {
                                    if (stopped) return;
                                    found.Add(tab);
                                }
                            }
                            // No recursion into a TabItem. Observe only checks its direct controls.
                        }
                        else if (kind == ControlType.Tab || kind == ControlType.Pane || kind == ControlType.Group
                            || kind == ControlType.ToolBar || kind == ControlType.Custom)
                        {
                            Visit(node, cache, hwnd, p, depth + 1);
                        }
                        // Other nodes, especially Document and Edit, are leaves here.
                    }
                    if (Expired()) return;
                    node = walker.GetNextSibling(node, cache);
                }
            }

            public void Run(Dictionary<int, Proc> browsers)
            {
                try
                {
                    var targets = new List<KeyValuePair<IntPtr, Proc>>();
                    bool complete = EnumWindows(delegate(IntPtr hwnd, IntPtr state)
                    {
                        int pid;
                        Proc p;
                        if (stopped) return false;
                        if (Target != null && hwnd != Target.Window) return true;
                        if (GetWindowThreadProcessId(hwnd, out pid) == 0 || !browsers.TryGetValue(pid, out p)
                            || !IsWindowVisible(hwnd) || GetWindow(hwnd, 4) != IntPtr.Zero) return true;
                        windows++;
                        if (IsIconic(hwnd)) minimized++;
                        if (targets.Count < MaxWindows) targets.Add(new KeyValuePair<IntPtr, Proc>(hwnd, p));
                        else limited = true;
                        return true;
                    }, IntPtr.Zero);
                    if (!complete) { errors++; return; }
                    var cache = new CacheRequest { TreeScope = TreeScope.Element, TreeFilter = Automation.RawViewCondition };
                    cache.Add(AutomationElement.ControlTypeProperty);
                    cache.Add(AutomationElement.ProcessIdProperty);
                    foreach (var pair in targets)
                    {
                        until = Math.Min(TotalMs, time.ElapsedMilliseconds + PerWindowMs);
                        if (Expired()) break;
                        try
                        {
                            var p = pair.Value;
                            var hwnd = pair.Key;
                            if (!SameProcess(p) || !SameWindow(hwnd, p.Pid) || IsHungAppWindow(hwnd)) { errors++; continue; }
                            var root = AutomationElement.FromHandle(hwnd);
                            if (root == null || root.Current.ProcessId != p.Pid ||
                                root.Current.ControlType == ControlType.Document) { errors++; continue; }
                            int previous = found.Count;
                            position = 0;
                            Visit(root, cache, hwnd, p, 0);
                            if (previous == found.Count) empty++;
                            else if (!limited && !Expired() && !IsIconic(hwnd) && SameWindow(hwnd, p.Pid))
                            {
                                lock (found)
                                {
                                    if (stopped) return;
                                    for (int i = previous; i < found.Count; i++) found[i].Complete = true;
                                }
                                if (Target != null) TryClose(p, cache);
                            }
                            checkedWindows++;
                        }
                        catch (Exception) { errors++; } // Provider unavailable, denied or window disappeared.
                    }
                }
                catch (Exception) { errors++; }
                finally { Interlocked.Exchange(ref busy, 0); }
            }

            public TabSnapshot Finish(bool timedOut)
            {
                stopped = true;
                var result = new TabSnapshot();
                lock (found) result.Items.AddRange(found);
                result.Partial=timedOut || limited || errors>0 || filtered>0 || empty>0 ||
                    minimized>0 || windows==0 || checkedWindows!=windows;
                result.Status = I18n.T("Окон браузеров — ","Browser windows: ") + windows + I18n.T(", проверено — ",", checked: ") + checkedWindows +
                    I18n.T(". Доступно заголовков — ",". Available titles: ") + result.Items.Count + ".";
                if (errors != 0) result.Status += I18n.T(" Ошибок доступа — "," Access errors: ") + errors + ".";
                if (timedOut || limited) result.Status += I18n.T(" Достигнут лимит проверки."," Check limit reached.");
                if (filtered > 0) result.Status += I18n.T(" Пропущено заголовков — "," Skipped titles: ") + filtered + ".";
                if (empty > 0 || minimized > 0 || windows > 0)
                    result.Status += I18n.T(" Список может быть неполным, особенно в свёрнутых окнах."," Some tabs may be missing, especially in minimized windows.");
                return result;
            }
        }

        public static TabSnapshot Scan(Snapshot snapshot)
        {
            var browsers = new Dictionary<int, Proc>();
            if (snapshot != null)
                foreach (var p in snapshot.Items)
                    if (p != null && Label(p) != null) browsers[p.Pid] = p;
            if (browsers.Count == 0)
                return new TabSnapshot { Status = I18n.T("Окон для проверки — 0. В снимке нет доступных браузеров.","No accessible browser windows in the snapshot.") };
            if (Interlocked.CompareExchange(ref busy, 1, 0) != 0)
                return new TabSnapshot { Status = I18n.T("Предыдущая проверка ещё ждёт ответа браузера.","The browser is still responding to the last check.") };
            // Some UIA providers can stall inside one synchronous COM call. Bound
            // the wait without spawning helpers or keeping the application alive.
            var read = new Read();
            try
            {
                var worker = new Thread(delegate() { read.Run(browsers); }) { IsBackground = true };
                worker.SetApartmentState(ApartmentState.MTA);
                worker.Start();
                return read.Finish(!worker.Join(TotalMs + 100));
            }
            catch (Exception)
            {
                Interlocked.Exchange(ref busy, 0);
                return new TabSnapshot { Status = I18n.T("Не удалось начать проверку окон браузера.","Could not start checking browser windows.") };
            }
        }
    }
}
