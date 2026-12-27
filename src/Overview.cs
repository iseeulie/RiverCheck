using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace RiverCheck
{
    public sealed partial class MainWindow
    {
        static readonly Level[] priorities={Level.Close,Level.Review,Level.Other};
        readonly Button[] counts=new Button[priorities.Length];
        readonly Button tabSummary=Btn("",Bg,Muted);
        readonly TextBlock tabClock=Txt("",12,Muted,true);
        Level? selectedLevel;

        void Navigate(int destination,Level? level,bool clearFlagged)
        {
            if(destination>=4 && !Advanced)return;
            tab=destination;
            detailKey="";
            selectedLevel=level;
            if(clearFlagged)flagged.IsChecked=false;
            if(search.Text.Length>0)search.Clear();
            else Render(false);
        }

        Grid Overview()
        {
            var line=GridOf("a","a * a");
            var row=Stack(true);
            var icon=Glyph("\uE71C",Muted,13);
            var caption=One(T("Отфильтровать приложения","Filter apps"),12,Muted,true);
            icon.ToolTip=caption.Text;
            Add(row,Gap(icon,3,0,6));
            Add(row,Gap(caption,0,0,4));
            line.SizeChanged+=(s,e)=>caption.Visibility=e.NewSize.Width<1000?Visibility.Collapsed:Visibility.Visible;
            for(int i=0;i<priorities.Length;i++) {
                Level level=priorities[i];
                var b=counts[i]=Btn("",Bg);
                b.MinHeight=28;b.Padding=new Thickness(7,3,7,3);
                b.Click+=(s,e)=>Navigate(0,selectedLevel==level?(Level?)null:level,true);
                Add(row,Gap(b,0,0,2));
            }
            Add(line,row);
            tabSummary.MinHeight=28;
            tabSummary.Padding=new Thickness(8,3,6,3);
            tabSummary.HorizontalAlignment=HorizontalAlignment.Right;
            tabSummary.Click+=(s,e)=>Navigate(2,null,true);
            Add(line,tabSummary,0,1);
            ToggleSkin(advanced);
            advanced.ToolTip=T("На этот сеанс. Открывает действия с фоновыми процессами, службами и VPN.","Enable background process, service and VPN controls for this session.");
            advanced.Click+=(s,e)=>{
                if(Busy || snap==null || snap.RoomOpen){advanced.IsChecked=advanced.IsChecked!=true;return;}
                if(!Advanced)ResetAdvanced();
                Render(true);
            };
            Add(line,Gap(advanced,14,0,0,0),0,2);
            return line;
        }

        // Only a fresh tab scan can advance this clock. Process refreshes, file imports
        // and theme changes must never make old browser results appear current.
        internal static string SnapshotAge(DateTime? utc,DateTime now)
        {
            if(!utc.HasValue)return T("Время неизвестно","Time unknown");
            if(utc.Value>now)return T("Проверьте часы","Check clock");
            if(now-utc.Value>=TimeSpan.FromMinutes(BrowserReader.TabAgeMinutes))return T("Проверить снова","Recheck");
            return "";
        }

        void UpdateTabSummary()
        {
            bool blocked=snap!=null && snap.RoomOpen;
            bool hasData=browser!=null && !blocked;
            string tabsLabel=T("Вкладки","Tabs");
            string state=T("Не проверены","Not checked");
            string time="";
            bool attention=true;
            int marked=0;
            if(blocked)state=T("Недоступно","Unavailable");
            else if(readingTabs)state=T("Проверяю вкладки…","Checking tabs…");
            else if(hasData) {
                DateTime? utc=imported==null?(DateTime?)browserAt:imported.ScannedUtc;
                string age=SnapshotAge(utc,DateTime.UtcNow);
                string source=imported==null?T("Заголовки","Titles"):T("Расширение","Extension");
                string at=utc.HasValue?utc.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm"):"";
                time=source+(at==""?"":"   "+at);
                if(browser.Partial)time+="   ·   "+T("Неполная проверка","Partial check");
                if(age!="")time+="   ·   "+age;
                attention=age!="" || browser.Partial;
                state=age!=""?age:browser.Partial?T("Неполная проверка","Partial check"):
                    source+" "+utc.Value.ToLocalTime().ToString("HH:mm");
                marked=imported==null?browserRows.Count(r=>r.Group.Rule.Level<=Level.Review):
                    imported.Items.Where(r=>r.Level<=Level.Review).Sum(r=>r.Count);
            }
            tabClock.Text=time;
            tabClock.Foreground=Paint(attention?Tint(Level.Review):Muted);
            string text=tabsLabel+(marked>0?"   ·   "+T("С отметками","Flagged")+" "+marked:"")+"   ·   "+state;
            tabSummary.Content=One(text+"  ›",13,marked>0?Accent:attention?Tint(Level.Review):Muted,true);
            tabSummary.ToolTip=time.Length==0?text:time;
            AutomationProperties.SetName(tabSummary,text);
            tabSummary.IsEnabled=!blocked && !readingTabs;
            advanced.IsEnabled=!blocked && snap!=null;
        }

        void UpdateCounts()
        {
            for(int i=0;i<priorities.Length;i++) {
                var level=priorities[i];
                var b=counts[i];
                var n=apps.Count(a=>a.Rule.Level==level);
                bool current=selectedLevel==level;
                string label=Slug(level)+"  "+n;
                b.Background=Paint(current?"#F5EAE2":Bg);
                b.BorderBrush=Paint(current?Accent:Bg);
                b.Content=Label(label+(current?"   ×":""),n>0?Tint(level):Muted);
                b.IsEnabled=current || n>0;
                b.ToolTip=current?T("Показать все приложения","Show all apps"):T("Отфильтровать приложения","Filter apps")+" · "+Slug(level);
                AutomationProperties.SetName(b,label+" · "+b.ToolTip);
            }
            UpdateTabSummary();
        }
    }
}
