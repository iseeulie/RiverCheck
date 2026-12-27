using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace RiverCheck
{
    public enum CloseResult { Sent, Gone, Blocked, Failed, Ended, Pending }
    internal enum RemainingState { Exited, SameWindow, OtherWindow, Background, Unknown }
    internal enum ProcessBlock { None, Windows, Protected, Sandbox, Vpn, Service, OtherUser, Identity, Exiting, Multiple, Window, Background, ServiceList }

    // The caller must confirm the individual application with the user first.
    // Sent means a normal close request was posted. The app can cancel or prompt.
    public static class AppCloser
    {
        const StringComparison IgnoreCase = StringComparison.OrdinalIgnoreCase;
        const RegexOptions Flags = RegexOptions.CultureInvariant | RegexOptions.IgnoreCase;
        static readonly Regex SystemName = new Regex(
            @"\A(?:system|idle|registry|memory compression|secure system|smss|csrss|wininit|winlogon|logonui|services|lsass|lsaiso|svchost|sihost|explorer|dwm|fontdrvhost|runtimebroker|taskhostw?|taskmgr|dllhost|conhost|ctfmon|rdpclip|audiodg|spoolsv|wmiprvse|rundll32|userinit|consent|credentialuibroker|applicationframehost|textinputhost|shellhost|shellexperiencehost|startmenuexperiencehost|searchhost|searchapp|searchui|searchindexer|backgroundtaskhost|systemsettings|lockapp|securityhealth\w*|sechealthui|msmpeng|mssense|nissrv|smartscreen|mpcmdrun|trustedinstaller|tiworker|wudfhost|winlogon)\z", Flags);
        static readonly Regex Reserved = new Regex(
            @"rivercheck|vpn|wireguard|mullvad|sota[ _-]?(?:connect|tunnel)|windows[ _-]+(?:defender|security|operating system)|microsoft\.windows\.|защитник windows|безопасность windows|операционная система microsoft", Flags);
        static readonly Regex Drive = new Regex(@"\A[A-Za-z]:\\", Flags);
        static readonly Regex ProtectedTool = new Regex(
            @"(?:anti[- ]?(?:virus|cheat|malware)|endpoint protection|crowdstrike|kaspersky|malwarebytes|bitdefender|sentinelone|sophos|windows security|easyanticheat|battleye|^vg[ck]$|system guard)", Flags);
        static readonly string WindowsRoot = Environment.GetFolderPath(Environment.SpecialFolder.Windows).TrimEnd('\\') + "\\";
        static readonly int Self = SelfId();
        static int busy;

        static int SelfId() { using (var self = Process.GetCurrentProcess()) return self.Id; }
        static bool Excluded(string value)
        {
            if (String.IsNullOrWhiteSpace(value)) return false;
            var tag = new Proc { Name = value.Trim() };
            return SystemName.IsMatch(tag.Name) || Reserved.IsMatch(tag.Name) || ProtectedTool.IsMatch(tag.Name) ||
                IsSandbox(tag) || Rules.IsRoom(tag) || Rules.IsVpn(tag);
        }

        internal static bool IsSandbox(Proc p)
        {
            return p!=null && (p.Name??"").StartsWith("codex-windows-sandbox",IgnoreCase);
        }

        // Cheap snapshot predicate for drawing the button. No file or window access.
        public static bool Eligible(Proc p)
        {
            return p != null && p.WindowCount == 1 && p.WindowHandle != IntPtr.Zero &&
                p.WindowThread != 0 && CanManage(p);
        }

        internal static bool CanManage(Proc p)
        {
            return p != null && p.HasWindow && AllowedImage(p);
        }

        static bool AllowedImage(Proc p)
        {
            if (p == null || p.Pid <= 4 || p.Pid == Self || !p.Owned || p.ServiceHost || p.Restricted || p.Exiting ||
                p.Started <= 0 || String.IsNullOrWhiteSpace(p.Name) || String.IsNullOrEmpty(p.Path)) return false;
            try
            {
                string path = p.Path;
                if (path.Length >= 260 || !Drive.IsMatch(path) || path.IndexOf(':', 2) >= 0 ||
                    path.IndexOf('/') >= 0 || !path.Equals(Path.GetFullPath(path), IgnoreCase) ||
                    !path.EndsWith(".exe", IgnoreCase) || !Path.GetFileNameWithoutExtension(path).Equals(p.Name, IgnoreCase) ||
                    path.StartsWith(WindowsRoot, IgnoreCase) || path.IndexOf(@"\Windows\", IgnoreCase) >= 0 ||
                    path.IndexOf(@"\System32\", IgnoreCase) >= 0 || path.IndexOf(@"\SysWOW64\", IgnoreCase) >= 0)
                    return false;
                if (Excluded(p.Name) || Excluded(p.Product) || Excluded(p.Description) ||
                    Rules.IsRoom(p) || Rules.IsVpn(p) || Rules.IsRoom(new Proc { Name="launcher", Path=path }))
                    return false;
                // Also protect helpers living in a known client or VPN directory.
                foreach (var part in Path.GetDirectoryName(path).Substring(3).Split('\\'))
                    if (Excluded(part)) return false;
                return true;
            }
            catch (Exception) { return false; }
        }

        static bool SameTarget(Proc selected, Proc live)
        {
            return live.Pid == selected.Pid && live.HasWindow && live.WindowCount == 1 &&
                live.WindowHandle == selected.WindowHandle && live.WindowThread == selected.WindowThread;
        }

        internal static bool SameInstance(Proc a, Proc b)
        {
            return a != null && b != null && a.Pid == b.Pid && a.Started > 0 &&
                a.Started == b.Started && a.Owned && b.Owned &&
                !String.IsNullOrEmpty(a.Path) && String.Equals(a.Path,b.Path,IgnoreCase) &&
                !String.IsNullOrEmpty(a.Name) && String.Equals(a.Name,b.Name,IgnoreCase);
        }

        // A background helper never inherits an action from the display group.
        // Standard mode requires a prior window. New background targets also
        // require an explicit advanced action and a verified service inventory.
        internal static bool CanEnd(Proc current, Proc observed, bool advanced=false)
        {
            if (current == null || current.WindowCount < 0) return false;
            if (current.HasWindow) return Eligible(current);
            return current.WindowCount == 0 && current.WindowHandle == IntPtr.Zero &&
                current.WindowThread == 0 &&
                ((advanced && !current.ServiceListUnavailable) || (Eligible(observed) && SameInstance(current,observed))) &&
                AllowedImage(current);
        }

        internal static ProcessBlock Reason(Proc p, Proc observed, bool advanced)
        {
            if (p == null) return ProcessBlock.Identity;
            if (IsSandbox(p)) return ProcessBlock.Sandbox;
            if (Rules.IsVpn(p)) return ProcessBlock.Vpn;
            if (p.ServiceHost) return ProcessBlock.Service;
            if (p.Pid<=4 || SystemName.IsMatch(p.Name??"") || (p.Path??"").StartsWith(WindowsRoot,IgnoreCase))
                return ProcessBlock.Windows;
            if (p.Exiting) return ProcessBlock.Exiting;
            if (p.Restricted || p.Pid==Self || Rules.IsRoom(p) || Excluded(p.Name)) return ProcessBlock.Protected;
            if (!p.Owned) return ProcessBlock.OtherUser;
            if (p.Started<=0 || String.IsNullOrEmpty(p.Path)) return ProcessBlock.Identity;
            if (!AllowedImage(p)) return ProcessBlock.Protected;
            if (p.WindowCount>1) return ProcessBlock.Multiple;
            if (CanEnd(p,observed,advanced)) return ProcessBlock.None;
            if (p.HasWindow || p.WindowCount!=0 || p.WindowHandle!=IntPtr.Zero || p.WindowThread!=0) return ProcessBlock.Window;
            return p.ServiceListUnavailable ? ProcessBlock.ServiceList : ProcessBlock.Background;
        }

        static bool SameDisposition(Proc selected, Proc live)
        {
            if (selected.HasWindow) return SameTarget(selected,live);
            return live.Pid==selected.Pid && !live.HasWindow && live.WindowCount==0 &&
                live.WindowHandle==IntPtr.Zero && live.WindowThread==0;
        }

        // Include siblings and new instances, even if the original process exited.
        internal static RemainingState Remaining(Proc selected, IEnumerable<Proc> related)
        {
            bool running = false, visible = false, unknown = false;
            foreach (var p in related)
            {
                running = true;
                if (p.WindowCount < 0) unknown = true;
                if (p.HasWindow) visible = true;
                if (p.Started == selected.Started && SameTarget(selected, p)) return RemainingState.SameWindow;
            }
            if (unknown) return RemainingState.Unknown;
            if (visible) return RemainingState.OtherWindow;
            return running ? RemainingState.Background : RemainingState.Exited;
        }

        // Null = continue to native identity checks, never an acknowledgement of closure.
        internal static CloseResult? ValidateSnapshot(Proc selected, Snapshot now)
        {
            return Validate(selected,now,null,false);
        }

        internal static CloseResult? Validate(Proc selected, Snapshot now, Proc observed, bool end, bool advanced=false)
        {
            if (now == null || now.RoomOpen || now.Items == null ||
                !(end ? CanEnd(selected,observed,advanced) : Eligible(selected))) return CloseResult.Blocked;
            Proc live = null;
            foreach (var item in now.Items)
            {
                if (item == null || Rules.IsRoom(item)) return CloseResult.Blocked;
                if (item.Pid != selected.Pid) continue;
                if (live != null) return CloseResult.Blocked;
                live = item;
            }
            if (live == null) return CloseResult.Gone;
            if (!SameInstance(selected,live) || !SameDisposition(selected,live) ||
                !(end ? CanEnd(live,observed,advanced) : Eligible(live)))
                return CloseResult.Blocked;
            return null;
        }

        const uint QueryLimited = 0x1000, TokenQuery = 8;
        const uint Terminate = 0x0001, Synchronize = 0x00100000;
        const int ProtectionInfo = 7, TokenElevation = 20;
        const uint Unprotected = 0xfffffffe, CloseMessage = 0x0010;
        const int Owner = 4;
        [DllImport("kernel32.dll")] static extern SafeProcessHandle OpenProcess(uint access, bool inherit, int pid);
        [DllImport("kernel32.dll")] static extern bool TerminateProcess(SafeProcessHandle handle, uint exitCode);
        [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(SafeProcessHandle handle, uint milliseconds);
        [DllImport("kernel32.dll")] static extern bool GetProcessTimes(SafeProcessHandle h, out long creation, out long exit, out long kernel, out long user);
        [DllImport("kernel32.dll")] static extern bool IsProcessCritical(SafeProcessHandle h, out bool critical);
        [DllImport("kernel32.dll")] static extern bool GetExitCodeProcess(SafeProcessHandle h, out uint code);
        [DllImport("kernel32.dll")] static extern bool GetProcessInformation(SafeProcessHandle h, int kind, out uint level, uint size);
        [DllImport("kernel32.dll")] static extern bool ProcessIdToSessionId(int pid, out int session);
        [DllImport("kernel32.dll", CharSet=CharSet.Unicode)] static extern bool QueryFullProcessImageName(SafeProcessHandle h, int flags, StringBuilder path, ref int length);
        [DllImport("advapi32.dll")] static extern bool OpenProcessToken(SafeProcessHandle h, uint access, out SafeFileHandle token);
        [DllImport("advapi32.dll")] static extern bool GetTokenInformation(SafeFileHandle token, int kind, out int value, int size, out int written);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out int pid);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll")] static extern bool IsWindowEnabled(IntPtr window);
        [DllImport("user32.dll")] static extern bool IsHungAppWindow(IntPtr window);
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr window, int command);
        [DllImport("user32.dll", ExactSpelling=true)] static extern bool PostMessageW(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

        static bool SameUser(SafeProcessHandle process, int pid)
        {
            int currentSession, session;
            if (!ProcessIdToSessionId(Self, out currentSession) || currentSession <= 0 ||
                !ProcessIdToSessionId(pid, out session) || session != currentSession) return false;
            bool critical;
            uint level;
            if (!IsProcessCritical(process, out critical) || critical ||
                !GetProcessInformation(process, ProtectionInfo, out level, 4) || level != Unprotected) return false;
            SafeFileHandle token;
            if (!OpenProcessToken(process, TokenQuery, out token)) return false;
            using (token)
            {
                int elevated, written;
                if (token.IsInvalid || !GetTokenInformation(token, TokenElevation, out elevated, 4, out written) ||
                    written != 4 || elevated != 0) return false;
                using (var me = WindowsIdentity.GetCurrent())
                using (var owner = new WindowsIdentity(token.DangerousGetHandle()))
                    return !me.IsSystem && !owner.IsSystem && me.User != null && me.User.Equals(owner.User);
            }
        }

        static bool SameImage(SafeProcessHandle handle, Proc target)
        {
            long creation, exit, kernel, user;
            uint code;
            if (!GetExitCodeProcess(handle,out code) || code != 259 ||
                !GetProcessTimes(handle, out creation, out exit, out kernel, out user) || exit != 0 ||
                creation <= 0 || DateTime.FromFileTimeUtc(creation).Ticks != target.Started) return false;
            var path = new StringBuilder(1024);
            int size = path.Capacity;
            return QueryFullProcessImageName(handle, 0, path, ref size) && target.Path.Equals(path.ToString(), IgnoreCase);
        }

        static bool SameWindow(IntPtr window, int pid, uint thread)
        {
            int owner;
            return window != IntPtr.Zero && thread != 0 && IsWindowVisible(window) && IsWindowEnabled(window) &&
                GetWindow(window, Owner) == IntPtr.Zero && !IsHungAppWindow(window) &&
                GetWindowThreadProcessId(window, out owner) == thread && owner == pid;
        }

        // Run off the UI thread. Only the process selected by the user can receive a message.
        public static CloseResult Request(Proc selected)
        {
            return Run(selected,null,false);
        }

        // Separate, explicit UI confirmation only. A window request has no escalation path.
        internal static CloseResult EndProcess(Proc selected, Proc observed)
        {
            return Run(selected,observed,true);
        }

        internal static CloseResult EndBackground(Proc selected)
        {
            if (selected==null || selected.HasWindow) return CloseResult.Blocked;
            return Run(selected,null,true,true);
        }

        static CloseResult Run(Proc selected, Proc observed, bool end, bool advanced=false)
        {
            if (!(end ? CanEnd(selected,observed,advanced) : Eligible(selected)) ||
                Interlocked.CompareExchange(ref busy, 1, 0) != 0) return CloseResult.Blocked;
            try
            {
                var target = new Proc { Pid=selected.Pid, Name=selected.Name, Started=selected.Started,
                    Path=selected.Path, Product=selected.Product, Description=selected.Description,
                    Owned=selected.Owned, HasWindow=selected.HasWindow, WindowCount=selected.WindowCount,
                    WindowHandle=selected.WindowHandle, WindowThread=selected.WindowThread };
                if (Engine.ClientStarted()) return CloseResult.Blocked;
                var stop = Validate(target, ManagementScan.Take(), observed, end, advanced);
                if (stop.HasValue) return stop.Value;
                if (!Engine.IsLocalFile(target.Path)) return CloseResult.Blocked;
                uint rights = end ? QueryLimited | Terminate | Synchronize : QueryLimited;
                using (var handle = OpenProcess(rights, false, target.Pid))
                {
                    if (handle.IsInvalid || !SameImage(handle, target) || !SameUser(handle, target.Pid)) return CloseResult.Blocked;
                    using (var process = Process.GetProcessById(target.Pid))
                    {
                        if (!target.Name.Equals(process.ProcessName, IgnoreCase)) return CloseResult.Blocked;
                    }
                    if (Engine.ClientStarted()) return CloseResult.Blocked;
                    var probe = new Proc { Pid=target.Pid };
                    Engine.CaptureWindows(new[] { probe });
                    if (!SameDisposition(target, probe) || !SameImage(handle, target) ||
                        (target.HasWindow && !SameWindow(target.WindowHandle, target.Pid, target.WindowThread)))
                        return CloseResult.Blocked;
                    if (end)
                    {
                        // Keep the verified handle pinned through termination and wait.
                        // Never reopen by PID, retry a failure or touch child processes.
                        if (!SameUser(handle,target.Pid) || !TerminateProcess(handle,1)) return CloseResult.Failed;
                        return WaitForSingleObject(handle,1800)==0 ? CloseResult.Ended : CloseResult.Pending;
                    }
                    return PostMessageW(target.WindowHandle, CloseMessage, IntPtr.Zero, IntPtr.Zero)
                        ? CloseResult.Sent : CloseResult.Failed;
                }
            }
            catch (Exception) { return CloseResult.Failed; }
            finally { Interlocked.Exchange(ref busy, 0); }
        }
    }
}
