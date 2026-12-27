using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows.Automation;

namespace RiverCheck
{
    internal enum TabCloseResult { Blocked, Sent, Uncertain }
    internal enum TabAvailability { Ready, Unavailable, Expired, Duplicate, Last }
    internal enum TabOutcome { Gone, Present, Unknown }

    public static partial class BrowserReader
    {
        internal const int TabAgeMinutes = 5;
        static bool ValidId(int[] id) { return id != null && id.Length > 0; }
        static bool SameId(int[] a, int[] b) { return ValidId(a) && ValidId(b) && a.SequenceEqual(b); }

        static bool SameWindow(BrowserTab a, BrowserTab b)
        {
            return a.Pid == b.Pid && a.Started == b.Started && a.Window == b.Window;
        }

        static bool Fresh(BrowserTab tab)
        {
            var age = DateTime.UtcNow - tab.ObservedUtc;
            return age >= TimeSpan.Zero && age < TimeSpan.FromMinutes(TabAgeMinutes);
        }

        internal static TabAvailability Availability(BrowserTab tab, List<BrowserTab> items)
        {
            if (tab == null || items == null || !items.Contains(tab) || !tab.Complete ||
                tab.Pid <= 0 || tab.Window == IntPtr.Zero || tab.Started <= 0 || tab.Position <= 0 ||
                String.IsNullOrEmpty(tab.Title) || tab.Title != Caption(tab.Title) ||
                !ValidId(tab.TabId) || !ValidId(tab.StripId)) return TabAvailability.Unavailable;
            if (!Fresh(tab)) return TabAvailability.Expired;
            var window = items.Where(t => SameWindow(t, tab)).ToList();
            if (window.Count(t => t.Title == tab.Title) != 1) return TabAvailability.Duplicate;
            if (window.Count == 1) return TabAvailability.Last;
            if (window.Count(t => SameId(t.TabId, tab.TabId)) != 1 ||
                window.Count(t => SameId(t.StripId, tab.StripId) && t.Complete && ValidId(t.TabId)) < 2 ||
                !ValidId(tab.ButtonId) || window.Count(t => SameId(t.ButtonId, tab.ButtonId)) != 1)
                return TabAvailability.Unavailable;
            return TabAvailability.Ready;
        }

        internal static bool Matches(BrowserTab wanted, BrowserTab current)
        {
            return current != null && wanted != null && wanted.Complete && current.Complete &&
                SameWindow(wanted, current) && wanted.Browser == current.Browser &&
                wanted.Title == current.Title && wanted.Position == current.Position &&
                SameId(wanted.TabId, current.TabId) && SameId(wanted.StripId, current.StripId) &&
                SameId(wanted.ButtonId, current.ButtonId) && Fresh(wanted);
        }

        internal static TabOutcome Outcome(BrowserTab wanted, TabSnapshot after)
        {
            if (after == null || wanted == null) return TabOutcome.Unknown;
            var window = after.Items.Where(t => SameWindow(wanted, t)).ToList();
            var match = window.FirstOrDefault(t => SameId(t.TabId, wanted.TabId));
            if (match != null && match.Title == wanted.Title) return TabOutcome.Present;
            // An inaccessible window, renamed tab or filtered list is not evidence of closure.
            if (after.Partial || match != null || window.Count == 0 ||
                window.Any(t => !t.Complete || !ValidId(t.TabId) || t.Title == wanted.Title) ||
                !window.Any(t => SameId(t.StripId, wanted.StripId))) return TabOutcome.Unknown;
            return TabOutcome.Gone;
        }

        internal static bool CloseLabel(string text)
        {
            switch ((text ?? "").Trim().ToLowerInvariant())
            {
                case "close": case "close tab":
                case "закрыть": case "закрыть вкладку":
                case "schließen": case "tab schließen":
                case "cerrar": case "cerrar pestaña":
                case "fechar": case "fechar aba": case "fechar guia": return true;
                default: return false;
            }
        }

        sealed partial class Read
        {
            public BrowserTab Target;
            int position, invocation;
            AutomationElement candidate;
            BrowserTab selected;
            public TabCloseResult Result;

            // UIA calls can stall. If the timeout wins, this worker can never start an invocation.
            public TabCloseResult Cancel()
            {
                stopped = true;
                return Interlocked.CompareExchange(ref invocation, -1, 0) == 0
                    ? TabCloseResult.Blocked : TabCloseResult.Uncertain;
            }

            AutomationElement CloseButton(AutomationElement item, CacheRequest cache, int pid)
            {
                var walker = TreeWalker.RawViewWalker;
                AutomationElement button = null;
                int count = 0;
                for (var child = walker.GetFirstChild(item, cache); child != null;
                    child = walker.GetNextSibling(child, cache))
                {
                    if (++count > 12 || Expired()) return null;
                    // Do not inspect documents, read page text or traverse child subtrees.
                    if (child.Cached.ProcessId != pid || child.Cached.ControlType != ControlType.Button) continue;
                    if (!CloseLabel(child.Current.Name)) continue;
                    if (button != null || !child.Current.IsEnabled) return null;
                    button = child;
                }
                return button;
            }

            void Observe(BrowserTab tab, AutomationElement item, AutomationElement parent, CacheRequest cache, bool exact)
            {
                try
                {
                    tab.TabId = item.GetRuntimeId();
                    tab.StripId = parent.GetRuntimeId();
                    if (!exact || Expired()) return;
                    var button = CloseButton(item, cache, tab.Pid);
                    if (button == null) return;
                    object pattern;
                    if (!button.TryGetCurrentPattern(InvokePattern.Pattern, out pattern)) return;
                    tab.ButtonId = button.GetRuntimeId();
                    if (Target != null && SameId(Target.TabId, tab.TabId))
                    {
                        selected = tab;
                        candidate = item;
                    }
                }
                catch (Exception) { tab.ButtonId = null; } // Keep read-only titles on unsupported browsers.
            }

            // The other tab might have disappeared during the provider calls above.
            // Look for a still-present direct sibling on the very same tab strip.
            bool HasSibling(AutomationElement owner, CacheRequest cache, int pid)
            {
                var walker = TreeWalker.RawViewWalker;
                for (int direction = 0; direction < 2; direction++)
                {
                    var item = owner;
                    for (int n = 0; n < 12 && !Expired(); n++)
                    {
                        item = direction == 0 ? walker.GetNextSibling(item, cache) : walker.GetPreviousSibling(item, cache);
                        if (item == null) break;
                        if (item.Cached.ProcessId != pid || item.Cached.ControlType != ControlType.TabItem) continue;
                        var id = item.GetRuntimeId();
                        if (!SameId(id, Target.TabId) && found.Any(t => SameId(t.TabId, id) &&
                            SameId(t.StripId, Target.StripId))) return true;
                    }
                }
                return false;
            }

            void TryClose(Proc p, CacheRequest cache)
            {
                if (!Matches(Target, selected) || Availability(selected, found) != TabAvailability.Ready ||
                    candidate == null || Expired() || Engine.ClientStarted()) return;

                var walker = TreeWalker.RawViewWalker;
                var button = CloseButton(candidate, cache, p.Pid);
                object pattern;
                if (button == null || !SameId(Target.ButtonId, button.GetRuntimeId()) ||
                    !button.TryGetCurrentPattern(InvokePattern.Pattern, out pattern)) return;
                var owner = walker.GetParent(button);
                if (owner == null || owner.Current.ProcessId != p.Pid || owner.Current.ControlType != ControlType.TabItem ||
                    !SameId(owner.GetRuntimeId(), Target.TabId) || !HasSibling(owner, cache, p.Pid) ||
                    owner.Current.Name != Target.Title ||
                    !SameId(walker.GetParent(owner).GetRuntimeId(), Target.StripId) ||
                    !SameProcess(p) || !SameWindow(Target.Window, p.Pid) || IsIconic(Target.Window) ||
                    IsHungAppWindow(Target.Window) || !IsWindowEnabled(Target.Window) || GetWindow(Target.Window, 4) != IntPtr.Zero ||
                    !Fresh(Target) || Expired()) return;

                if (Interlocked.CompareExchange(ref invocation, 1, 0) != 0) return;
                Result = TabCloseResult.Uncertain;
                ((InvokePattern)pattern).Invoke();
                Result = TabCloseResult.Sent;
            }
        }

        // Only an explicitly confirmed, in-memory tab can reach this path. No input simulation.
        internal static TabCloseResult Close(BrowserTab wanted, Snapshot now)
        {
            if (wanted == null || !wanted.Complete || !Fresh(wanted) || !ValidId(wanted.ButtonId) ||
                now == null || now.RoomOpen || now.Items == null ||
                now.Items.Any(p => p == null || Rules.IsRoom(p))) return TabCloseResult.Blocked;
            var matches = now.Items.Where(p => p.Pid == wanted.Pid).ToList();
            if (matches.Count != 1 || matches[0].Started != wanted.Started ||
                String.IsNullOrEmpty(wanted.Browser) || Label(matches[0]) != wanted.Browser ||
                Interlocked.CompareExchange(ref busy, 1, 0) != 0) return TabCloseResult.Blocked;

            var read = new Read { Target = wanted };
            bool started = false;
            try
            {
                var browsers = new Dictionary<int, Proc> { { wanted.Pid, matches[0] } };
                var worker = new Thread(delegate() { read.Run(browsers); }) { IsBackground = true };
                worker.SetApartmentState(ApartmentState.MTA);
                worker.Start();
                started = true;
                return worker.Join(PerWindowMs + 250) ? read.Result : read.Cancel();
            }
            catch (Exception)
            {
                if (!started) Interlocked.Exchange(ref busy, 0);
                return read.Cancel();
            }
        }
    }
}
