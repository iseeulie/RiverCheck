using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using Microsoft.Win32;

namespace RiverCheck
{
    public sealed partial class MainWindow
    {
        bool loadingIcons, optionsOpen;
        static string T(string ru,string en){return I18n.T(ru,en);}
        static string Theme(string c)
        {
            if (!I18n.Dark) return c;
            switch(c) {
                case Ink: return "#F2EFE7";
                case Muted: return "#C2BDB3";
                case Line: return "#494741";
                case Accent: return "#F4A180";
                case White: return "#262522";
                case Bg: return "#1F1E1B";
                case "#B0312B": case "#AE3629": return "#FF8981";
                case "#A14813": case "#DB701B": return "#FFAD67";
                case "#396646": return "#99CBA1";
                case "#816700": case "#8A570B": return "#E4C75C";
                case "#D4CFC5": case "#DDD6C9": case "#DAD6CB": return "#56534F";
                case "#CDCAC1": case "#C8C5BD": return "#68645C";
                case "#F7F4EE": case "#EFECE5": return "#383632";
                case "#F5EAE2": return "#49342B";
                case "#F3F1EB": return "#2F2D29";
                case "#EEECE6": return "#373530";
                case "#F8F7F2": return "#2C2A26";
                default: return c;
            }
        }
        static object StyledXaml(string text)
        {
            return XamlReader.Parse(Regex.Replace(text,"#[0-9A-F]{6}",m=>Theme(m.Value)));
        }

        // Shell calls may block on providers. Never perform them on the UI thread.
        internal static ImageSource ReadIcon(string file)
        {
            try {
                if(!Engine.IsLocalFile(file) || !file.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))return null;
                using(var ic=System.Drawing.Icon.ExtractAssociatedIcon(file)){
                    if(ic==null)return null;
                    var img=System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(ic.Handle,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
                    img.Freeze();
                    return img;
                }
            }catch(Exception){return null;}
        }
        async void LoadIcons(Snapshot data)
        {
            if(loadingIcons || data.RoomOpen || icons.Count>=460)return;
            loadingIcons=true;
            try {
                var files=data.Items.Where(p=>p.Owned && !Rules.IsRoom(p) && p.Path.Length>0 && !icons.ContainsKey(p.Path))
                    .Select(p=>p.Path).Distinct(StringComparer.OrdinalIgnoreCase).Take(460-icons.Count).ToList();
                if(files.Count==0)return;
                var loaded=await Task.Run(()=>files.ToDictionary(f=>f,ReadIcon,StringComparer.OrdinalIgnoreCase));
                if(!IsVisible || snap==null || snap.RoomOpen)return;
                foreach(var pair in loaded)icons[pair.Key]=pair.Value;
                Render(true);
            }catch(Exception){}finally{loadingIcons=false;}
        }
        void Metadata(AppGroup g,bool historical)
        {
            var p=g.Processes.FirstOrDefault(x=>x.Owned && (x.Description!="" || x.Signature!="unknown")) ?? g.Processes.First();
            if(p.Description!="" || p.Signature!="unknown"){
                Separator();
                DetailText(Exe(p),13,Ink,true,0);
                if(p.Description!="")DetailText(Clean(p.Description),13,Muted,false,3);
                if(p.Signature=="valid" && p.Publisher!="")
                    DetailText(T("Проверенная подпись · ","Verified signature · ")+Clean(p.Publisher),13,Ink,false,6);
                else {
                    if(p.Company!="")DetailText(T("Компания в описании · ","Company in file · ")+Clean(p.Company),12);
                    DetailText(p.Signature=="unsigned"?T("Встроенная подпись не найдена.","No embedded signature found."):
                        p.Signature=="unverified"?T("Не удалось подтвердить подпись локально.","Signature could not be verified offline."):
                        T("Подпись не проверялась.","Signature not checked."),12);
                }
            }
            var modules=g.Processes.SelectMany(x=>x.Modules).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if(modules.Count>0) {
                DetailText(T("Библиотеки · ","Libraries · ")+String.Join(", ", modules),12);
                DetailText(T("Загруженный модуль не доказывает, что его функции используются.","A loaded library does not prove its functions are in use."),12);
            }
            if(historical || snap.RoomOpen)return;
            var ids=new HashSet<int>(g.Processes.Select(x=>x.Pid));
            var parents=new HashSet<int>(g.Processes.Select(x=>x.ParentPid).Where(id=>id>0));
            var relatives=snap.Items.Where(x=>!ids.Contains(x.Pid) && x.Owned);
            var up=relatives.Where(x=>parents.Contains(x.Pid)).Select(Exe).Distinct().Take(8);
            var down=relatives.Where(x=>x.ParentPid>0 && ids.Contains(x.ParentPid)).Select(Exe).Distinct().Take(8);
            if(up.Any())DetailText(T("Родитель · ","Parent · ")+String.Join(", ", up),12);
            if(down.Any())DetailText(T("Дочерние процессы · ","Children · ")+String.Join(", ", down),12);
        }
        public string Summary()
        {
            var result=new StringBuilder("RiverCheck 1.0.0-rc.1\r\n");
            foreach(var level in new[]{Level.Close,Level.Review,Level.Other,Level.Info})
                result.AppendLine(Slug(level)+"   "+apps.Count(a=>a.Rule.Level==level));
            result.AppendLine(T("Приведено количество приложений. Вкладки не учитываются.","Counts refer to applications only. Tabs are excluded."));
            return result.ToString();
        }
        void AddImport()
        {
            var button=Btn(T("Импорт из RiverCheck Tabs","Import from RiverCheck Tabs"),White,Ink);
            button.BorderBrush=Paint(Line);
            button.IsEnabled=!readingTabs && !scanning && snap!=null && !snap.RoomOpen;
            button.ToolTip=T("Откройте JSON из расширения. Он заменит предыдущий список.","Open a JSON file from the extension to replace the previous list.");
            button.Click+=async(s,e)=>{
                if(scanning || readingTabs || snap==null || snap.RoomOpen)return;
                readingTabs=true;refresh.IsEnabled=false;
                try{
                    var dialog=new OpenFileDialog{Filter="RiverCheck Tabs (*.json)|*.json",CheckFileExists=true};
                    if(dialog.ShowDialog(this)!=true)return;
                    string path=dialog.FileName;
                    RenderDetail(true);
                    var report=await Task.Run(()=>TabImport.Read(path));
                    if(!IsVisible)return;
                    var current=await Task.Run(()=>Engine.Scan());
                    if(!IsVisible)return;
                    Present(current);
                    if(!current.RoomOpen)ShowImport(report);
                }
                catch(Exception){if(IsVisible)MessageBox.Show(this,T("Выберите локальный JSON из RiverCheck Tabs размером до 64 КБ.","Choose a local RiverCheck Tabs JSON file up to 64 KB."),"RiverCheck");}
                finally{readingTabs=false;refresh.IsEnabled=true;if(IsVisible)RenderDetail(true);}
            };
            Add(details,Gap(button,0,7));
        }
        TabImport imported;
        void ShowImport(TabImport report)
        {
            if(snap==null || snap.RoomOpen)return;
            imported=report;
            browserRows.Clear();
            browser=new TabSnapshot {Status=T("Импорт. Всего вкладок — ","Imported. Total tabs: ")+report.Total+
                T(". Без отметки — ",". Unflagged: ")+report.Neutral+T(". Для новой проверки повторите экспорт.",". Re-export for a fresh check.")};
            browserAt=DateTime.Now;
            foreach(var entry in report.Items){
                var title=entry.Level==Level.Other?T("Сервис не определён","Unidentified service"):entry.Service;
                var reason=entry.Level==Level.Close ? T("Расширение распознало покерный инструмент. Закройте соответствующие вкладки перед игрой.","The extension recognized a poker tool. Close the matching tabs before playing.") :
                    entry.Level==Level.Review ? T("Проверьте назначение вкладок в браузере. В отчёте расширения доступны только названия сервисов и количество.","Check these tabs manually. The extension report contains only service names and counts.") :
                    T("Расширению не хватило данных для проверки этих вкладок. Просмотрите их в браузере.","The extension could not classify these tabs. Inspect them in your browser.");
                var g=new AppGroup{Name=title+" × "+entry.Count,Key="summary"+browserRows.Count,
                    Rule=new Rule{Level=entry.Level,Title="RiverCheck Tabs",Why=reason}};
                browserRows.Add(new Row{Id=g.Key,Group=g,Browser=new BrowserTab{Browser=T("Импорт","Import"),Title=title}});
            }
            detailKey="";search.Clear();Render(false);
        }
        void AddSettings(Grid top)
        {
            var settings=Btn("",Bg);settings.Content=Glyph("\uE713",Ink,17);
            settings.ToolTip=T("Настройки и обновления","Settings and updates");
            System.Windows.Automation.AutomationProperties.SetName(settings,(string)settings.ToolTip);
            settings.Padding=new Thickness(8);settings.Click+=(s,e)=>Options();
            Add(top,Gap(settings,7),0,5);
        }
        void Launch(string url){
            try{Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}
            catch(Exception){MessageBox.Show(this,T("Не удалось открыть браузер.","Could not open your browser."),"RiverCheck");}
        }
        void Options()
        {
            if(optionsOpen || readingTabs)return;
            optionsOpen=true;
            try{
                var panel=Stack();
                var box=new Window{Owner=this,Title=T("Настройки","Settings")+" · RiverCheck",
                    FontFamily=FontFamily,Width=Math.Min(520,SystemParameters.WorkArea.Width),
                    Height=Math.Min(690,SystemParameters.WorkArea.Height),MinWidth=340,MinHeight=300,
                    WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Paint(Bg),ShowInTaskbar=false,
                    Content=new ScrollViewer{Content=Gap(panel,26,22,26,22),VerticalScrollBarVisibility=ScrollBarVisibility.Auto}};
                box.Resources[typeof(Button)]=ButtonStyle();
                var head=GridOf("a","* a");Add(panel,head);
                Add(head,Serif(T("Настройки","Settings"),26));
                Add(head,Txt("RiverCheck 1.0.0-rc.1",12,Muted),0,1);
                var languages=GridOf("a","* a");Add(panel,Gap(languages,0,19,0,19));
                var english=new CheckBox{Content="English / Английский",IsChecked=I18n.English,FontSize=14};
                var night=new CheckBox{Content=T("Тёмная тема","Dark mode"),IsChecked=I18n.Dark,FontSize=14};
                ToggleSkin(english);ToggleSkin(night);Add(languages,english);Add(languages,night,0,1);
                RuleLine(panel,0);
                var rev=Serif("",19);Add(panel,Gap(rev,0,15,0,7));
                Action refreshRev=()=>rev.Text=T("База правил · ","Rule catalog · ")+Updates.DatabaseVersion;
                refreshRev();
                var msg=Txt(Updates.Configured?T("По кнопке RiverCheck проверит базу и версию на GitHub. Список программ и вкладок остаётся на компьютере.",
                    "Check the catalog and app version on GitHub on demand. App and tab lists stay on your PC."):
                    T("В этой сборке доступны обновления из файла TSV.","This build supports updates from a local TSV file."),13,Muted);
                Add(panel,msg);
                var controls=new WrapPanel();Add(panel,Gap(controls,0,12,0,12));
                var check=Btn(T("Проверить GitHub","Check GitHub"),Ink,White);
                var file=Btn(T("Загрузить TSV","Import TSV"));
                var reset=Btn(T("Сбросить","Reset"),Bg,Accent);
                check.IsEnabled=Updates.Configured;Add(controls,Gap(check,0,0,7));Add(controls,Gap(file,0,0,4));Add(controls,reset);
                var release=Btn(T("Версии на GitHub  ↗","GitHub releases  ↗"),Bg,Accent);
                var issue=Btn(T("Сообщить об ошибке  ↗","Report a detection issue  ↗"),Bg,Accent);
                bool busy=false;
                var done=Btn(T("Готово","Done"),Ink,White);done.IsDefault=true;
                Func<Func<string>,Task> update=async operation=>{
                    if(busy)return;
                    busy=true;controls.IsEnabled=false;done.IsEnabled=false;
                    msg.Text=T("Проверяю…","Checking…");
                    try{
                        msg.Text=await Task.Run(operation);
                        refreshRev();
                        if(Updates.NewRelease)release.Content=T("Скачать ","Get ")+Updates.LatestVersion+"  ↗";
                        if(snap!=null){
                            apps=Apps.List(snap);
                            foreach(var row in browserRows.Where(r=>r.Browser.Pid>0))row.Group.Rule=Policy.Tab(row.Browser.Title);
                            Render(true);
                        }
                    }catch(Exception){msg.Text=T("Операция не удалась.","Operation failed.");}
                    finally{busy=false;controls.IsEnabled=true;done.IsEnabled=true;}
                };
                box.Closing+=(s,e)=>{if(busy)e.Cancel=true;};
                check.Click+=async(s,e)=>await update(()=>Updates.Check(I18n.English));
                file.Click+=async(s,e)=>{
                    var dlg=new OpenFileDialog{Filter="RiverCheck (*.tsv)|*.tsv",CheckFileExists=true};
                    if(dlg.ShowDialog(box)==true){string path=dlg.FileName;await update(()=>Updates.Import(path,I18n.English));}
                };
                reset.Click+=async(s,e)=>{
                    if(MessageBox.Show(box,T("Вернуть встроенную базу? Загруженные обновления правил будут удалены.","Restore the built-in catalog? Downloaded rule updates will be removed."),"RiverCheck", MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes)
                        await update(()=>Updates.Reset(I18n.English));
                };
                RuleLine(panel,0);
                Add(panel,Gap(Serif(T("Как читать отметки","Reading the results"),19),0,14,0,6));
                Action<Level,string> explain=(level,text)=>{
                    var line=GridOf("a","116 *");Add(line,Label(Slug(level),Tint(level)));Add(line,Txt(text,13),0,1);
                    Add(panel,Gap(line,0,5,0,4));
                };
                explain(Level.Close,T("Сохраните работу и закройте до игры.","Save your work and quit before playing."));
                explain(Level.Review,T("Проверьте активные функции вручную.","Check active features manually."));
                explain(Level.Other,T("Данных мало. Не завершайте системные процессы.","Limited evidence. Leave system processes running."));
                explain(Level.Info,T("Учтите настройки и правила площадки.","Check settings and the rules where you play."));
                Add(panel,Gap(Txt(T("Ошибочная отметка или пропуск? В форме GitHub укажите только название сервиса и ожидаемую отметку. Форма публичная. Отчёт к ней не прикрепляется.",
                    "Wrong or missing label? Share only the service name and expected label in the public GitHub form. No report is attached."),13,Muted),0,13));
                var links=new WrapPanel();Add(panel,Gap(links,0,3,0,10));
                foreach(var link in new[]{release,issue}) {
                    link.IsEnabled=Updates.Configured;link.Padding=new Thickness(0,5,0,5);Add(links,Gap(link,0,0,17));
                }
                release.Click+=(s,e)=>Launch(Updates.ReleasesUrl);
                issue.Click+=(s,e)=>Launch(Updates.ReleasesUrl.Replace("/releases","/issues/new?template=detection.yml"));
                done.Click+=(s,e)=>box.DialogResult=true;Add(panel,done);
                if(box.ShowDialog()!=true || (I18n.English==english.IsChecked && I18n.Dark==night.IsChecked))return;
                bool changed=I18n.English!=english.IsChecked;
                I18n.English=english.IsChecked==true;I18n.Dark=night.IsChecked==true;
                try{I18n.Save();}catch(Exception){MessageBox.Show(this,T("Настройки действуют только до выхода.","Settings will last for this session only."),"RiverCheck");}
                Reopen(changed);
            }finally{optionsOpen=false;}
        }
        void Reopen(bool languageChanged)
        {
            var next=new MainWindow(true){WindowStartupLocation=WindowStartupLocation.Manual,Left=Left,Top=Top,Width=Width,Height=Height};
            next.WindowState=WindowState;
            next.auto.IsChecked=auto.IsChecked;next.flagged.IsChecked=flagged.IsChecked;
            next.tab=tab;
            foreach(var c in changes) {
                if(languageChanged) {
                    c.What=c.What=="Закрыто" || c.What=="Closed"?T("Закрыто","Closed"):c.What=="Открыто" || c.What=="Opened"?T("Открыто","Opened"):T("Перезапуск","Restarted");
                    var copy=new Snapshot(); copy.Items.AddRange(c.App.Processes);
                    c.App=Apps.List(copy).FirstOrDefault()??c.App;
                }
                next.changes.Add(c);
            }
            foreach(var kv in icons)next.icons[kv.Key]=kv.Value;
            if(snap!=null){
                if(!snap.RoomOpen && browser!=null){
                    if(imported!=null)next.ShowImportAfterPresent(imported,browserAt,snap);
                    else {
                        next.browser=browser;next.browserAt=browserAt;
                        if(languageChanged)next.browser.Status=T("Снимок заголовков. Для обновления повторите проверку.","Title snapshot. Check again to refresh.");
                        foreach(var r in browserRows){r.Group.Rule=Policy.Tab(r.Browser.Title);next.browserRows.Add(r);}
                    }
                }
                next.detailKey=detailKey;next.Present(snap);
            }
            next.search.Text=search.Text;
            timer.Stop();
            Application.Current.MainWindow=next;
            next.Show();Close();
        }
        void ShowImportAfterPresent(TabImport report,DateTime at,Snapshot snapshot){
            snap=snapshot;ShowImport(report);browserAt=at;
        }
    }
}
