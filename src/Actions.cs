using System;
using System.Collections.Generic;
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
        // Only retain a window observation while its exact process is still present.
        // No process or window history is saved to disk by this feature.
        readonly Dictionary<int,Proc> observedWindows=new Dictionary<int,Proc>();
        Proc lastTarget;
        string lastGroup;
        bool lastForced;
        long lastConfirmedUtc;

        Proc Observed(Proc p)
        {
            Proc observed;
            return observedWindows.TryGetValue(p.Pid,out observed) ? observed : null;
        }

        void TrackWindows(Snapshot data)
        {
            if(data.RoomOpen){
                observedWindows.Clear();
                lastTarget=null;
                return;
            }
            var tracked=new Dictionary<int,Proc>();
            foreach(var item in data.Items) {
                if(item.HasWindow) {
                    if(AppCloser.Eligible(item))tracked[item.Pid]=item;
                } else {
                    Proc previous=Observed(item);
                    if(previous!=null && AppCloser.CanEnd(item,previous))tracked[item.Pid]=previous;
                }
            }
            observedWindows.Clear();
            foreach(var kv in tracked)observedWindows.Add(kv.Key,kv.Value);
        }

        bool EndAvailable(Proc p, AppGroup group)
        {
            return AppCloser.CanEnd(p,Observed(p),Advanced && (tab==1 || group.Processes.Count==1));
        }

        bool Busy {get{return scanning || closingApp || readingTabs || optionsOpen;}}
        static string TargetLabel(Proc p){return Clean(Exe(p))+"   ·   PID "+p.Pid;}

        void AppActions(AppGroup group)
        {
            var targets=group.Processes.Where(p=>AppCloser.CanManage(p) || EndAvailable(p,group)).ToList();
            if(targets.Count==0) {
                ExplainBlock(group);
                return;
            }
            var controls=new WrapPanel();
            if(targets.Count>1) {
                DetailText(T("Выберите PID в разделе «Процессы». В группе могут быть разные приложения.","Choose a PID under Processes. A group may contain several independent apps."),12);
            } else if(targets[0].WindowCount>1) {
                DetailText(T("У этого процесса несколько окон. Закройте нужное окно вручную.","This process has multiple windows. Close the intended window manually."),12);
            } else if(!EndAvailable(targets[0],group)) {
                DetailText(T("Это окно нельзя закрыть отсюда. Используйте меню программы.","This window cannot be closed here. Use the app’s own menu."),12);
            } else {
                Proc target=targets[0];
                DetailText(TargetLabel(target),13,Ink,true,12);
                if(AppCloser.Eligible(target)){
                    var close=Btn(T("Закрыть окно","Close window"),Ink,White);
                    close.ToolTip=TargetLabel(target);
                    close.IsEnabled=!Busy;
                    close.Click+=async(s,e)=>await ConfirmAction(group,target,false);
                    close.Padding=new Thickness(9,6,9,6);close.MinHeight=31;
                    Add(controls,Gap(close,0,0,7,4));
                }else if(Observed(target)==null) {
                    DetailText(T("У процесса нет окна. Его завершение может прервать работу других программ. Процесс может запуститься снова.",
                        "This process has no window. Ending it may interrupt other apps or trigger a restart."),13,Tint(Level.Review),true);
                }else {
                    DetailText(T("Процесс всё ещё работает в фоне. Сначала попробуйте выйти через значок в трее.",
                        "The selected process is still running in the background. Try quitting from the tray icon first."),13,Tint(Level.Review),true);
                }
                var end=Btn(T("Завершить процесс","End process"),White,Tint(Level.Close));
                end.BorderBrush=Paint(Line);
                end.ToolTip=TargetLabel(target)+"\n"+T("Запрос получит только выбранный PID.","Only the selected PID will receive the request.");
                end.IsEnabled=!Busy;
                end.Click+=async(s,e)=>await ConfirmAction(group,target,true);
                end.Padding=new Thickness(9,6,9,6);end.MinHeight=31;
                Add(controls,Gap(end,0,0,7,4));
            }
            var settings=Btn(T("Приложения Windows","Installed apps")+"  ↗","#F8F7F2",Accent);
            settings.ToolTip=T("Открыть параметры Windows для ручного удаления программы.","Open Windows Settings to uninstall an app yourself.");
            settings.Padding=new Thickness(5,6,5,6);settings.MinHeight=31;
            settings.Click+=(s,e)=>{
                try {Process.Start(new ProcessStartInfo("ms-settings:appsfeatures"){UseShellExecute=true});}
                catch(Exception){MessageBox.Show(this,T("Операция не удалась.","Operation failed."),"RiverCheck");}
            };
            Add(controls,settings);Add(details,Gap(controls,0,9));
        }

        static string ActionWarning(Proc target, string groupKey, bool force)
        {
            string instruction=force
                ? T("Процесс будет принудительно остановлен. Несохранённые данные могут потеряться, а звонки и задачи — прерваться. Другие процессы могут продолжить работу. Сначала попробуйте выйти через меню приложения.",
                    "This will force the selected process to stop. Unsaved work may be lost and active calls or tasks may be interrupted. Other processes may keep running. Try quitting from the app’s menu first.")
                : T("Сначала сохраните работу. RiverCheck попросит окно закрыться. Приложение может остаться в трее.",
                    "Save your work first. RiverCheck will ask this window to close. The app may stay in the system tray.");
            if(force && groupKey=="app:chatgpt / codex")
                instruction+="\n\n"+T("Текущая сессия ChatGPT или Codex может прерваться.","This can interrupt your current ChatGPT or Codex session.");
            return TargetLabel(target)+"\n"+Clean(target.Path)+"\n\n"+instruction;
        }

        string Unconfirmed {get{return T("Завершение процесса не подтверждено. Обновите список.","Could not confirm that the process ended. Refresh the list.");}}

        // A group can contain other apps or a new instance. Report these separately.
        void ShowTargetStatus()
        {
            if(lastTarget==null || snap==null || snap.RoomOpen)return;
            Proc current=snap.Items.FirstOrDefault(p=>p.Pid==lastTarget.Pid);
            var family=apps.Where(a=>a.Key==lastGroup).SelectMany(a=>a.Processes).ToList();
            var state=AppCloser.Remaining(lastTarget,snap.Items.Where(p=>AppCloser.SameInstance(lastTarget,p)));
            string message;
            if(current!=null && state==RemainingState.Exited)
                message=Unconfirmed;
            else if(state==RemainingState.Exited){
                message=lastForced?T("Процесс завершён","Process ended")+".":T("Выбранный процесс завершил работу.","The selected process has exited.");
                if(lastConfirmedUtc>0 && family.Any(p=>p.Started>=lastConfirmedUtc && p.HasWindow &&
                     String.Equals(p.Path,lastTarget.Path,StringComparison.OrdinalIgnoreCase)))
                    message+=" "+T("Запущен новый экземпляр. Проверьте новую запись.","A new instance is running. Check the new entry.");
            }else if(state==RemainingState.Unknown)
                message=T("Не удалось проверить окна. Обновите список.","Could not verify open windows. Refresh the list.");
            else if(state==RemainingState.Background)
                message=T("Приложение всё ещё работает в фоне.","The app is still running in the background.");
            else if(!lastForced && state==RemainingState.SameWindow)
                message=T("Окно открыто. Сохраните работу или закройте его вручную.","Window still open. Save your work or close it manually.");
            else message=T("Выбранный процесс всё ещё работает.","The selected process is still running.");
            int others=family.Count(p=>!AppCloser.SameInstance(lastTarget,p));
            if(others>0)message+=" "+String.Format(T("Других процессов в группе — {0}.","Other processes in this group: {0}."),others);
            status.Text=TargetLabel(lastTarget)+"  ·  "+message+"  "+warning;
            if(current!=null || others>0)status.Foreground=Paint(Tint(Level.Review));
            if(current==null && others==0)lastTarget=null;
        }

        async Task ConfirmAction(AppGroup group, Proc target, bool force)
        {
            if(Busy || snap==null || snap.RoomOpen || !IsVisible || !snap.Items.Contains(target) ||
                !group.Processes.Contains(target) || !(force ? EndAvailable(target,group) : AppCloser.Eligible(target)))return;
            Proc observed=Observed(target);
            bool background=force && !AppCloser.CanEnd(target,observed);
            closingApp=true;
            refresh.IsEnabled=false;
            try {
                string title=force?T("Завершить процесс сейчас?","End this process now?"):T("Закрыть это окно?","Close this window?");
                if(MessageBox.Show(this,ActionWarning(target,group.Key,force),title,MessageBoxButton.YesNo,
                    force?MessageBoxImage.Warning:MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
                if(!IsVisible || scanning || snap.RoomOpen || !snap.Items.Contains(target) ||
                    (background && !EndAvailable(target,group)))return;
                lastTarget=null;
                lastConfirmedUtc=DateTime.UtcNow.Ticks;
                RenderDetail(true);
                stamp.Text=T("Проверяю…","Checking…");
                var result=await Task.Run(()=>background?AppCloser.EndBackground(target):
                    force?AppCloser.EndProcess(target,observed):AppCloser.Request(target));
                if(!IsVisible)return;
                if(result==CloseResult.Sent || result==CloseResult.Ended || result==CloseResult.Pending) {
                    int kind=force?(result==CloseResult.Ended?4:5):3;
                    changes.Insert(0,new Change{App=Apps.Single(target),Kind=kind,At=DateTime.Now});
                    status.Text=force?T("Проверяю…","Checking…"):
                        T("Отправлен запрос на закрытие. Проверьте, нужно ли сохранить данные.","Window close requested. Check for a save prompt.");
                    await Task.Delay(force?650:1100);
                    if(!IsVisible)return;
                }
                var after=await Task.Run(()=>ManagementScan.Take());
                if(!IsVisible)return;
                if(result!=CloseResult.Failed && result!=CloseResult.Blocked) {
                    lastTarget=target;lastGroup=group.Key;lastForced=force && result!=CloseResult.Gone;
                }
                Present(after);
                if(after.RoomOpen || (result!=CloseResult.Blocked && result!=CloseResult.Failed))return;
                string update;
                if(force)update=result==CloseResult.Failed?Unconfirmed:
                    T("Этот процесс нельзя завершить отсюда. Обновите список или используйте меню приложения.",
                      "This process cannot be ended here. Refresh the list or use the app’s menu.");
                else update=result==CloseResult.Blocked?
                    T("Это окно нельзя закрыть отсюда. Используйте меню программы.","This window cannot be closed here. Use the app’s own menu."):
                    T("Не удалось закрыть окно. Используйте меню программы.","Close request failed. Use the app’s own menu.");
                status.Text=TargetLabel(target)+"  ·  "+update+"  "+warning;
            } catch(Exception) {
                status.Text=(force?Unconfirmed:T("Операция не удалась.","Operation failed."))+" "+warning;
            } finally {
                closingApp=false;refresh.IsEnabled=true;
                if(IsVisible){RenderDetail(true);if(snap!=null)stamp.Text=T("Снимок в ","Snapshot at ")+snap.At.ToString("HH:mm:ss");}
            }
        }
    }
}
