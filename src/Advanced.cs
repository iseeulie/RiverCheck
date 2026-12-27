using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace RiverCheck
{
    public sealed partial class MainWindow
    {
        // Deliberately session-only. No service or VPN names are added to reports.
        List<VpnTarget> vpnItems;
        DateTime vpnAt;
        string serviceNotice, vpnNotice;
        bool Advanced { get { return advanced.IsChecked==true && snap!=null && !snap.RoomOpen; } }
        static string ServicesLabel { get { return T("Службы","Services"); } }
        static string CheckVpn { get { return T("Проверить VPN","Check VPN"); } }

        void ResetAdvanced()
        {
            advanced.IsChecked=false;
            vpnItems=null; vpnAt=default(DateTime);
            serviceNotice=vpnNotice=null;
            if(tab>=4) { tab=0;detailKey="";search.Clear(); }
        }

        Button ManagementButton(string label, bool warn=false)
        {
            var b=Btn(label,White,warn?Tint(Level.Close):Ink);
            b.BorderBrush=Paint(Line);
            b.Padding=new Thickness(10,6,10,6);b.MinHeight=32;b.IsEnabled=!Busy;
            Add(details,Gap(b,0,10));
            return b;
        }

        void ExplainBlock(AppGroup group)
        {
            var p=group.Processes.FirstOrDefault();
            var reason=p==null?ProcessBlock.Identity:AppCloser.Reason(p,Observed(p),Advanced);
            if(group.Processes.Count>1 && !group.Processes.All(Rules.IsVpn)){
                DetailText(T("Выберите PID в разделе «Процессы». В группе могут быть разные приложения.",
                    "Choose a PID under Processes. A group may contain several independent apps."),13,Ink);
                return;
            }
            string note;
            switch(reason){
                case ProcessBlock.Sandbox:
                    note=T("Песочница Codex изолирует задачи. RiverCheck защищает эту службу от остановки.",
                        "Codex Sandbox isolates tasks. RiverCheck protects this service from shutdown.");break;
                case ProcessBlock.Vpn:
                    note=T("Завершение процесса VPN может нарушить связь. Для проверки подключения откройте «VPN» в расширенном режиме.",
                        "Ending a VPN process can disrupt your connection. Open VPN in Advanced mode to check the connection.");break;
                case ProcessBlock.Service:
                    note=T("Процесс обслуживает службы Windows. Проверьте их в разделе «Службы» в расширенном режиме.",
                        "This process hosts Windows services. Review them under Services in Advanced mode.");break;
                case ProcessBlock.Windows:
                    note=T("Процессы Windows защищены от завершения.","Windows processes are protected.");break;
                case ProcessBlock.Protected:
                    note=T("Процесс защищён, запущен с повышенными правами или не прошёл проверку безопасности.",
                        "This process is protected, elevated or failed a safety check.");break;
                case ProcessBlock.OtherUser:
                    note=T("Не удалось подтвердить, что процесс принадлежит вам.","Could not verify that you own this process.");break;
                case ProcessBlock.Identity:
                    note=T("Не удалось проверить путь или время запуска процесса.","Could not verify the process path or start time.");break;
                case ProcessBlock.ServiceList:
                    note=T("Не удалось проверить, связан ли процесс со службой. Обновите список.",
                        "Could not check whether this process hosts a service. Refresh the list.");break;
                case ProcessBlock.Exiting:
                    note=T("Процесс уже завершается. Обновите список.","This process is exiting. Refresh the list.");break;
                case ProcessBlock.Background:
                    note=T("Чтобы завершить фоновый процесс, включите расширенный режим и выберите PID в разделе «Процессы».",
                        "To end a background process, turn on Advanced mode and select its PID under Processes.");break;
                default:
                    note=T("Это окно нельзя закрыть отсюда. Используйте меню программы.",
                        "This window cannot be closed here. Use the app’s own menu.");break;
            }
            DetailText(note,13,Ink,true,12);
            if(!Advanced)return;
            if(reason==ProcessBlock.Vpn)ManagementButton("VPN  →").Click+=(s,e)=>Navigate(5,null,true);
            if(reason==ProcessBlock.Service)ManagementButton(ServicesLabel+"  →").Click+=(s,e)=>{
                Navigate(4,null,true);search.Text=p.Pid.ToString();
            };
        }

        static string ServiceLabel(ServiceState state)
        {
            switch(state){
                case ServiceState.Ready: return T("Доступно","Available");
                case ServiceState.Shared: return T("Общий PID","Shared PID");
                case ServiceState.Dependent: return T("Зависимости","In use");
                case ServiceState.Denied: return T("Нет прав","No access");
                case ServiceState.Vpn: return "VPN";
                case ServiceState.Protected: return T("Защищено","Protected");
                case ServiceState.Unsupported: return T("Вручную","Manual");
                case ServiceState.Pending: return T("Ожидание","Pending");
                case ServiceState.Stopped: return T("Остановлена","Stopped");
                case ServiceState.Changed: return T("Изменено","Changed");
                case ServiceState.Failed: return T("Ошибка","Failed");
                default: return T("Неизвестно","Unknown");
            }
        }

        static string ServiceReason(ServiceState state)
        {
            switch(state){
                case ServiceState.Ready: return T("Остановка может прервать работу приложений. Windows может запустить службу снова. Тип запуска сохранится.",
                    "Stopping this service may interrupt apps. Windows may restart it. Its startup type will stay the same.");
                case ServiceState.Shared: return T("Один процесс обслуживает несколько служб. Остановка здесь недоступна.",
                    "Several services share a process. RiverCheck leaves them running.");
                case ServiceState.Dependent: return T("От этой службы зависят другие работающие службы.",
                    "Other running services depend on this one.");
                case ServiceState.Denied: return T("Windows ограничила доступ. RiverCheck не запрашивает права администратора.",
                    "Windows restricted access. RiverCheck does not request administrator rights.");
                case ServiceState.Vpn: return T("Для отключения используйте раздел «VPN» или меню VPN-клиента.",
                    "Use the VPN tab or your VPN app to disconnect.");
                case ServiceState.Protected: return T("RiverCheck защищает системные службы, средства безопасности и службы изоляции.",
                    "RiverCheck protects system, security and sandbox services.");
                case ServiceState.Unsupported: return T("Остановка доступна только для проверенных служб из списка поддерживаемых программ.",
                    "Only verified services on the supported list can be stopped here.");
                case ServiceState.Changed: return T("Служба изменилась. Проверьте новую запись.","The service changed. Review the new entry.");
                case ServiceState.Stopped: return T("Служба остановлена.","Service stopped.");
                default: return T("Остановка не подтверждена. Обновите список.","Stop not confirmed. Refresh the list.");
            }
        }

        static string VpnLabel(VpnState state)
        {
            switch(state){
                case VpnState.Connected: return T("Подключено","Connected");
                case VpnState.Disconnected: return T("Отключено","Disconnected");
                case VpnState.Unsupported: return T("Вручную","Manual");
                case VpnState.Pending: return T("Ожидание","Pending");
                case VpnState.Changed: return T("Изменено","Changed");
                case VpnState.Denied: return T("Нет прав","No access");
                case VpnState.Failed: return T("Ошибка","Failed");
                case VpnState.Blocked: return T("Недоступно","Unavailable");
                default: return T("Неизвестно","Unknown");
            }
        }

        static string VpnWarning {get{return T("Ваш внешний IP-адрес может измениться. Звонки и сеансы могут прерваться. Блокировка трафика без VPN может отключить интернет.",
            "Your public IP address may change. Calls and sessions may drop. A VPN kill switch may block internet access.");}}

        IEnumerable<Row> AdvancedRows()
        {
            if(!Advanced)yield break;
            if(tab==4 && snap.Services!=null){
                var items=snap.Items.ToLookup(p=>p.Pid);
                foreach(var s in snap.Services.OrderBy(x=>x.State==ServiceState.Ready?0:x.State==ServiceState.Vpn?1:2)
                    .ThenBy(x=>x.DisplayName,StringComparer.CurrentCultureIgnoreCase)){
                    string key="service/"+s.Name+"/"+s.Pid;
                    var group=new AppGroup{Key=key,Name=Clean(String.IsNullOrEmpty(s.DisplayName)?s.Name:s.DisplayName),
                        Rule=new Rule{Level=s.State==ServiceState.Ready?Level.Review:Level.Other,Title=ServiceLabel(s.State)}};
                    group.Processes.AddRange(items[s.Pid]);
                    yield return new Row{Id=key,Group=group,Service=s};
                }
            }
            if(tab==5 && vpnItems!=null){
                int index=0;
                foreach(var v in vpnItems){
                    string key="vpn/"+v.Provider+"/"+v.Name+"/"+index++;
                    bool expired=v.State==VpnState.Connected && !VpnControl.Fresh(v);
                    var group=new AppGroup{Key=key,Name=Clean(v.Name),Rule=new Rule{
                        Title=expired?T("Проверить снова","Recheck"):VpnLabel(v.State),
                        Level=expired?Level.Review:v.State==VpnState.Connected?Level.Info:Level.Other}};
                    yield return new Row{Id=key,Group=group,Vpn=v};
                }
            }
        }

        string EmptyAdvanced()
        {
            if(tab==4)return snap.Services==null?T("Не удалось получить список служб.","Could not read the service list."):
                T("Нет запущенных служб.","No running services found.");
            return vpnItems==null?T("Нажмите «Проверить VPN» справа.","Select Check VPN on the right."):
                T("Поддерживаемых подключений не найдено. Проверьте VPN-клиент.","No supported connections found. Check your VPN app.");
        }

        void AdvancedDetails(Row row)
        {
            if(!Advanced)return;
            if(tab==4){
                if(!String.IsNullOrEmpty(serviceNotice)){DetailText(serviceNotice,13,Ink,true,0);Separator();}
                if(row==null){Add(details,Serif(ServicesLabel,21));DetailText(ServiceReason(ServiceState.Unsupported));return;}
                var svc=row.Service;
                Add(details,Serif(row.Group.Name,21));
                DetailText(Clean(svc.Name)+"   ·   PID "+svc.Pid,12);
                DetailText(ServiceLabel(svc.State),13,Tint(row.Group.Rule.Level),true,14);
                DetailText(svc.State==ServiceState.Unknown || svc.State==ServiceState.Pending?
                    T("Не удалось подтвердить результат. Повторите проверку.","Could not confirm the result. Check again."):
                    ServiceReason(svc.State),14,Ink);
                if(svc.State==ServiceState.Ready)ManagementButton(T("Остановить службу","Stop service"),true).Click+=async(s,e)=>await Manage(svc,null);
                if(svc.State==ServiceState.Vpn)ManagementButton("VPN  →").Click+=(s,e)=>Navigate(5,null,true);
                if(!String.IsNullOrEmpty(svc.Path))DetailText(Clean(svc.Path),12);
                return;
            }
            Add(details,Serif("VPN",21));
            DetailText(T("Ручная проверка подключений Windows и Mullvad. Другие VPN проверяйте в их приложениях.",
                "Check Windows and Mullvad connections on demand. Check other VPNs in their own apps."));
            ManagementButton(CheckVpn).Click+=async(s,e)=>await Manage(null,null);
            if(vpnAt!=default(DateTime))DetailText(T("Снимок в ","Snapshot at ")+vpnAt.ToString("HH:mm:ss"),12);
            if(!String.IsNullOrEmpty(vpnNotice))DetailText(vpnNotice,13,Ink,true);
            if(row==null)return;
            Separator();
            var v=row.Vpn;
            Add(details,Serif(row.Group.Name,20));
            DetailText(row.Group.Rule.Title,13,Tint(row.Group.Rule.Level),true);
            if(VpnControl.Fresh(v)){
                DetailText(VpnWarning,14,Ink);
                ManagementButton(T("Отключить VPN","Disconnect"),true).Click+=async(s,e)=>await Manage(null,v);
            } else if(v.State==VpnState.Connected)
                DetailText(T("Снимок устарел. Проверьте VPN ещё раз.","Snapshot expired. Check VPN again."));
            else if(v.State!=VpnState.Disconnected)
                DetailText(T("Проверьте подключение и при необходимости отключите его в VPN-клиенте.",
                    "Check the connection in your VPN app and disconnect there if needed."));
        }
    }
}
