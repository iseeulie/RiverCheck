using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace RiverCheck
{
    public sealed partial class MainWindow
    {
        void ShowTitles(TabSnapshot data)
        {
            imported=null;browser=data;browserAt=DateTime.UtcNow;browserRows.Clear();int id=0;
            foreach(var t in data.Items){
                var g=new AppGroup{Name=t.Title,Rule=Policy.Tab(t.Title),Key="tab"+id++};
                var proc=snap.Items.FirstOrDefault(p=>p.Pid==t.Pid);
                if(proc!=null)g.Processes.Add(proc);
                browserRows.Add(new Row{Id=g.Key,Group=g,Browser=t});
            }
            detailKey="";if(tab==2)search.Clear();
        }

        void TabPrivacy()
        {
            DetailText(T("Приложение проверяет доступные заголовки. Они остаются в памяти и не попадают в отчёт.","Check accessible tab titles here. Titles stay in memory and are omitted from reports."));
            DetailText(T("В списке могут быть приватные окна и пропуски. Для проверки доменов используйте RiverCheck Tabs. Автообновление касается только процессов.","This can include private windows and miss some tabs. For domain matching, use RiverCheck Tabs. Refresh checks processes only."),12);
        }

        void TabFooter()
        {
            Add(details,Serif(T("Вкладки браузеров","Browser tabs"),browser==null?22:18));
            if(browser==null)TabPrivacy();
            else DetailText(browser.Status,12,Muted,false,6);
            var check=Btn(readingTabs?T("Идёт проверка…","Checking…"):browser==null?T("Проверить заголовки","Check tab titles"):T("Проверить заголовки снова","Check titles again"),Ink,White);
            check.IsEnabled=!Busy && snap!=null && !snap.RoomOpen;
            check.Click+=async(s,e)=>await TabsScan();
            Add(details,Gap(check,0,13));
            AddImport();
            if(snap!=null&&snap.RoomOpen)DetailText(T("Сначала закройте игровой клиент.","Close the poker client first."),13,"#8A570B");
            if(browser==null)return;
            var erase=Btn(T("Очистить список","Clear list"),White,Accent);
            erase.IsEnabled=!Busy;
            erase.Click+=(s,e)=>{if(Busy)return;imported=null;browser=null;browserRows.Clear();search.Clear();Render(false);};
            Add(details,Gap(erase,0,7));
            TabPrivacy();
        }

        static string LocationOf(BrowserTab item)
        {
            return item.Browser+"   ·   PID "+item.Pid+"   ·   "+
                String.Format(T("Вкладка {0} в окне {1}","Tab {0} in window {1}"),item.Position,item.WindowNumber);
        }

        bool LiveTab(BrowserTab item)
        {
            return snap!=null && !snap.RoomOpen && imported==null && browser!=null &&
                SnapshotAge(browserAt,DateTime.UtcNow)=="" &&
                BrowserReader.Availability(item,browser.Items)==TabAvailability.Ready &&
                snap.Items.Any(p=>p.Pid==item.Pid && p.Started==item.Started && p.Owned);
        }

        void TabAction(BrowserTab item)
        {
            if(imported!=null || item.Pid<=0 || browser==null){
                DetailText(T("Закрыть вкладку можно только после проверки заголовков. Импортированные сводки не управляют браузером.","Only a live title check can identify a tab to close. Imported summaries cannot control your browser."),12);
                return;
            }
            DetailText(LocationOf(item),12,Muted,true);
            if(LiveTab(item)){
                var close=Btn(T("Закрыть вкладку","Close tab"),Ink,White);
                close.IsEnabled=!Busy;
                close.Click+=async(s,e)=>await ConfirmTab(item);
                Add(details,Gap(close,0,11));
                return;
            }
            string hint;
            switch(BrowserReader.Availability(item,browser.Items)){
                case TabAvailability.Duplicate:
                    hint=T("Здесь можно закрыть только вкладку с уникальным заголовком.","Only a tab with a unique title can be closed here.");break;
                case TabAvailability.Last:
                    hint=T("Это последняя вкладка в окне. Закройте её в браузере.","This is the last tab in the window. Close it in the browser.");break;
                case TabAvailability.Unavailable:
                    hint=T("Браузер не предоставил однозначную кнопку закрытия этой вкладки. При необходимости закройте её вручную.","The browser did not expose a unique close button for this tab. Close it manually if needed.");break;
                default:
                    hint=T("Перед закрытием вкладки проверьте заголовки снова.","Check titles again before closing a tab.");break;
            }
            DetailText(hint,12);
        }

        async Task ConfirmTab(BrowserTab item)
        {
            if(Busy || !IsVisible || tab!=2 || !LiveTab(item)){RenderDetail(false);return;}
            bool confirmed;
            closingApp=true;
            try{
                string prompt=LocationOf(item)+"\n"+item.Title+"\n\n"+
                    T("Сначала сохраните работу. Браузер может запросить подтверждение. Запрос на закрытие получит только эта вкладка.",
                      "Save your work first. The browser may ask for confirmation. Only this tab will receive a close request.");
                confirmed=MessageBox.Show(this,prompt,T("Закрыть эту вкладку браузера?","Close this browser tab?"),
                    MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes;
            }finally{closingApp=false;}
            if(confirmed)await TabsScan(item);
        }

        static string TabResult(BrowserTab item, TabCloseResult result, TabSnapshot after)
        {
            if(result==TabCloseResult.Blocked)
                return T("Вкладка изменилась или кнопка закрытия недоступна. Проверьте вкладку в браузере.","The tab changed or the close button is unavailable. Check it in the browser.");
            if(result==TabCloseResult.Sent){
                switch(BrowserReader.Outcome(item,after)){
                    case TabOutcome.Gone:
                        return T("Выбранной вкладки больше нет в окне браузера.","The selected tab is no longer in the browser window.");
                    case TabOutcome.Present:
                        return T("Вкладка ещё открыта. Проверьте, не ждёт ли браузер подтверждения.","The tab is still open. Check the browser for a prompt.");
                }
            }
            return T("Не удалось проверить вкладку. Перед повторной попыткой проверьте браузер.","Could not verify the tab. Check the browser before trying again.");
        }
    }
}
