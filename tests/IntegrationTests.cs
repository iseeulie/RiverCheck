using System;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using RiverCheck;

// Construct only offscreen controls, without opening windows or reading a browser.
public static class IntegrationTests
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static int count;
    static void Check(bool ok,string label) {
        if(!ok)throw new Exception(label);
        count++;
    }
    static Proc Item(string name, int id) {
        return new Proc {Name=name, Owned=true, HasWindow=true, WindowCount=1, WindowHandle=new IntPtr(id),
            WindowThread=17, Pid=id, Started=id, Path=@"C:\Examples\"+name+".exe"};
    }
    static string Caption(string name) {
        return (string)typeof(BrowserReader).GetMethod("Caption", BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{name});
    }
    static Button ImportButton(MainWindow w) {
        var panel=(StackPanel)typeof(MainWindow).GetField("details",Private).GetValue(w);
        return panel.Children.OfType<Button>().Single(b=>b.Content.ToString().Contains("RiverCheck Tabs"));
    }
    static T Field<T>(MainWindow w,string name) {
        return (T)typeof(MainWindow).GetField(name,Private).GetValue(w);
    }
    static void Press(Button button) {
        Check(button.IsEnabled,"command enabled");
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
    static void Layout(MainWindow w) {
        var root=(FrameworkElement)w.Content;
        var size=new Size(900,560);
        root.Measure(size);root.Arrange(new Rect(size));root.UpdateLayout();
        var image=new RenderTargetBitmap(900,560,96,96,PixelFormats.Pbgra32);
        image.Render(root);
    }
    static Proc Tray(string name,int pid) {
        var p=Item(name,pid);
        p.HasWindow=false;p.WindowCount=0;p.WindowThread=0;p.WindowHandle=IntPtr.Zero;
        return p;
    }
    static Snapshot Rows(params Proc[] items) {
        var s=new Snapshot{At=DateTime.Now};
        s.Items.AddRange(items);
        return s;
    }
    static Button ActionButton(MainWindow w,string label) {
        return Field<StackPanel>(w,"details").Children.OfType<WrapPanel>()
            .SelectMany(panel=>panel.Children.OfType<Button>()).SingleOrDefault(b=>b.Content.ToString()==label);
    }
    static void VerifyBackground(string code) {
        string end=I18n.T("Завершить процесс","End process"),close=I18n.T("Закрыть окно","Close window");
        Check(end==new[]{"End process","Prozess beenden","Finalizar proceso","Encerrar processo","Завершить процесс"}[Array.IndexOf(I18n.Codes,code)],"localized end action");
        var w=new MainWindow(false);
        const int id=190010;
        var visible=Item("ChatGPT",id);
        var tray=Tray("ChatGPT",id);
        var helper=Tray("ChatGPT",id+1);
        var codex=Tray("codex",id+2);
        w.Present(Rows(tray,helper,codex));
        Check(ActionButton(w,end)==null,"no guessing before first window observation");
        w.Present(Rows(helper,visible,codex));
        Check(ActionButton(w,close)!=null && ActionButton(w,end)!=null,"normal and force are independent");
        var group=Apps.Single(visible);
        var prompt=typeof(MainWindow).GetMethod("ActionWarning",BindingFlags.NonPublic|BindingFlags.Static);
        var warning=(string)prompt.Invoke(null,new object[]{visible,group.Key,true});
        Check(warning.Contains("190010") && warning.Contains(visible.Path) && warning.Contains("Codex") &&
            !warning.Contains("190011"),"separate precise warning including session risk");
        Check(code=="en" || !warning.Contains("Unsaved work"),"translated warning");
        typeof(MainWindow).GetField("lastTarget",Private).SetValue(w,visible);
        typeof(MainWindow).GetField("lastGroup",Private).SetValue(w,group.Key);
        w.Present(Rows(helper,codex,tray));
        Layout(w);
        Check(ActionButton(w,close)==null && ActionButton(w,end)!=null,"only end after hiding");
        Check(ActionButton(w,end).ToolTip.ToString().Contains("190010"),"target belongs to original window");
        Check(Field<TextBlock>(w,"status").Text.Contains("190010") &&
            Field<TextBlock>(w,"status").Text.Contains(String.Format(I18n.T("Других процессов в группе — {0}.","Other processes in this group: {0}."),2)),
            "status counts other PIDs separately");
        w.Present(Rows(tray,codex,helper));
        Check(ActionButton(w,end)!=null && Field<TextBlock>(w,"status").Text.Contains("190010"),"tray result survives refresh");
        w.Present(Rows(helper,codex));
        Check(ActionButton(w,end)==null,"permission cannot move to a helper");
        Check(Field<TextBlock>(w,"status").Text.Contains(I18n.T("Выбранный процесс завершил работу.","The selected process has exited.")),
            "other processes do not mask exit");
        var second=Item("ChatGPT",id+5);
        typeof(MainWindow).GetField("lastConfirmedUtc",Private).SetValue(w,(long)(id+10));
        var newEntry=I18n.T("Запущен новый экземпляр. Проверьте новую запись.","A new instance is running. Check the new entry.");
        w.Present(Rows(second));
        Check(!Field<TextBlock>(w,"status").Text.Contains(newEntry),"existing sibling is not a restart");
        w.Present(Rows(Item("ChatGPT",id+15)));
        Check(Field<TextBlock>(w,"status").Text.Contains(newEntry),"new instance after confirmation");
        w.Present(Rows(visible));tray.Started++;
        w.Present(Rows(tray));
        Check(ActionButton(w,end)==null,"reused PID has no observed window");
        w.Present(Rows(visible,Item("codex",id+2)));
        Check(ActionButton(w,end)==null && ActionButton(w,close)==null,"ambiguous group");
        var room=Rows(visible);room.RoomOpen=true;
        w.Present(room);
        Check(ActionButton(w,end)==null,"never act with a client open");
        w.Present(Rows(Tray("ChatGPT",id)));
        Check(ActionButton(w,end)==null,"client detection resets prior window data");
        w.Close();
    }
    static void VerifyAdvanced(string code) {
        var w=new MainWindow(false);
        var normal=Tray("ExampleHelper",73105);
        var service=Tray("codex-windows-sandbox-service",73106);
        var s=Rows(normal,service);
        s.Services=new System.Collections.Generic.List<ServiceTarget>{
            new ServiceTarget{Name="PrivateTestService",Pid=73104,DisplayName="Everything",State=ServiceState.Ready},
            new ServiceTarget{Name="Sandbox",Pid=service.Pid,DisplayName="Codex Sandbox",State=ServiceState.Protected}};
        ManagementScan.Attach(s);
        w.Present(s);
        string end=I18n.T("Завершить процесс","End process");
        var adv=Field<CheckBox>(w,"advanced");
        var tabs=Field<Button[]>(w,"tabs");
        var list=Field<ListBox>(w,"list");
        var details=Field<StackPanel>(w,"details");
        Check(tabs.Length==6 && tabs[4].Visibility==Visibility.Collapsed && tabs[5].Visibility==Visibility.Collapsed &&
            adv.IsEnabled && adv.IsChecked!=true,"advanced controls hidden by default");
        Press(tabs[1]);list.SelectedIndex=1;
        Check(ActionButton(w,end)==null,"background requires consent");
        adv.IsChecked=true;adv.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(tabs[4].Visibility==Visibility.Visible && tabs[5].Visibility==Visibility.Visible,"advanced tabs");
        list.SelectedIndex=1;
        Check(ActionButton(w,end)!=null && ActionButton(w,end).ToolTip.ToString().Contains("73105"),"advanced single PID");
        list.SelectedIndex=0;
        Check(ActionButton(w,end)==null && details.Children.OfType<TextBlock>().Any(t=>t.Text.Contains("Codex")),"sandbox explanation");
        Press(tabs[4]);Layout(w);
        string stop=I18n.T("Остановить службу","Stop service");
        Check(list.Items.Count==2 && details.Children.OfType<Button>().Any(b=>(string)b.Content==stop),"service action offered");
        list.SelectedIndex=1;
        Check(!details.Children.OfType<Button>().Any(b=>(string)b.Content==stop),"protected service no action");
        Press(tabs[5]);
        Check(Field<object>(w,"vpnItems")==null,"no implicit network query");
        var target=new VpnTarget{Name="PrivateTestVPN",Provider="Mullvad",State=VpnState.Connected,CheckedUtc=DateTime.UtcNow};
        var items=new System.Collections.Generic.List<VpnTarget>{target,new VpnTarget{Name="Sota Connect",Provider="Sota",State=VpnState.Unsupported}};
        typeof(MainWindow).GetField("vpnItems",Private).SetValue(w,items);
        w.Present(s);Layout(w);
        string disconnect=I18n.T("Отключить VPN","Disconnect");
        Check(list.Items.Count==2 && details.Children.OfType<Button>().Any(b=>(string)b.Content==disconnect),"VPN confirmation available");
        var prompt=(string)typeof(MainWindow).GetMethod("VpnPrompt",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{target});
        Check(prompt.Contains(target.Name) && prompt.Contains("IP") && prompt.Contains("Mullvad"),"VPN identity and IP change");
        Check(code=="en" || !prompt.Contains("Your public IP"),"localized VPN prompt");
        Check(!w.Report().Contains("PrivateTest") && !w.Summary().Contains("PrivateTest"),"no service and VPN records in reports");
        list.SelectedIndex=1;
        Check(!details.Children.OfType<Button>().Any(b=>(string)b.Content==disconnect),"manual provider");
        target.CheckedUtc=DateTime.UtcNow.AddMinutes(-3);list.SelectedIndex=0;
        Check(!details.Children.OfType<Button>().Any(b=>(string)b.Content==disconnect),"expired scan");
        adv.IsChecked=false;adv.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(Field<int>(w,"tab")==0 && Field<object>(w,"vpnItems")==null,"clear VPN records on opt out");
        adv.IsChecked=true;adv.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Press(tabs[4]);
        s.RoomOpen=true;w.Present(s);
        Check(!adv.IsEnabled && adv.IsChecked!=true && Field<int>(w,"tab")==0,"reset on poker client");
        w.Close();
    }
    static BrowserTab SampleTab(int n) {
        return new BrowserTab{Pid=417,Started=417,Browser="Chrome",Window=new IntPtr(85),
            Title=n==1?"Dashboard – GTO Wizard":"Fixture tab "+n,Complete=true,WindowNumber=1,Position=n,
            ObservedUtc=DateTime.UtcNow,TabId=new[]{1,n},StripId=new[]{10},ButtonId=new[]{2,n}};
    }
    static void VerifyTabTargets() {
        var wanted=SampleTab(1);var other=SampleTab(2);
        var data=new TabSnapshot{Partial=false};
        data.Items.Add(wanted);
        Check(BrowserReader.Availability(wanted,data.Items)==TabAvailability.Last,"last tab");
        data.Items.Add(other);
        Check(BrowserReader.Availability(wanted,data.Items)==TabAvailability.Ready,"distinct tabs");
        Check(BrowserReader.Matches(wanted,SampleTab(1)),"stable UIA identity");
        foreach(Action<BrowserTab> mutate in new Action<BrowserTab>[]{
            t=>t.Pid++,t=>t.Started++,t=>t.Browser="Edge",t=>t.Title+=" changed",t=>t.Position++,
            t=>t.Window=new IntPtr(15),t=>t.TabId=new[]{11},t=>t.StripId=new[]{15},
            t=>t.ButtonId=new[]{44},t=>t.ButtonId=null,t=>t.Complete=false
        }){
            var current=SampleTab(1);mutate(current);
            Check(!BrowserReader.Matches(wanted,current),"changed target rejected");
        }
        other.Title=wanted.Title;
        Check(BrowserReader.Availability(wanted,data.Items)==TabAvailability.Duplicate,"duplicate title");
        other.Title="Fixture tab 2";other.ButtonId=wanted.ButtonId;
        Check(BrowserReader.Availability(wanted,data.Items)==TabAvailability.Unavailable,"ambiguous close control");
        other.ButtonId=new[]{2,2};
        wanted.ObservedUtc=DateTime.UtcNow.AddMinutes(-5);
        Check(BrowserReader.Availability(wanted,data.Items)==TabAvailability.Expired,"old scan");
        wanted.ObservedUtc=DateTime.UtcNow;
        Check(BrowserReader.Close(wanted,new Snapshot{RoomOpen=true})==TabCloseResult.Blocked,"room in snapshot");
        var newer=Item("chrome",417);newer.Started++;
        Check(BrowserReader.Close(wanted,Rows(newer))==TabCloseResult.Blocked,"browser PID reused");
        Check(BrowserReader.Close(new BrowserTab{Title=wanted.Title},Rows(newer))==TabCloseResult.Blocked,"no actions on imports");
        foreach(var label in new[]{"Close tab","Tab schließen","Cerrar pestaña","Fechar guia","Закрыть вкладку"})
            Check(BrowserReader.CloseLabel(label),"localized close button");
        foreach(var label in new[]{"","Close window","Close other tabs","Закрыть все вкладки","Mute","Pin"})
            Check(!BrowserReader.CloseLabel(label),"unrelated button");
        Check(BrowserReader.Outcome(wanted,data)==TabOutcome.Present,"browser prompt still open");
        data.Items.Remove(wanted);
        Check(BrowserReader.Outcome(wanted,data)==TabOutcome.Gone,"other tab remains");
        data.Partial=true;
        Check(BrowserReader.Outcome(wanted,data)==TabOutcome.Unknown,"partial results are inconclusive");
        data.Partial=false;other.Title=wanted.Title;
        Check(BrowserReader.Outcome(wanted,data)==TabOutcome.Unknown,"same title is inconclusive");
        data.Items.Clear();
        Check(BrowserReader.Outcome(wanted,data)==TabOutcome.Unknown,"missing window is inconclusive");
    }
    static Button TabAction(MainWindow w) {
        return Field<StackPanel>(w,"details").Children.OfType<Button>()
            .SingleOrDefault(b=>b.Content.ToString()==I18n.T("Закрыть вкладку","Close tab"));
    }
    static void VerifyTabUI(string code) {
        var w=new MainWindow(false);
        var snapshot=Rows(Item("chrome",417));
        var data=new TabSnapshot{Partial=false};
        var first=SampleTab(1);data.Items.Add(first);data.Items.Add(SampleTab(2));
        w.Present(snapshot);
        Press(Field<Button>(w,"tabSummary"));
        typeof(MainWindow).GetMethod("ShowTitles",Private).Invoke(w,new object[]{data});
        w.Present(snapshot);Layout(w);
        var button=TabAction(w);
        Check(button!=null && button.IsEnabled,"live tab control");
        Check(button.Content.ToString()==new[]{"Close tab","Tab schließen","Cerrar pestaña","Fechar aba","Закрыть вкладку"}[Array.IndexOf(I18n.Codes,code)],"localized tab action");
        Check(!w.Report().Contains("Dashboard") && !w.Summary().Contains("Fixture tab"),"live tab privacy");
        first.ObservedUtc=DateTime.UtcNow.AddMinutes(-7);
        w.Present(snapshot);
        Check(TabAction(w)==null,"expired title check");
        first.ObservedUtc=DateTime.UtcNow;
        w.Present(new Snapshot{RoomOpen=true,At=DateTime.Now});
        Check(TabAction(w)==null && Field<TabSnapshot>(w,"browser")==null,"client clears live actions");
        w.Close();
    }
    [STAThread] public static int Main()
    {
        try {
            var python=Item("chrome",111);
            python.Python=true;
            Check(Policy.Match(python).Level==Level.Review,"Python in a known browser");
            python.Name="HRC";
            Check(Policy.Match(python).Level==Level.Close,"Solver retains Close");
            var app=Item("Fixture42",222);
            app.Modules=new[]{"libllama.dll"};
            Check(Policy.Match(app).Level==Level.Review,"embedded LLM library");
            app.Modules=new[]{"onnxruntime.dll"};
            Check(Policy.Match(app).Level==Level.Other,"generic runtime alone");
            app.Description="New AI chat assistant";
            Check(Policy.Match(app).Level==Level.Review,"AI in description");
            app.Description="";app.Signature="unverified";app.Publisher="Anthropic, PBC";
            Check(Policy.Match(app).Level==Level.Other,"unverified signer");
            app.Signature="valid";
            Check(Policy.Match(app).Level==Level.Review,"verified signer");
            app.Signature="unknown";app.Publisher="";
            var snap=new Snapshot{At=DateTime.Today.AddHours(10)};
            var child=Item("python",333);child.ParentPid=app.Pid;
            snap.Items.Add(app);snap.Items.Add(child);
            Check(Apps.List(snap).Single(g=>g.Name==app.Name).Rule.Level==Level.Review,"direct child");
            child.ParentPid=0;
            Check(Apps.List(snap).Single(g=>g.Name==app.Name).Rule.Level==Level.Other,"no parent");
            Check(Policy.Tab(Caption("Zeno – study")).Level==Level.Close,"Zeno title");
            Check(Policy.Tab(Caption("Dashboard - GTO Wizard")).Level==Level.Close,"GTO Wizard");
            Check(Policy.Tab(Caption("Apex Solver · Tournament poker study")).Level==Level.Close,"Apex");
            Check(Caption("https://app.zenosolver.com/study?tree=private")=="Zeno Solver","discard query");
            Check(Caption("https://zenosolver.com.example.org/study")=="","unrelated domain");
            Check(Caption(@"C:\Private\file.html")=="","private path");
            Check(Policy.Tab("Zeno Solver - YouTube").Level==Level.Other,"catalog must respect article filter");
            Check(Policy.Tab("Zeno").Level==Level.Other,"Zeno alone");
            var now=new DateTime(2026,12,27,10,30,0,DateTimeKind.Utc);
            Check(MainWindow.SnapshotAge(now.AddSeconds(-299),now)=="","fresh title check");
            Check(MainWindow.SnapshotAge(now.AddMinutes(-5),now)!="","age boundary");
            Check(MainWindow.SnapshotAge(now.AddDays(-1),now)!="","previous day");
            Check(MainWindow.SnapshotAge(null,now)!="","unknown time");
            Check(MainWindow.SnapshotAge(now.AddSeconds(1),now)!="","future time");
            Check(Policy.Match(Item("PioViewer",412)).Level==Level.Close,"PioViewer without product metadata");
            VerifyTabTargets();
            foreach(string code in I18n.Codes)foreach(bool dark in new[]{false,true}) {
                I18n.Dark=dark;I18n.Language=code;
                VerifyBackground(code);
                VerifyAdvanced(code);
                VerifyTabUI(code);
                var w=new MainWindow(false);
                w.Present(snap);Layout(w);
                Check(w.Report().Contains(I18n.T("ЗАПУЩЕННЫЕ ПРИЛОЖЕНИЯ","RUNNING APPLICATIONS")),"report locale");
                Check(I18n.Language==code,"active locale");
                Check(I18n.T("Закрыть","Close")==new[]{"Close","Schließen","Cerrar","Fechar","Закрыть"}[Array.IndexOf(I18n.Codes,code)],"label locale");
                Check(I18n.T("Текстовый отчёт (*.txt)|*.txt","Text report (*.txt)|*.txt").EndsWith("|*.txt"),"dialog filter");
                Check(I18n.T("Снимок в ","Snapshot at ").EndsWith(" "),"spacing");
                var panel=(StackPanel)typeof(MainWindow).GetField("details",Private).GetValue(w);
                Check(panel.Children.OfType<WrapPanel>().Any(p=>p.Children.OfType<Button>().Count()>=2),"app actions");
                Check(I18n.Translate("RiverCheck {0} is available.").Contains("{0}"),"format string");
                Check(!w.Report().Contains(@"C:\Examples") && !w.Summary().Contains("Fixture42"),"report privacy");
                var counts=Field<Button[]>(w,"counts");var list=Field<ListBox>(w,"list");
                var summary=Field<Button>(w,"tabSummary");
                Check(AutomationProperties.GetName(summary).Contains(I18n.T("Не проверены","Not checked")),"no automatic scan");
                Check(!counts[0].IsEnabled && list.Items.Count==2,"overview totals");
                Press(counts[1]);
                Check(list.Items.Count==1 && ((ListBoxItem)list.Items[0]).ToolTip.ToString().ToLowerInvariant().Contains("python"),"filter review");
                Press(counts[2]);
                Check(list.Items.Count==1 && ((ListBoxItem)list.Items[0]).ToolTip.ToString()=="Fixture42","filter unknown");
                w.Present(snap);
                Check(list.Items.Count==1,"filter after refresh");
                Press(counts[2]);
                Check(list.Items.Count==2,"clear selected filter");
                Press(summary);
                Check(Field<int>(w,"tab")==2 && Field<TabSnapshot>(w,"browser")==null,"open tab view only");
                w.Present(snap);
                Check(ImportButton(w).IsEnabled,"import after refresh");
                var imported=new TabImport{Total=1};
                imported.Items.Add(new TabImport.Entry{Level=Level.Close,Service="Zeno Solver",Count=1});
                typeof(MainWindow).GetMethod("ShowImport",Private).Invoke(w,new object[]{imported});
                Layout(w);
                Check(TabAction(w)==null,"import cannot act on live tabs");
                var legacy=I18n.T("Время неизвестно","Time unknown");
                Check(AutomationProperties.GetName(summary).Contains(legacy),"old report has no clock");
                var clockLabel=(TextBlock)summary.Content;
                Check(clockLabel.ActualWidth>0 && clockLabel.DesiredSize.Width<=clockLabel.ActualWidth+1,
                    "visible summary in compact layout");
                w.Present(snap);
                Check(AutomationProperties.GetName(summary).Contains(legacy),"process refresh does not freshen report");
                var oldCheck=DateTime.UtcNow.AddHours(-2);
                typeof(TabImport).GetProperty("ScannedUtc").SetValue(imported,(DateTime?)oldCheck);
                imported.Items[0].Count=3;imported.Total=3;
                typeof(MainWindow).GetMethod("ShowImport",Private).Invoke(w,new object[]{imported});
                string caption=AutomationProperties.GetName(summary);
                Check(caption.Contains(I18n.T("Проверить снова","Recheck")) && caption.Contains("3"),"stale export and grouped tab count");
                Check(Field<TextBlock>(w,"tabClock").Text.Contains(oldCheck.ToLocalTime().ToString("yyyy-MM-dd HH:mm")),"actual scan time");
                Check(!w.Report().Contains(oldCheck.ToLocalTime().ToString("yyyy-MM-dd HH:mm")),"tab time stays private");
                Check(code=="en" || legacy!="Time unknown","tab clock translated");
                Check(!w.Report().Contains("Zeno") && !w.Summary().Contains("Zeno"),"keep tabs out of reports");
                w.Present(new Snapshot{RoomOpen=true,At=snap.At.AddMinutes(1)});
                Check(!ImportButton(w).IsEnabled,"room guard");
                Check(!summary.IsEnabled && !AutomationProperties.GetName(summary).Contains(legacy),"summary blocked");
                Check(typeof(MainWindow).GetField("imported",Private).GetValue(w)==null,"clear in-memory import");
                w.Close();
            }
            Console.WriteLine("Integration: "+count+" checks passed.");
            return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
}
