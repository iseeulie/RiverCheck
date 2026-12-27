using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace RiverCheck
{
    public sealed partial class MainWindow
    {
        bool closingApp;

        void AppActions(AppGroup group)
        {
            var targets=group.Processes.Where(AppCloser.CanManage).ToList();
            if(targets.Count==0)return;
            var controls=new WrapPanel();
            if(targets.Count>1) {
                DetailText(T("Откройте «Процессы» и выберите одну программу, чтобы закрыть её окно.","Select one process under Processes to close its window."),12);
            } else if(targets[0].WindowCount>1) {
                DetailText(T("У этого процесса несколько окон. Закройте нужное окно вручную.","This process has multiple windows. Close the intended window manually."),12);
            } else if(!AppCloser.Eligible(targets[0])) {
                DetailText(T("Это окно нельзя закрыть отсюда. Используйте меню программы.","This window cannot be closed here. Use the app’s own menu."),12);
            } else {
                Proc target=targets[0];
                var close=Btn(T("Закрыть окно","Close window"),Ink,White);
                close.ToolTip=Exe(target)+" · PID "+target.Pid;
                close.IsEnabled=!scanning && !closingApp && !readingTabs;
                close.Click+=async(s,e)=>await ConfirmClose(group,target);
                close.Padding=new Thickness(10,6,10,6);close.MinHeight=31;
                Add(controls,Gap(close,0,0,7,4));
            }
            var settings=Btn(T("Приложения Windows","Installed apps")+"  ↗","#F8F7F2",Accent);
            settings.ToolTip=T("Открыть параметры Windows для ручного удаления программы.","Open Windows Settings to uninstall an app yourself.");
            settings.Padding=new Thickness(5,6,5,6);settings.MinHeight=31;
            settings.Click+=(s,e)=>{
                try {Process.Start(new ProcessStartInfo("ms-settings:appsfeatures"){UseShellExecute=true});}
                catch(Exception){MessageBox.Show(this,T("Операция не удалась.","Operation failed."),"RiverCheck");}
            };
            Add(controls,settings);Add(details,Gap(controls,0,12));
        }

        async Task ConfirmClose(AppGroup group, Proc target)
        {
            if(scanning || closingApp || readingTabs || optionsOpen || snap==null || snap.RoomOpen ||
                !snap.Items.Contains(target) || !AppCloser.Eligible(target))return;
            closingApp=true;
            refresh.IsEnabled=false;
            try {
                string instruction=T("Сначала сохраните работу. RiverCheck попросит окно закрыться. Приложение может остаться в трее.",
                    "Save your work first. RiverCheck will ask this window to close. The app may stay in the system tray.");
                string label=Clean(Exe(target))+"   ·   PID "+target.Pid+"\n"+Clean(target.Path);
                if(MessageBox.Show(this,label+"\n\n"+instruction,T("Закрыть это окно?","Close this window?"),
                    MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
                if(!IsVisible || scanning || snap.RoomOpen || !snap.Items.Contains(target))return;
                RenderDetail(true);
                stamp.Text=T("Проверяю…","Checking…");
                var result=await Task.Run(()=>AppCloser.Request(target));
                if(!IsVisible)return;
                if(result==CloseResult.Sent){
                    changes.Insert(0,new Change{App=group,Kind=3,At=DateTime.Now});
                    status.Text=T("Отправлен запрос на закрытие. Проверьте, нужно ли сохранить данные.","Window close requested. Check for a save prompt.");
                    await Task.Delay(1100);
                    if(!IsVisible)return;
                }
                var after=await Task.Run(()=>Engine.Scan());
                if(!IsVisible)return;
                Present(after);
                if(after.RoomOpen)return;
                var related=apps.Where(g=>g.Key==group.Key).SelectMany(g=>g.Processes)
                    .Union(after.Items.Where(p=>Key(p)==Key(target) ||
                        (p.Owned && String.Equals(p.Path,target.Path,StringComparison.OrdinalIgnoreCase))));
                var remaining=AppCloser.Remaining(target,related);
                string update;
                if(result==CloseResult.Blocked)update=T("Это окно нельзя закрыть отсюда. Используйте меню программы.","This window cannot be closed here. Use the app’s own menu.");
                else if(result==CloseResult.Failed)update=T("Не удалось закрыть окно. Используйте меню программы.","Close request failed. Use the app’s own menu.");
                else if(remaining==RemainingState.Unknown)update=T("Не удалось проверить окна. Обновите список.","Could not verify open windows. Refresh the list.");
                else if(remaining==RemainingState.SameWindow)update=T("Окно открыто. Сохраните работу или закройте его вручную.","Window still open. Save your work or close it manually.");
                else if(remaining==RemainingState.OtherWindow)update=T("У приложения осталось открытое окно.","The app still has an open window.");
                else if(remaining==RemainingState.Background)update=T("Приложение всё ещё работает в фоне.","The app is still running in the background.");
                else if(result==CloseResult.Gone)update=T("Выбранный процесс больше не работает.","The selected process is no longer running.");
                else update=T("Закрытие подтверждено.","Closed and checked.");
                status.Text=Clean(Exe(target))+"  ·  "+update+"  "+warning;
            } catch(Exception) {
                status.Text=T("Операция не удалась.","Operation failed.")+" "+warning;
            } finally {
                closingApp=false;refresh.IsEnabled=true;
                if(IsVisible){RenderDetail(true);if(snap!=null)stamp.Text=T("Снимок в ","Snapshot at ")+snap.At.ToString("HH:mm:ss");}
            }
        }
    }
}
