using System;
using System.Linq;
using System.Reflection;
using System.Windows;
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
        return new Proc {Name=name, Owned=true, HasWindow=true, Pid=id, Started=id, Path=@"C:\Examples\"+name+".exe"};
    }
    static string Caption(string name) {
        return (string)typeof(BrowserReader).GetMethod("Caption", BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{name});
    }
    static Button ImportButton(MainWindow w) {
        var panel=(StackPanel)typeof(MainWindow).GetField("details",Private).GetValue(w);
        return panel.Children.OfType<Button>().Single(b=>b.Content.ToString().Contains("RiverCheck Tabs"));
    }
    static void Layout(MainWindow w) {
        var root=(FrameworkElement)w.Content;
        var size=new Size(900,560);
        root.Measure(size);root.Arrange(new Rect(size));root.UpdateLayout();
        var image=new RenderTargetBitmap(900,560,96,96,PixelFormats.Pbgra32);
        image.Render(root);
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
            foreach(string code in I18n.Codes)foreach(bool dark in new[]{false,true}) {
                I18n.Dark=dark;I18n.Language=code;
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
                typeof(MainWindow).GetField("tab",Private).SetValue(w,2);
                w.Present(snap);
                Check(ImportButton(w).IsEnabled,"import after refresh");
                var imported=new TabImport{Total=1};
                imported.Items.Add(new TabImport.Entry{Level=Level.Close,Service="Zeno Solver",Count=1});
                typeof(MainWindow).GetMethod("ShowImport",Private).Invoke(w,new object[]{imported});
                Layout(w);
                Check(!w.Report().Contains("Zeno") && !w.Summary().Contains("Zeno"),"keep tabs out of reports");
                w.Present(new Snapshot{RoomOpen=true,At=snap.At.AddMinutes(1)});
                Check(!ImportButton(w).IsEnabled,"room guard");
                Check(typeof(MainWindow).GetField("imported",Private).GetValue(w)==null,"clear in-memory import");
                w.Close();
            }
            Console.WriteLine("Integration: "+count+" checks passed.");
            return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
    }
}
