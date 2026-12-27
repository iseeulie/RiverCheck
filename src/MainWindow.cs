using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Windows.Threading;
using Microsoft.Win32;
using System.Reflection;
[assembly:AssemblyTitle("RiverCheck")]
[assembly:AssemblyDescription("Local pre-session checks for poker players")]
[assembly:AssemblyVersion("1.0.0.0")]
[assembly:AssemblyFileVersion("1.0.0.4")]
[assembly:AssemblyInformationalVersion("1.0.0-rc.4")]

namespace RiverCheck
{
    public static class Program
    {
        [STAThread] public static void Main()
        {
            I18n.Load();
            bool first;
            using(var single=new System.Threading.Mutex(true,@"Local\RiverCheck-Desktop-0.2",out first))
            {
                if(!first){
                    MessageBox.Show(I18n.T("RiverCheck уже открыт. Перейдите к нему через Alt + Tab.","RiverCheck is already open. Switch to it with Alt + Tab."),"RiverCheck");
                    return;
                }
                var app = new Application { ShutdownMode=ShutdownMode.OnMainWindowClose };
                app.Run(new MainWindow(true));
            }
        }
    }

    public sealed partial class MainWindow : Window
    {
        const string Ink="#292722",Muted="#68655D",Line="#E2DFD6",Accent="#A34D31",White="#FFFEFB",Bg="#FAF9F5";
        static TextBlock Serif(string text,double size)
        {
            var a=Txt(text,size);a.FontFamily=new FontFamily("Georgia, Cambria, serif");
            TextOptions.SetTextFormattingMode(a,TextFormattingMode.Ideal);return a;
        }
        readonly ListBox list=new ListBox();
        readonly StackPanel details=Stack();
        readonly ScrollViewer detailScroll=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        readonly TextBlock columnTwo=One(I18n.T("Процессы","Processes"),12,Muted,true);
        readonly TextBlock stamp=Txt("",12,Muted), status=Txt("",13,Muted);
        readonly TextBox search=new TextBox();
        readonly Button[] tabs=new Button[6];
        readonly CheckBox advanced=new CheckBox{Content=I18n.T("Расширенный режим","Advanced mode"),VerticalAlignment=VerticalAlignment.Center,FontSize=13};
        readonly TextBlock actionColumn=One(I18n.T("Отметка","Action"),12,Muted,true);
        readonly CheckBox flagged=new CheckBox{Content=I18n.T("С отметками","Flagged"),VerticalAlignment=VerticalAlignment.Center,FontSize=13};
        readonly CheckBox auto=new CheckBox{Content=I18n.T("Авто · 15 с","Auto · 15 s"),IsChecked=true,VerticalAlignment=VerticalAlignment.Center,FontSize=13};
        readonly Button refresh=Btn(I18n.T("Обновить","Refresh"),Ink,White), export=Btn(I18n.T("Отчёт","Report"),Bg,Ink);
        readonly Dictionary<string,ImageSource> icons=new Dictionary<string,ImageSource>(StringComparer.OrdinalIgnoreCase);
        readonly DispatcherTimer timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(15)};
        Snapshot snap;
        List<AppGroup> apps=new List<AppGroup>();
        readonly List<Change> changes=new List<Change>();
        int tab;
        bool scanning,rendering;
        string detailKey="";
        class Change {
            public AppGroup App;
            public int Kind;
            public string What {get{
                if(Kind==4)return I18n.T("Процесс завершён","Process ended");
                if(Kind==5)return I18n.T("Запрос на завершение","End request sent");
                return Kind==3?I18n.T("Запрос отправлен","Request sent"):Kind==0?I18n.T("Закрыто","Closed"):Kind==1?I18n.T("Открыто","Opened"):I18n.T("Перезапуск","Restarted");
            }}
            public DateTime At;
        }
        class Row { public BrowserTab Browser; public string Id; public AppGroup Group; public Change Event; public ServiceTarget Service; public VpnTarget Vpn; }
        static readonly Dictionary<string,Brush> palette=new Dictionary<string,Brush>();
        static Brush Paint(string c)
        {
            c=Theme(c);
            if(!palette.ContainsKey(c)){var b=(SolidColorBrush)new BrushConverter().ConvertFromString(c);b.Freeze();palette[c]=b;}
            return palette[c];
        }
        static TextBlock Txt(string s,double size=14,string color=Ink,bool bold=false)
        {
            return new TextBlock{Text=s,FontSize=size,Foreground=Paint(color),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center};
        }
        static StackPanel Stack(bool horizontal=false) {return new StackPanel{Orientation=horizontal?Orientation.Horizontal:Orientation.Vertical};}
        static Border Box(string color,double radius=8,string line=null)
        {
            return new Border{Background=Paint(color),CornerRadius=new CornerRadius(radius),BorderBrush=line==null?null:Paint(line),BorderThickness=new Thickness(line==null?0:1)};
        }
        static Button Btn(string s,string bg=White,string fg=Ink)
        {
            return new Button{Content=s,Background=Paint(bg),Foreground=Paint(fg),FontWeight=FontWeights.SemiBold,FontSize=13.5,Padding=new Thickness(14,9,14,9),MinHeight=36,Cursor=System.Windows.Input.Cursors.Hand,BorderBrush=Brushes.Transparent,BorderThickness=new Thickness(0)};
        }
        static void Add(Panel parent,UIElement child,int row=0,int col=0)
        {Grid.SetRow(child,row);Grid.SetColumn(child,col);parent.Children.Add(child);}
        static Grid GridOf(string rowHeights,string columnWidths)
        {
            var g=new Grid();
            foreach(var x in rowHeights.Split(' '))g.RowDefinitions.Add(new RowDefinition{Height=Length(x)});
            foreach(var x in columnWidths.Split(' '))g.ColumnDefinitions.Add(new ColumnDefinition{Width=Length(x)});
            return g;
        }
        static GridLength Length(string x){return x=="*"?new GridLength(1,GridUnitType.Star):x=="a"?GridLength.Auto:new GridLength(double.Parse(x,CultureInfo.InvariantCulture));}
        static TextBlock Glyph(string ch,string color,double size=16)
        {var a=Txt(ch,size,color);a.FontFamily=new FontFamily("Segoe MDL2 Assets");a.TextWrapping=TextWrapping.NoWrap;return a;}
        static T Gap<T>(T t,double l=0,double top=0,double r=0,double b=0) where T:FrameworkElement
        {t.Margin=new Thickness(l,top,r,b);return t;}
        static Style ButtonStyle()
        {
            return (Style)StyledXaml(@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>
              <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
              <Border x:Name='face' Background='{TemplateBinding Background}' CornerRadius='8' Padding='{TemplateBinding Padding}' BorderThickness='1' BorderBrush='{TemplateBinding BorderBrush}'>
              <ContentPresenter VerticalAlignment='Center' HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}' RecognizesAccessKey='False'/></Border>
              <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='face' Property='BorderBrush' Value='#BC8F77'/></Trigger>
              <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='face' Property='BorderBrush' Value='#AC5A3B'/></Trigger>
              <Trigger Property='IsPressed' Value='True'><Setter TargetName='face' Property='Opacity' Value='0.72'/></Trigger>
              <Trigger Property='IsEnabled' Value='False'><Setter TargetName='face' Property='Opacity' Value='0.52'/></Trigger>
              </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>");
        }

        static void RuleLine(Panel host,int row) {Add(host,new Border{Background=Paint(Line),Height=1},row);}
        static string Slug(Level l){return l==Level.Close?I18n.T("Закрыть","Close"):l==Level.Review?I18n.T("Проверить","Review"):l==Level.Info?I18n.T("Оставить","Keep"):I18n.T("Неизвестно","Unknown");}
        static string Tint(Level l){return l==Level.Close?"#B0312B":l==Level.Review?"#A14813":l==Level.Info?"#396646":"#816700";}
        static void ToggleSkin(CheckBox item) {
            item.Foreground=Paint(Muted);item.Cursor=System.Windows.Input.Cursors.Hand;
            item.Template=(ControlTemplate)StyledXaml(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='CheckBox'>
              <StackPanel Orientation='Horizontal' Background='Transparent'>
                <Border x:Name='b' Width='27' Height='16' Margin='0,0,7,0' CornerRadius='8' Background='#C8C5BD' VerticalAlignment='Center'>
                 <Ellipse x:Name='dot' Width='12' Height='12' Fill='#FFFFFC' Margin='2' HorizontalAlignment='Left'/>
                </Border><ContentPresenter VerticalAlignment='Center'/>
              </StackPanel><ControlTemplate.Triggers>
              <Trigger Property='IsChecked' Value='True'><Setter TargetName='b' Property='Background' Value='#AE5537'/><Setter TargetName='dot' Property='HorizontalAlignment' Value='Right'/></Trigger>
              <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='Opacity' Value='.76'/></Trigger>
              </ControlTemplate.Triggers></ControlTemplate>");
        }
        static string Key(Proc p){return p.Pid+"/"+p.Started;}
        static string Exe(Proc p){return p.Pid>4 && p.Name.IndexOf(' ')<0 && !p.Name.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)?p.Name+".exe":p.Name;}
        static TextBlock One(string s,double size=14,string color=Ink,bool bold=false){
            var b=Txt(s,size,color,bold);b.TextWrapping=TextWrapping.NoWrap;b.TextTrimming=TextTrimming.CharacterEllipsis;return b;
        }
        static FrameworkElement Label(string s,string c){
            var h=Stack(true);var dot=Box(c=="#816700"?"#D1A200":c=="#A14813"?"#DB701B":c,4);dot.Width=7;dot.Height=7;dot.VerticalAlignment=VerticalAlignment.Center;
            Add(h,Gap(dot,0,0,8));Add(h,One(s,13,c));return h;
        }
        FrameworkElement IconFor(AppGroup app, int size)
        {
            string file=app.Processes.Where(x=>x.HasWindow).Concat(app.Processes).Select(x=>x.Path).FirstOrDefault(x=>!String.IsNullOrEmpty(x))??"";
            ImageSource img;
            icons.TryGetValue(file,out img);
            if(img!=null) {
                var pic=new Image{Source=img,Width=size,Height=size,Stretch=Stretch.Uniform,VerticalAlignment=VerticalAlignment.Center};
                RenderOptions.SetBitmapScalingMode(pic,BitmapScalingMode.HighQuality);return pic;
            }
            var tile=Box("#EFECE5",size/5);tile.Width=tile.Height=size;tile.VerticalAlignment=VerticalAlignment.Center;
            var ch=Serif(String.IsNullOrEmpty(app.Name)?"·":app.Name.Substring(0,1).ToUpperInvariant(),size*.61);
            ch.HorizontalAlignment=HorizontalAlignment.Center;tile.Child=ch;return tile;
        }
        public MainWindow(bool live)
        {
            Title="RiverCheck";FontFamily=new FontFamily("Segoe UI Variable Text, Segoe UI");Background=Paint(Bg);
            TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);UseLayoutRounding=true;
            var desk=SystemParameters.WorkArea;MinWidth=Math.Min(876,desk.Width);MinHeight=Math.Min(530,desk.Height);
            Width=Math.Min(1150,desk.Width);Height=Math.Min(760,desk.Height);WindowStartupLocation=WindowStartupLocation.CenterScreen;
            Resources[typeof(Button)]=ButtonStyle();
            var root=GridOf("a 0 a 0 * 0 a","*");root.Background=Paint(Bg);Content=root;
            var top=GridOf("a","a * a a a a");var brand=Stack(true);
            using(var icon=Assembly.GetExecutingAssembly().GetManifestResourceStream("RiverCheck.Icon")){
                if(icon!=null){
                    var source=new IconBitmapDecoder(icon,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad).Frames.OrderByDescending(f=>f.PixelWidth).First();
                    var logo=new Image{Width=38,Height=38,Source=source};
                    RenderOptions.SetBitmapScalingMode(logo,BitmapScalingMode.HighQuality);Add(brand,logo);
                }
            }
            Add(brand,Gap(Serif("RiverCheck",29),11,-2));
            ToggleSkin(auto);ToggleSkin(flagged);export.BorderBrush=Paint("#D4CFC5");
            var download=Stack(true);Add(download,Glyph("\uE896",Ink,13));Add(download,Gap(One(I18n.T("Отчёт","Report"),13.5,Ink,true),8));export.Content=download;
            Add(top,brand);Add(top,Gap(stamp,18,0,4),0,1);
            var action=Stack(true);Add(action,Glyph("\uE72C",White,14));Add(action,Gap(One(I18n.T("Обновить","Refresh"),13.5,White,true),8));refresh.Content=action;
            refresh.Click+=async(s,e)=>await Scan();export.Click+=(s,e)=>Save();export.IsEnabled=false;export.ToolTip=I18n.T("Сохранить текстовый отчёт","Save a text report");
            Add(top,Gap(auto,0,0,21),0,2);Add(top,Gap(export,0,0,9),0,3);Add(top,refresh,0,4);AddSettings(top);Add(root,Gap(top,26,19,24,13));
            RuleLine(root,1);
            var toolbar=GridOf("a","a a a a a a * a");
            for(int i=0;i<tabs.Length;i++){int index=i;var b=tabs[i]=Btn("",Bg,Ink);b.Padding=new Thickness(0,0,0,0);b.MinHeight=0;
                b.Click+=(s,e)=>Navigate(index,null,index>=4);
                Add(toolbar,Gap(b,0,0,15),0,i);}
            flagged.Click+=(s,e)=>{selectedLevel=null;Render(false);};flagged.HorizontalAlignment=HorizontalAlignment.Right;Add(toolbar,Gap(flagged,0,0,14),0,6);
            var find=Box(White,8,"#DAD6CB");find.Width=174;var fg=GridOf("a","a * a");find.Child=fg;
            Add(fg,Gap(Glyph("\uE721",Muted,14),11,0,6));var hint=One(I18n.T("Название или PID","Name or PID"),13,Muted);hint.IsHitTestVisible=false;
            Add(fg,hint,0,1);search.Background=Brushes.Transparent;search.Foreground=search.CaretBrush=Paint(Ink);search.BorderThickness=new Thickness(0);search.FontSize=13.5;search.VerticalContentAlignment=VerticalAlignment.Center;
            Add(fg,search,0,1);var clear=Btn("×",White,Muted);clear.Padding=new Thickness(6,0,6,0);clear.MinHeight=20;clear.Visibility=Visibility.Hidden;
            clear.Click+=(s,e)=>search.Clear();Add(fg,clear,0,2);Add(toolbar,Gap(find,0,6,0,6),0,7);
            search.TextChanged+=(s,e)=>{hint.Visibility=search.Text.Length==0?Visibility.Visible:Visibility.Hidden;clear.Visibility=search.Text.Length==0?Visibility.Hidden:Visibility.Visible;Render(false);};
            var controls=Stack();Add(controls,toolbar);Add(controls,Gap(Overview(),0,4,0,0));
            Add(root,Gap(controls,25,0,24,10),2);
            var split=GridOf("*","* 1 338");var pane=Box(White,13,Line);pane.Child=split;pane.Padding=new Thickness(1);Add(root,Gap(pane,22,0,22),4);
            split.SizeChanged+=(s,e)=>split.Clip=new RectangleGeometry(new Rect(0,0,split.ActualWidth,split.ActualHeight),12,12);
            var left=GridOf("a *","*");Add(split,left);
            var columns=GridOf("a","* 88 139");columns.Background=Paint("#F3F1EB");
            Add(columns,Gap(One(I18n.T("Название","Name"),12,Muted,true),20,8,0,8));Add(columns,columnTwo,0,1);
            Add(columns,actionColumn,0,2);Add(left,columns);
            list.Background=Paint(White);list.BorderThickness=new Thickness(0);list.Padding=new Thickness(0);list.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            ScrollViewer.SetHorizontalScrollBarVisibility(list,ScrollBarVisibility.Disabled);ScrollViewer.SetVerticalScrollBarVisibility(list,ScrollBarVisibility.Visible);
            Resources[typeof(ScrollBar)]=(Style)StyledXaml(@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ScrollBar'>
              <Setter Property='Width' Value='10'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'>
              <Grid Background='Transparent' Width='6' Margin='0,6,0,6'><Track x:Name='PART_Track' Orientation='Vertical' IsDirectionReversed='True'>
              <Track.DecreaseRepeatButton><RepeatButton Opacity='0' Command='ScrollBar.PageUpCommand'/></Track.DecreaseRepeatButton>
              <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border x:Name='thumb' CornerRadius='3' Background='#CDCAC1'/>
              <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='thumb' Property='Background' Value='#99968F'/></Trigger></ControlTemplate.Triggers>
              </ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
              <Track.IncreaseRepeatButton><RepeatButton Opacity='0' Command='ScrollBar.PageDownCommand'/></Track.IncreaseRepeatButton></Track>
              </Grid><ControlTemplate.Triggers><Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0'/></Trigger></ControlTemplate.Triggers>
              </ControlTemplate></Setter.Value></Setter></Style>");
            list.ItemContainerStyle=(Style)StyledXaml(@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ListBoxItem'>
            <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ListBoxItem'>
            <Border x:Name='row' Background='#FFFEFB' BorderThickness='3,0,0,0' BorderBrush='Transparent'><ContentPresenter HorizontalAlignment='Stretch'/></Border>
            <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='row' Property='Background' Value='#F7F4EE'/></Trigger>
            <Trigger Property='IsSelected' Value='True'><Setter TargetName='row' Property='Background' Value='#F5EAE2'/><Setter TargetName='row' Property='BorderBrush' Value='#B35A3B'/></Trigger></ControlTemplate.Triggers>
            </ControlTemplate></Setter.Value></Setter></Style>");
            list.SelectionChanged+=(s,e)=>{if(!rendering)RenderDetail(false);};Add(left,list,1);
            Add(split,new Border{Background=Paint(Line)},0,1);detailScroll.Background=Paint("#F8F7F2");detailScroll.Content=Gap(details,23,23,21,16);Add(split,detailScroll,0,2);
            RuleLine(root,5);
            var foot=GridOf("a","a * a a");Add(foot,Gap(Glyph("\uE946",Accent,16),0,0,9));Add(foot,status,0,1);
            var task=Btn(I18n.T("Диспетчер задач  ↗","Task Manager  ↗"),Bg,Ink);task.Padding=new Thickness(12,6,12,6);task.MinHeight=30;
            task.Click+=(s,e)=>{try{Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"Taskmgr.exe")){UseShellExecute=false});}catch{MessageBox.Show(this,I18n.T("Нажмите Ctrl + Shift + Esc.","Press Ctrl + Shift + Esc."),I18n.T("Диспетчер задач","Task Manager"));}};
            Add(foot,task,0,2);var exit=Btn(I18n.T("Выйти из RiverCheck","Exit RiverCheck"),"#A64C30","#FFFFFC");exit.Padding=new Thickness(13,8,13,8);exit.MinHeight=32;exit.Click+=(s,e)=>Close();Add(foot,Gap(exit,10),0,3);Add(root,Gap(foot,27,13,23,14),6);
            timer.Tick+=async(s,e)=>{
                if(WindowState==WindowState.Minimized)return;
                UpdateTabSummary();
                if(auto.IsChecked==true)await Scan();
                else if(tab==5 && !Busy && vpnItems!=null && vpnItems.Any(v=>v.State==VpnState.Connected && !VpnControl.Fresh(v)))
                    Render(true);
            };
            StateChanged+=async(s,e)=>{if(live && IsVisible && WindowState!=WindowState.Minimized){UpdateTabSummary();if(auto.IsChecked==true)await Scan();}};
            Closed+=(s,e)=>timer.Stop();stamp.Text=I18n.T("Читаю список процессов…","Reading processes…");status.Text=I18n.T("Проверка на этом компьютере","Local check");Render(false);
            if(live)Loaded+=async(s,e)=>{await Scan();if(IsVisible)timer.Start();};
        }

        TabSnapshot browser;
        DateTime browserAt;
        bool readingTabs;
        readonly List<Row> browserRows=new List<Row>();
        readonly string warning=I18n.T("Перед игрой выйдите из RiverCheck.","Exit RiverCheck before playing.");
        async Task Scan()
        {
            if(scanning||readingTabs||closingApp||optionsOpen)return;
            scanning=true;refresh.IsEnabled=false;
            if(tab!=3)RenderDetail(true);
            try{
                var data=await Task.Run(()=>ManagementScan.Take());
                if(IsVisible){scanning=false;Present(data);LoadIcons(data);}
            }catch(Exception err){stamp.Text=I18n.T("Список устарел","Snapshot out of date");status.Text=I18n.T("Обновление не удалось. ","Refresh failed. ")+warning;status.ToolTip=err.Message;}
            finally{bool failed=scanning;scanning=false;refresh.IsEnabled=true;if(failed && tab!=3)RenderDetail(true);}
        }
        public void Present(Snapshot value)
        {
            var next=Apps.List(value);
            if(snap!=null){
                var before=apps.ToDictionary(a=>a.Key);
                var after=next.ToDictionary(a=>a.Key);
                foreach(var a in apps)if(!after.ContainsKey(a.Key))
                    changes.Insert(0,new Change{App=a,Kind=0,At=value.At});
                foreach(var a in next){
                    AppGroup old;
                    if(!before.TryGetValue(a.Key,out old))changes.Insert(0,new Change{App=a,Kind=1,At=value.At});
                    else if(!a.Processes.Any(p=>old.Processes.Any(o=>Key(o)==Key(p))))changes.Insert(0,new Change{App=a,Kind=2,At=value.At});
                }
                if(changes.Count>250)changes.RemoveRange(250,changes.Count-250);
            }
            snap=value;apps=next;export.IsEnabled=true;
            TrackWindows(value);
            if(snap.RoomOpen){
                imported=null;browser=null;browserRows.Clear();
                ResetAdvanced();
                if(tab==2)search.Clear();
            }
            stamp.Text=I18n.T("Снимок в ","Snapshot at ")+snap.At.ToString("HH:mm:ss");
            status.Text=(snap.RoomOpen?I18n.T("Клиент уже запущен. Завершите проверку и выйдите.","Client already running. Finish the check and exit."):I18n.T("Перед началом игры полностью закройте RiverCheck.","Exit RiverCheck completely before you start playing."));
            status.Foreground=Paint(snap.RoomOpen?"#AE3629":Ink);
            ShowTargetStatus();
            status.ToolTip=I18n.T("Процессов: ","Processes: ")+snap.Items.Count+I18n.T(". Доступных списков DLL: ",". DLL lists available: ")+snap.ModulesRead+". "+I18n.Network(snap.Network);
            Render(true);
        }
        async Task TabsScan(BrowserTab closing=null)
        {
            if(Busy||snap==null||snap.RoomOpen||!IsVisible)return;
            if(closing!=null && !LiveTab(closing)){RenderDetail(false);return;}
            readingTabs=true;refresh.IsEnabled=false;stamp.Text=closing==null?T("Проверяю вкладки…","Checking tabs…"):T("Закрываю вкладку…","Closing tab…");UpdateTabSummary();RenderDetail(false);
            try{
                var now=await Task.Run(()=>ManagementScan.Take());
                if(!IsVisible)return;
                Present(now);
                if(now.RoomOpen)return;
                var result=TabCloseResult.Blocked;
                if(closing!=null){
                    if(!LiveTab(closing))return;
                    stamp.Text=T("Закрываю вкладку…","Closing tab…");
                    result=await Task.Run(()=>BrowserReader.Close(closing,now));
                    if(result==TabCloseResult.Sent)await Task.Delay(750);
                    if(!IsVisible)return;
                    now=await Task.Run(()=>ManagementScan.Take());
                    if(!IsVisible)return;
                    Present(now);
                    if(now.RoomOpen)return;
                }
                var data=await Task.Run(()=>BrowserReader.Scan(now));
                if(!IsVisible)return;
                if(await Task.Run(()=>Engine.ClientStarted())) {
                    imported=null;browser=null;browserRows.Clear();
                    Present(await Task.Run(()=>ManagementScan.Take()));return;
                }
                if(closing!=null)data.ActionStatus=LocationOf(closing)+"\n"+TabResult(closing,result,data);
                ShowTitles(data);
            }catch(Exception){imported=null;browser=new TabSnapshot{Partial=true,Status=I18n.T("Не удалось получить список вкладок. Проверьте открытые окна вручную.","Could not read tabs. Check browser windows manually.")};browserRows.Clear();browserAt=DateTime.UtcNow;}
            finally{readingTabs=false;refresh.IsEnabled=true;if(IsVisible){stamp.Text=I18n.T("Снимок в ","Snapshot at ")+snap.At.ToString("HH:mm:ss");Render(false);}}
        }
        IEnumerable<Row> Rows()
        {
            if(snap==null)return new Row[0];
            if(tab==1)return snap.Items.OrderBy(p=>p.Name,StringComparer.OrdinalIgnoreCase).ThenBy(p=>p.Pid).Select(p=>new Row{Id=Key(p),Group=Apps.Single(p)});
            if(tab==2)return browserRows.OrderBy(r=>r.Group.Rule.Level);
            if(tab==3)return changes.Select(c=>new Row{Id=c.At.Ticks+"/"+c.App.Key,Group=c.App,Event=c});
            if(tab>=4)return AdvancedRows();
            return apps.Select(a=>new Row{Id=a.Key,Group=a});
        }
        static string Searchable(Row r){
            return r.Group.Name+" "+r.Group.Rule.Title+" "+(r.Service==null?"":r.Service.Name)+" "+(r.Browser==null?"":r.Browser.Browser)+" "+String.Join(" ",r.Group.Processes.Select(p=>Exe(p)+" "+p.Pid+" "+p.Description+" "+p.Publisher));
        }
        void Render(bool keep)
        {
            UpdateCounts();
            refresh.ToolTip=T("Обновляет процессы и службы. Вкладки и VPN проверяются отдельно.","Refresh updates processes and services. Check tabs and VPN separately.");
            var names=new[]{I18n.T("Приложения","Apps"),I18n.T("Процессы","Processes"),I18n.T("Вкладки","Tabs"),I18n.T("Изменения","Changes"),ServicesLabel,"VPN"};
            var values=new[]{apps.Count,snap==null?0:snap.Items.Count,imported==null?browserRows.Count:imported.Total,changes.Count,0,0};
            flagged.Visibility=tab>=4?Visibility.Collapsed:Visibility.Visible;
            for(int i=0;i<tabs.Length;i++){
                tabs[i].Visibility=i<4 || Advanced?Visibility.Visible:Visibility.Collapsed;
                var b=tabs[i];var text=Stack(true);Add(text,One(names[i],14,i==tab?Ink:Muted,i==tab));
                if(values[i]>0)Add(text,Gap(One(values[i].ToString(),12,i==tab?Accent:Muted),6,1));
                var segment=new Border{BorderThickness=new Thickness(0,0,0,2),BorderBrush=i==tab?Paint(Accent):Brushes.Transparent,Padding=new Thickness(0,10,0,9),Child=text};
                b.Content=segment;
            }
            columnTwo.Text=new[]{I18n.T("Процессы","Processes"),"PID",I18n.T("Браузер","Browser"),I18n.T("Время","Time"),"PID",T("Тип","Type")}[tab];
            actionColumn.Text=tab>=4?T("Статус","Status"):T("Отметка","Action");
            var oldScroll=FindScroll(list);double offset=keep && oldScroll!=null?oldScroll.VerticalOffset:0;
            rendering=true;list.Items.Clear();string q=search.Text.Trim();
            int sel=-1;
            foreach(var row in Rows()){
                var group=row.Group;var r=group.Rule;
                if(tab==0 && selectedLevel.HasValue && selectedLevel.Value!=r.Level)continue;
                if(tab<4 && flagged.IsChecked==true && r.Level>Level.Review)continue;
                if(q.Length>0 && Searchable(row).IndexOf(q,StringComparison.OrdinalIgnoreCase)<0)continue;
                string name=tab==1?Exe(group.Processes[0]):group.Name;
                string col=tab==1?group.Processes[0].Pid.ToString():tab==2?row.Browser.Browser:tab==3?row.Event.At.ToString("HH:mm:ss"):tab==4?row.Service.Pid.ToString():tab==5?row.Vpn.Provider:group.Processes.Count.ToString();
                var grid=GridOf("*","41 * 88 122");grid.Height=tab==1?37:48;
                Add(grid,Gap(IconFor(group,tab==1?18:23),4,0,8));Add(grid,Gap(One(name,14,Ink,tab!=1),1,0,12),0,1);
                Add(grid,Gap(One(col,13,Muted),0,0,5),0,2);
                string tag=tab>=4?r.Title:row.Event==null?Slug(r.Level):row.Event.What;
                Add(grid,Label(tag,row.Event==null?Tint(r.Level):row.Event.Kind==0?Accent:Muted),0,3);
                var box=new Border{BorderBrush=Paint("#EEECE6"),BorderThickness=new Thickness(0,0,0,1),Child=grid,Padding=new Thickness(10,0,0,0)};
                var li=new ListBoxItem{Content=box,Tag=row,ToolTip=name};
                System.Windows.Automation.AutomationProperties.SetName(li,name+" "+col+" "+tag);
                if(row.Id==detailKey)sel=list.Items.Count;
                list.Items.Add(li);
            }
            if(list.Items.Count>0)list.SelectedIndex=sel>=0?sel:0;
            else{
                var msg=tab==2 && browser==null?I18n.T("Проверка вкладок запускается отдельно","Start a separate tab check on the right"):tab==3 && changes.Count==0?I18n.T("Здесь появятся запущенные и закрытые программы","Apps you open or close will appear here"):tab==2 && imported!=null && browserRows.Count==0?I18n.T("В отчёте расширения нет отметок","No flags in the extension report"):I18n.T("Ничего не найдено","No matches");
                if(tab==2 && browser!=null && browser.Partial && browserRows.Count==0)
                    msg=T("Список вкладок недоступен","Tab list unavailable");
                if(tab>=4 && q.Length==0)msg=EmptyAdvanced();
                var info=new ListBoxItem{Content=Gap(Txt(msg,14,Muted),18,25,8,10),IsEnabled=false,Focusable=false};list.Items.Add(info);
            }
            rendering=false;RenderDetail(keep);
            if(oldScroll!=null){list.UpdateLayout();oldScroll.ScrollToVerticalOffset(offset);}
        }
        static ScrollViewer FindScroll(DependencyObject x){
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(x);i++){var ch=VisualTreeHelper.GetChild(x,i);var sc=ch as ScrollViewer??FindScroll(ch);if(sc!=null)return sc;}
            return null;
        }
        void DetailText(string s,int size=13,string color=Muted,bool bold=false,int top=8){
            Add(details,Gap(Txt(s,size,color,bold),0,top));
        }
        void Separator(){Add(details,Gap(new Border{Height=1,Background=Paint(Line)},0,16,0,10));}
        void RenderDetail(bool keep)
        {
            var li=list.SelectedItem as ListBoxItem;var row=li==null?null:li.Tag as Row;
            double offset=keep && row!=null && row.Id==detailKey?detailScroll.VerticalOffset:0;
            details.Children.Clear();detailKey=row==null?"":row.Id;
            if(tab>=4){AdvancedDetails(row);detailScroll.ScrollToVerticalOffset(offset);return;}
            if(tab==2){
                if(browser!=null){
                    Add(details,Gap(tabClock,0,0,0,10));
                    if(!String.IsNullOrEmpty(browser.ActionStatus)){
                        DetailText(browser.ActionStatus,13,Ink,true,0);
                        Separator();
                    }
                }
                if(row==null)TabFooter();
            }
            if(row==null){
                if(tab!=2){DetailText(tab==3?I18n.T("Что изменилось","What changed"):I18n.T("Выберите приложение","Choose an app"),17,Ink,true);
                    DetailText(tab==3?I18n.T("Сравниваются последовательные снимки. Изменения видны только в текущем сеансе.","Compares consecutive snapshots during this session only."):I18n.T("Выберите строку, чтобы увидеть причину отметки и имена процессов.","Select a row for the reason and process names."));}
                detailScroll.ScrollToTop();return;
            }
            AppGroup g=row.Group;var rule=g.Rule;
            var heading=GridOf("a","a *");Add(heading,Gap(IconFor(g,33),0,0,12));Add(heading,Serif(g.Name,row.Browser==null?22:18),0,1);Add(details,heading);
            if(row.Event!=null)DetailText(row.Event.What+I18n.T(" в "," at ")+row.Event.At.ToString("HH:mm:ss")+I18n.T("   ·   Состояние на момент события","   ·   At the time of the event"),12,Muted,true);
            DetailText(Slug(rule.Level)+"   ·   "+rule.Title,13,Tint(rule.Level),true,18);
            var reason=Txt(rule.Why,14,Ink);reason.LineHeight=20;Add(details,Gap(reason,0,7));
            if(row.Browser!=null){TabAction(row.Browser);Separator();TabFooter();detailScroll.ScrollToVerticalOffset(offset);return;}
            if(g.Processes.Any(p=>p.Python))DetailText(I18n.T("В процессе загружена библиотека Python.","This process has a Python library loaded."),13,"#8A570B",true);
            if(rule.Title.IndexOf("VPN",StringComparison.OrdinalIgnoreCase)>=0)DetailText(I18n.Network(snap.Network),13,Ink,true);
            if(row.Event==null && !snap.RoomOpen)AppActions(g);
            if(row.Event==null && rule.Level<=Level.Review && g.Processes.Any(AppCloser.Eligible))
                DetailText(I18n.T("После выхода проверьте значок рядом с часами. Если программа осталась в списке, закройте её через меню значка.","Check the tray next to the clock. If the app is still running, quit from its tray menu."),13);
            if(tab==0 && !snap.RoomOpen && rule.Level!=Level.Close && g.Processes.Any(p=>p.Owned && !Rules.IsRoom(p))){
                var personal=Btn(Policy.Marked(g.Key)?I18n.T("Убрать личную отметку","Remove reminder"):I18n.T("Отмечать перед игрой","Flag before playing"),"#F8F7F2",Accent);
                personal.BorderBrush=Paint("#DDD6C9");personal.MinHeight=32;personal.Padding=new Thickness(11,6,11,6);
                personal.ToolTip=I18n.T("Сохранить локальную отметку для этой программы","Save a local reminder for this app");
                personal.Click+=(s,e)=>{try{Policy.Toggle(g.Key);apps=Apps.List(snap);Render(false);}catch{MessageBox.Show(this,I18n.T("Проверьте права на папку RiverCheck в LocalAppData.","Check permissions for the RiverCheck folder in LocalAppData."),I18n.T("Не удалось сохранить отметку","Could not save reminder"));}};
                Add(details,Gap(personal,0,12));
            }
            Separator();
            Add(details,Gap(Serif(I18n.T("Процессы · ","Processes · ")+g.Processes.Count,18),0,5,0,2));
            foreach(var sub in g.Processes.GroupBy(p=>new{p.Name,p.HasWindow,Known=p.WindowCount>=0})
                .OrderByDescending(x=>x.Key.HasWindow).ThenBy(x=>x.Key.Name)){
                string kind=sub.Key.HasWindow?I18n.T("   ·   окно","   ·   window"):
                    sub.Key.Known?"   ·   "+T("В фоне","Background"):"";
                DetailText(Exe(sub.First())+kind,13,Ink,true,9);
                DetailText("PID  "+String.Join(", ",sub.Select(p=>p.Pid)),12,Muted,false,2);
            }
            Metadata(g,row.Event!=null);
            var paths=g.Processes.Select(p=>p.Path).Where(x=>!String.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if(paths.Count>0){
                var show=new Expander{Header=I18n.T("Пути к файлам","File paths"),Foreground=Paint(Accent),FontSize=13,IsExpanded=expanded.Contains(detailKey)};
                string id=detailKey;show.Expanded+=(s,e)=>expanded.Add(id);show.Collapsed+=(s,e)=>expanded.Remove(id);
                show.Content=Gap(Txt(String.Join("\n\n",paths),12,Muted),0,8);Add(details,Gap(show,0,16));
            }
            else DetailText(I18n.T("Путь к файлу недоступен.","File path unavailable."),12);
            DetailText(I18n.T("Рекомендации помогают проверить компьютер вручную. Ни одна отметка не гарантирует, что приложение разрешено.","These are suggestions for manual review. No label guarantees that an app is allowed."),12,Muted,false,18);
            detailScroll.ScrollToVerticalOffset(offset);
        }
        readonly HashSet<string> expanded=new HashSet<string>();
        static string Clean(string s){return (s??"").Replace('\r',' ').Replace('\n',' ').Replace('\t',' ');}
        public string Report(){
            var b=new StringBuilder();
            b.AppendLine("RiverCheck 1.0.0-rc.4    "+snap.At.ToString("dd.MM.yyyy HH:mm:ss"));
            b.AppendLine(I18n.T("Процессов: ","Processes: ")+snap.Items.Count+I18n.T(". Проверено списков библиотек: ",". DLL lists checked: ")+snap.ModulesRead+". "+I18n.Network(snap.Network));
            b.AppendLine(I18n.T("Вкладки и пути к файлам в отчёт не включены. Перед игрой полностью закройте RiverCheck.","Tab titles and paths are omitted. Exit RiverCheck completely before playing."));
            b.AppendLine(I18n.T("\r\nЗАПУЩЕННЫЕ ПРИЛОЖЕНИЯ","\r\nRUNNING APPLICATIONS"));
            foreach(var g in apps){
                b.AppendLine(Clean(g.Name)+"   /   "+Slug(g.Rule.Level)+"   /   "+Clean(g.Rule.Title));
                b.AppendLine("    "+Clean(g.Rule.Why));b.AppendLine("    PID "+String.Join(", ",g.Processes.Select(p=>p.Pid)));
            }
            b.AppendLine(I18n.T("\r\nИЗМЕНЕНИЯ МЕЖДУ СНИМКАМИ","\r\nCHANGES BETWEEN SNAPSHOTS"));
            foreach(var c in changes)b.AppendLine(c.At.ToString("HH:mm:ss")+"   "+c.What+"   "+Clean(c.App.Name));
            b.AppendLine(I18n.T("\r\nВСЕ ПРОЦЕССЫ, КРОМЕ ЭТОГО ЭКЗЕМПЛЯРА RIVERCHECK","\r\nALL PROCESSES EXCEPT THIS INSTANCE OF RIVERCHECK"));
            foreach(var p in snap.Items.OrderBy(p=>p.Name))b.AppendLine(p.Pid+"    "+Clean(Exe(p))+(p.Python?"   [Python DLL]":""));
            b.AppendLine(I18n.T("Имена программ и PID могут быть личными данными. Проверьте отчёт перед отправкой. Решение остаётся за вами.","App names and PIDs may be personal. Review before sharing. You decide what to close."));
            return b.ToString();
        }
        void Save(){
            if(snap==null)return;
            var choice=MessageBox.Show(this,I18n.T("Добавить названия программ и PID? Выберите «Нет» для сводки только с количеством отметок.","Include app names and PIDs? Choose No for counts only."),"RiverCheck",MessageBoxButton.YesNoCancel,MessageBoxImage.Question,MessageBoxResult.No);
            if(choice==MessageBoxResult.Cancel)return;
            var full=choice==MessageBoxResult.Yes;
            var dlg=new SaveFileDialog{Title=full?I18n.T("Отчёт включает имена программ и PID. Проверьте его перед отправкой.","Includes app names and PIDs. Review before sharing."):I18n.T("Только сводка","Summary only"),Filter=I18n.T("Текстовый отчёт (*.txt)|*.txt","Text report (*.txt)|*.txt"),FileName="RiverCheck-"+DateTime.Now.ToString("yyyyMMdd-HHmm")+".txt",AddExtension=true,OverwritePrompt=true};
            if(dlg.ShowDialog(this)!=true)return;
            try{File.WriteAllText(dlg.FileName,full ? Report() : Summary(),new UTF8Encoding(true));stamp.Text=I18n.T("Отчёт сохранён","Report saved");}
            catch(Exception e){MessageBox.Show(this,e.Message,I18n.T("Не удалось сохранить отчёт","Could not save report"));}
        }
    }
}

