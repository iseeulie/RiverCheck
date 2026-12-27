using System;
using System.Diagnostics;

namespace RiverCheck
{
    // Pure checks on synthetic rows. Never invoke Request or enumerate windows.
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
        public static void Main()
        {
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
            foreach (var name in new[]{"RiverCheck","RiverCheck-1.0.0-rc.1","RiverCheck-1.0.0-rc.2","explorer","dwm","svchost",
                "csrss","winlogon","lsass","Taskmgr","RuntimeBroker","SecurityHealthSystray","MsMpEng",
                "GGNet","PokerOK","CoinPoker","888poker","PokerStars","SotaVPN","Sota Connect",
                "kittend","WireGuard","Mullvad","Tailscale","Cloudflare Warp","Outline"})
                Check(!AppCloser.Eligible(Item(name)),name);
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
