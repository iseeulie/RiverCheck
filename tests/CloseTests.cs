using System;
using System.Diagnostics;

namespace RiverCheck
{
    // Pure checks on synthetic rows. Never send requests or enumerate windows.
    public static class CloseTests
    {
        static int count;
        static void Check(bool result, string description)
        {
            if (!result) throw new InvalidOperationException(description);
            count++;
        }
        static Proc Item(string name="ExampleEditor")
        {
            return new Proc { Pid=Int32.MaxValue, Name=name, Path=@"C:\Example\" + name + ".exe",
                Owned=true, HasWindow=true, Started=123, WindowCount=1, WindowHandle=new IntPtr(101), WindowThread=17 };
        }
        static void Refuse(Action<Proc> edit, string description)
        {
            var p=Item();
            edit(p);
            Check(!AppCloser.Eligible(p), description);
        }
        static CloseResult? Compare(Proc current)
        {
            var snapshot=new Snapshot();
            snapshot.Items.Add(current);
            return AppCloser.ValidateSnapshot(Item(),snapshot);
        }
        static Proc Background(string name="ExampleEditor")
        {
            var p=Item(name);
            p.HasWindow=false;
            p.WindowCount=0;
            p.WindowHandle=IntPtr.Zero;
            p.WindowThread=0;
            return p;
        }
        static Snapshot Rows(params Proc[] rows)
        {
            var snapshot=new Snapshot();
            snapshot.Items.AddRange(rows);
            return snapshot;
        }
        static void DifferentInstance(Action<Proc> edit, string label)
        {
            var other=Background();
            edit(other);
            Check(!AppCloser.SameInstance(Item(),other) && !AppCloser.SameInstance(other,Item()),
                label+" invalidates identity in both directions");
            Check(!AppCloser.CanEnd(other,Item()),label+" cannot inherit the window");
            Check(AppCloser.Validate(Background(),Rows(other),Item(),true)==CloseResult.Blocked,
                label+" rejected on rescan");
        }
        static void AdvancedChecks()
        {
            var fresh=Background();
            Check(AppCloser.Reason(fresh,null,false)==ProcessBlock.Background,"explain disabled action");
            Check(AppCloser.CanEnd(fresh,null,true) && !AppCloser.CanEnd(fresh,null,false),"session opt-in");
            Check(!AppCloser.Validate(fresh,Rows(Background()),null,true,true).HasValue,"same background identity");
            Check(AppCloser.Validate(fresh,Rows(Item()),null,true,true)==CloseResult.Blocked,"new window requires new consent");
            Check(AppCloser.Validate(fresh,Rows(fresh,fresh),null,true,true)==CloseResult.Blocked,"ambiguous PID");
            var room=Rows(fresh);room.RoomOpen=true;
            Check(AppCloser.Validate(fresh,room,null,true,true)==CloseResult.Blocked,"client open");
            foreach(var edit in new Action<Proc>[] {p=>p.Started=0,p=>p.Started++,p=>p.Owned=false,p=>p.Path="",
                p=>p.Restricted=true,p=>p.Exiting=true,p=>p.ServiceHost=true,p=>p.ServiceListUnavailable=true,
                p=>p.WindowCount=-1,p=>p.WindowHandle=new IntPtr(8),p=>p.Path=@"D:\Other\ExampleEditor.exe"}) {
                var changed=Background();edit(changed);
                Check(AppCloser.Validate(fresh,Rows(changed),null,true,true)==CloseResult.Blocked,"advanced identity guard");
            }
            foreach(string name in new[]{"codex-windows-sandbox-service","codex-windows-sandbox","MsMpEng",
                "Mullvad","mullvad-daemon","SotaVPN","sota-connect","lsass","system","csrss","RiverCheck",
                "svchost","explorer","ExampleAntiCheat","PokerStars","WireGuard"}){
                Check(!AppCloser.CanEnd(Background(name),null,true),"protected in advanced mode "+name);
                Check(!AppCloser.Eligible(Item(name)),"window remains protected "+name);
            }
            Check(AppCloser.Reason(Background("codex-windows-sandbox-service"),null,true)==ProcessBlock.Sandbox,"sandbox message");
            Check(AppCloser.Reason(Background("mullvad-daemon"),null,true)==ProcessBlock.Vpn,"vpn message");
            var managed=Rows(fresh);
            ManagementScan.Attach(managed);
            Check(AppCloser.Reason(fresh,null,true)==ProcessBlock.ServiceList && !AppCloser.CanEnd(fresh,null,true),"SCM unavailable");
            managed.Services=new System.Collections.Generic.List<ServiceTarget>{new ServiceTarget{Pid=fresh.Pid}};
            ManagementScan.Attach(managed);
            Check(AppCloser.Reason(fresh,null,true)==ProcessBlock.Service && !AppCloser.CanEnd(fresh,Item(),true),"service host never force ended");
            managed.Services.Clear();ManagementScan.Attach(managed);
            Check(AppCloser.CanEnd(fresh,null,true),"service list verified");
        }
        static void EndChecks()
        {
            var window=Item();
            var tray=Background();
            Check(AppCloser.CanEnd(window,null),"single eligible visible process");
            Check(!AppCloser.CanEnd(null,window),"no process selected");
            Check(!AppCloser.CanEnd(tray,null),"no window history for background process");
            Check(!AppCloser.CanEnd(tray,Background()),"background history is insufficient");
            Check(!AppCloser.SameInstance(null,tray) && !AppCloser.SameInstance(window,null),"missing identity");
            Check(AppCloser.SameInstance(window,tray),"identity survives hiding the window");
            Check(AppCloser.CanEnd(tray,window),"same process after hiding the window");
            Check(!AppCloser.Eligible(tray),"hidden process cannot receive normal window close");
            var chat=Item("ChatGPT");
            var hiddenChat=Background("ChatGPT");
            Check(AppCloser.CanEnd(hiddenChat,chat),"ChatGPT window moved to tray");
            var sibling=Background("ChatGPT");sibling.Pid--;sibling.ParentPid=chat.Pid;
            var codex=Background("codex");codex.Pid-=2;codex.ParentPid=chat.Pid;
            Check(!AppCloser.SameInstance(chat,sibling) && !AppCloser.CanEnd(sibling,chat),
                "same executable and time with different PID");
            Check(!AppCloser.CanEnd(codex,chat),"Codex child cannot inherit a ChatGPT target");
            Check(AppCloser.Validate(sibling,Rows(sibling,hiddenChat),chat,true)==CloseResult.Blocked,
                "invalid background selection despite a valid sibling in the list");
            Check(AppCloser.Validate(hiddenChat,Rows(sibling,codex),chat,true)==CloseResult.Gone,
                "no fallback to another family member when the target exited");
            Check(!AppCloser.Validate(hiddenChat,Rows(sibling,Background("ChatGPT"),codex),chat,true).HasValue,
                "only the matching PID proceeds to native checks");
            var casing=Background("exampleeditor");casing.Path=casing.Path.ToUpperInvariant();
            Check(AppCloser.SameInstance(window,casing) && AppCloser.CanEnd(casing,window),
                "Windows name and path casing");
            DifferentInstance(p=>p.Started++,"reused PID");
            DifferentInstance(p=>p.Started=0,"inaccessible start time");
            DifferentInstance(p=>p.Owned=false,"different owner");
            DifferentInstance(p=>p.Path=@"D:\Other\ExampleEditor.exe","different path");
            DifferentInstance(p=>p.Path="","missing image path");
            DifferentInstance(p=>p.Name="AnotherImage","different executable name");
            DifferentInstance(p=>p.Name=null,"missing name");
            var unknown=Background();unknown.Started=0;
            Check(!AppCloser.SameInstance(unknown,unknown),"unknown start time cannot authenticate itself");
            var oldWindow=Item();oldWindow.Started--;
            Check(AppCloser.Validate(tray,Rows(Background()),oldWindow,true)==CloseResult.Blocked,
                "stale window history rejected even if the current scan agrees");
            foreach (var edit in new Action<Proc>[] { p=>p.WindowCount=2,p=>p.WindowHandle=IntPtr.Zero,
                p=>p.WindowThread=0,p=>p.WindowCount=-1,p=>p.Product="WireGuard",p=>p.Owned=false }) {
                var unusable=Item();edit(unusable);
                Check(!AppCloser.CanEnd(unusable,null) && !AppCloser.CanEnd(tray,unusable),
                    "unusable window cannot authorize a later tray action");
            }
            foreach (var edit in new Action<Proc>[] { p=>p.WindowCount=-1,p=>p.WindowCount=1,
                p=>p.WindowHandle=new IntPtr(101),p=>p.WindowThread=17,p=>p.HasWindow=true,
                p=>p.Product="SotaVPN",p=>p.Description="Windows Defender" }) {
                var unsafeRow=Background();edit(unsafeRow);
                Check(!AppCloser.CanEnd(unsafeRow,window) &&
                    AppCloser.Validate(tray,Rows(unsafeRow),window,true)==CloseResult.Blocked,
                    "incomplete, inconsistent or protected background row");
            }
            Check(!AppCloser.Validate(window,Rows(Item()),null,true).HasValue,"visible selection rechecked");
            Check(!AppCloser.Validate(tray,Rows(Background()),window,true).HasValue,"tray selection rechecked");
            Check(AppCloser.Validate(tray,Rows(Background()),window,false)==CloseResult.Blocked,
                "normal close stays unavailable even with valid history");
            Check(AppCloser.Validate(window,Rows(Background()),window,true)==CloseResult.Blocked,
                "window hidden during confirmation");
            Check(AppCloser.Validate(tray,Rows(Item()),window,true)==CloseResult.Blocked,
                "window reopened during confirmation");
            var changed=Item();changed.WindowHandle=new IntPtr(102);
            Check(AppCloser.Validate(window,Rows(changed),null,true)==CloseResult.Blocked,"replaced window");
            changed=Item();changed.WindowThread++;
            Check(AppCloser.Validate(window,Rows(changed),null,true)==CloseResult.Blocked,"window changed thread");
            changed=Item();changed.WindowCount=2;
            Check(AppCloser.Validate(window,Rows(changed),null,true)==CloseResult.Blocked,"another window appeared");
            Check(AppCloser.Validate(tray,Rows(),window,true)==CloseResult.Gone,"missing tray PID");
            Check(AppCloser.Validate(window,Rows(),null,true)==CloseResult.Gone,"missing visible PID");
            Check(AppCloser.Validate(tray,Rows(Background(),Background()),window,true)==CloseResult.Blocked,
                "duplicate live rows");
            Check(AppCloser.Validate(tray,null,window,true)==CloseResult.Blocked,"missing process snapshot");
            Check(AppCloser.Validate(tray,Rows(Background(),null),window,true)==CloseResult.Blocked,
                "incomplete process snapshot");
            var active=Rows(Background());active.RoomOpen=true;
            Check(AppCloser.Validate(tray,active,window,true)==CloseResult.Blocked,"room became active");
            var room=Item("PokerStars");room.Pid--;
            Check(AppCloser.Validate(tray,Rows(Background(),room),window,true)==CloseResult.Blocked,
                "known room outranks a matching tray PID");
        }
        public static void Main()
        {
            EndChecks();
            AdvancedChecks();
            Check(AppCloser.Eligible(Item()),"own visible desktop app");
            Check(AppCloser.Eligible(Item("HRC")),"study tool");
            Check(AppCloser.Eligible(Item("ChatGPT")),"desktop assistant");
            Check(!AppCloser.Eligible(null),"no selection");
            Refuse(p=>p.Owned=false,"different user");
            Refuse(p=>p.HasWindow=false,"background process");
            Refuse(p=>p.WindowCount=0,"no unowned window");
            Refuse(p=>p.WindowCount=-1,"incomplete enumeration");
            Refuse(p=>p.WindowCount=2,"two windows for one PID");
            Refuse(p=>p.WindowHandle=IntPtr.Zero,"missing window handle");
            Refuse(p=>p.WindowThread=0,"missing window thread");
            Refuse(p=>p.Started=0,"missing start time");
            Refuse(p=>p.Pid=4,"system PID");
            using(var self=Process.GetCurrentProcess())Refuse(p=>p.Pid=self.Id,"self");
            Refuse(p=>p.Name="","empty name");
            Refuse(p=>p.Path=null,"unavailable path");
            Refuse(p=>p.Path=@"C:\Example\Other.exe","wrong image filename");
            Refuse(p=>p.Path=@"C:\Example\ExampleEditor.dll","wrong extension");
            Refuse(p=>p.Path=@"C:\Windows\ExampleEditor.exe","Windows folder");
            Refuse(p=>p.Path=@"D:\System32\ExampleEditor.exe","system folder");
            Refuse(p=>p.Path=@"C:\Example\..\ExampleEditor.exe","relative segment");
            Refuse(p=>p.Path=@"\\example.invalid\share\ExampleEditor.exe","network share");
            Refuse(p=>p.Path=@"C:\PokerOK\bin\ExampleEditor.exe","game helper");
            Refuse(p=>p.Path=@"C:\Sota Connect\bin\ExampleEditor.exe","VPN helper");
            Refuse(p=>p.Product="PokerStars","client product");
            Refuse(p=>p.Description="SotaVPN","network app");
            foreach (var name in new[]{"RiverCheck","RiverCheck-1.0.0-rc.1","RiverCheck-1.0.0-rc.2","RiverCheck-1.0.0-rc.3","explorer","dwm","svchost",
                "csrss","winlogon","lsass","Taskmgr","RuntimeBroker","SecurityHealthSystray","MsMpEng",
                "GGNet","PokerOK","CoinPoker","888poker","PokerStars","SotaVPN","Sota Connect",
                "kittend","WireGuard","Mullvad","Tailscale","Cloudflare Warp","Outline"}) {
                Check(!AppCloser.Eligible(Item(name)),name);
                Check(!AppCloser.CanEnd(Item(name),null) && !AppCloser.CanEnd(Background(name),Item(name)),
                    "protected window and tray process "+name);
            }
            Check(!Compare(Item()).HasValue,"valid live candidate requires further native checks");
            var p1=Item();p1.Started++;
            Check(Compare(p1)==CloseResult.Blocked,"reused pid");
            var p2=Item();p2.Path=@"D:\Other\ExampleEditor.exe";
            Check(Compare(p2)==CloseResult.Blocked,"different path");
            Check(Compare(Item("NewEditor"))==CloseResult.Blocked,"different executable");
            var p3=Item();p3.HasWindow=false;
            Check(Compare(p3)==CloseResult.Blocked,"window gone");
            var p4=Item();p4.Owned=false;
            Check(Compare(p4)==CloseResult.Blocked,"owner changed");
            var p5=Item();p5.Product="WireGuard";
            Check(Compare(p5)==CloseResult.Blocked,"new product information");
            var switched=Item();switched.WindowHandle=new IntPtr(102);
            Check(Compare(switched)==CloseResult.Blocked,"a different window in the same process");
            var thread=Item();thread.WindowThread++;
            Check(Compare(thread)==CloseResult.Blocked,"same handle on another thread");
            var more=Item();
            Engine.RecordWindow(more,new IntPtr(120),17,true,true);
            Check(Compare(more)==CloseResult.Blocked && more.WindowCount==2 &&
                more.WindowHandle==IntPtr.Zero && more.WindowThread==0,"new second window clears the target");
            var popup=Item();
            Engine.RecordWindow(popup,new IntPtr(130),19,false,true);
            Check(!Compare(popup).HasValue && popup.WindowCount==1,"an owned popup is never a close target");
            var disabled=new Proc();
            Engine.RecordWindow(disabled,new IntPtr(140),20,true,false);
            Check(disabled.HasWindow && disabled.WindowCount==1 && disabled.WindowHandle==IntPtr.Zero,
                "a disabled window is visible but not eligible");
            Engine.RecordWindow(disabled,new IntPtr(150),21,true,true);
            Check(disabled.WindowCount==2 && disabled.WindowHandle==IntPtr.Zero,"a disabled window still counts");
            var single=new Proc();
            Engine.RecordWindow(single,new IntPtr(155),22,false,true);
            Check(single.HasWindow && single.WindowCount==0 && single.WindowHandle==IntPtr.Zero,"owned popup only");
            Engine.RecordWindow(single,new IntPtr(160),23,true,true);
            Check(single.HasWindow && single.WindowCount==1 && single.WindowHandle==new IntPtr(160) &&
                single.WindowThread==23,"visible unowned window captured with its thread");
            Check(AppCloser.Remaining(Item(),new Proc[0])==RemainingState.Exited,"no app processes remain");
            Check(AppCloser.Remaining(Item(),new[]{Item()})==RemainingState.SameWindow,"original window remains");
            Check(AppCloser.Remaining(Item(),new[]{switched})==RemainingState.OtherWindow,"replacement window remains");
            Check(AppCloser.Remaining(Item(),new[]{p1})==RemainingState.OtherWindow,"restarted app with a window");
            var helper=new Proc{Pid=101};
            Check(AppCloser.Remaining(Item(),new[]{helper})==RemainingState.Background,"background helper remains");
            Check(AppCloser.Remaining(Item(),new[]{helper,switched})==RemainingState.OtherWindow,
                "an open window takes priority over a background helper");
            helper.WindowCount=-1;
            Check(AppCloser.Remaining(Item(),new[]{helper})==RemainingState.Unknown,"window state unavailable");
            var now=new Snapshot();
            Check(AppCloser.ValidateSnapshot(Item(),now)==CloseResult.Gone,"missing PID");
            now.Items.Add(Item());
            now.RoomOpen=true;
            Check(AppCloser.ValidateSnapshot(Item(),now)==CloseResult.Blocked,"active client guard");
            now.RoomOpen=false;
            var client=Item("CoinPoker");client.Pid--;
            now.Items.Add(client);
            Check(AppCloser.ValidateSnapshot(Item(),now)==CloseResult.Blocked,"known client in rows");
            now.Items[1]=Item();
            Check(AppCloser.ValidateSnapshot(Item(),now)==CloseResult.Blocked,"ambiguous PID");
            Check(AppCloser.ValidateSnapshot(Item(),null)==CloseResult.Blocked,"missing snapshot");
            Console.WriteLine("Close policy: "+count+" checks passed.");
        }
    }
}
