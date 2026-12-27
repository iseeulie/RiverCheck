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
                Owned=true, HasWindow=true, Started=123 };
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
            foreach (var name in new[]{"RiverCheck","RiverCheck-1.0.0-rc.1","explorer","dwm","svchost",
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
