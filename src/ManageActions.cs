using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace RiverCheck
{
    public sealed partial class MainWindow
    {
        static string VpnPrompt(VpnTarget v)
        {
            return Clean(v.Name)+"   ·   "+v.Provider+"\n\n"+VpnWarning+
                (v.Provider=="Mullvad"?"\n\n"+T("Отключение Mullvad может затронуть всех пользователей компьютера.",
                    "Disconnecting Mullvad may affect everyone on this PC."):"");
        }

        bool CurrentSelection(ServiceTarget service,VpnTarget vpn)
        {
            if(!Advanced || !IsVisible || scanning || readingTabs || optionsOpen)return false;
            if(service!=null)return tab==4 && snap.Services!=null && snap.Services.Contains(service) && service.State==ServiceState.Ready;
            return tab==5 && (vpn==null || (vpnItems!=null && vpnItems.Contains(vpn) && VpnControl.Fresh(vpn)));
        }

        // No mutation on a plain VPN refresh. Actions are bound to one confirmed
        // record, and each backend revalidates its OS identity before the request.
        async Task Manage(ServiceTarget service, VpnTarget vpn)
        {
            if(Busy || !CurrentSelection(service,vpn)){
                if(!Busy && Advanced)RenderDetail(true);
                return;
            }
            closingApp=true;refresh.IsEnabled=false;
            try{
                if(service!=null || vpn!=null){
                    string title=service!=null?T("Остановить службу?","Stop this service?"):T("Отключить VPN?","Disconnect this VPN?");
                    string body=service!=null?Clean(service.DisplayName)+"   ·   "+Clean(service.Name)+"   ·   PID "+service.Pid+
                        "\n"+Clean(service.Path)+"\n\n"+ServiceReason(ServiceState.Ready):VpnPrompt(vpn);
                    if(MessageBox.Show(this,body,title,MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
                }
                if(!CurrentSelection(service,vpn))return;
                lastTarget=null;
                stamp.Text=T("Проверяю…","Checking…");
                RenderDetail(true);
                if(service!=null){
                    serviceNotice=null;
                    var result=await Task.Run(()=>ServiceControl.Stop(service));
                    if(!IsVisible)return;
                    var after=await Task.Run(()=>ManagementScan.Take());
                    if(!IsVisible)return;
                    if(result==ServiceState.Stopped && after.Services!=null &&
                        after.Services.Any(s=>String.Equals(s.Name,service.Name,StringComparison.OrdinalIgnoreCase)))
                        result=ServiceState.Changed;
                    serviceNotice=Clean(service.Name)+"   ·   "+ServiceReason(result);
                    Present(after);
                }else{
                    vpnNotice=null;
                    if(vpn!=null){
                        var result=await Task.Run(()=>VpnControl.Disconnect(vpn));
                        if(!IsVisible)return;
                        vpnNotice=Clean(vpn.Name)+"   ·   "+(result==VpnState.Disconnected?
                            VpnLabel(result):T("Отключение не подтверждено. Проверьте состояние в VPN-клиенте.",
                                "Disconnect not confirmed. Check your VPN app."));
                    }
                    var current=await Task.Run(()=>VpnControl.Scan());
                    if(!IsVisible)return;
                    var after=await Task.Run(()=>ManagementScan.Take());
                    if(!IsVisible)return;
                    vpnItems=current;vpnAt=DateTime.Now;
                    if(vpn!=null && current.Any(v=>v.Name==vpn.Name && v.Provider==vpn.Provider && v.State==VpnState.Connected))
                        vpnNotice=Clean(vpn.Name)+"   ·   "+VpnLabel(VpnState.Connected);
                    Present(after);
                }
            }catch(Exception){
                string message=T("Не удалось подтвердить результат. Повторите проверку.","Could not confirm the result. Check again.");
                if(service!=null)serviceNotice=message;
                else{vpnItems=null;vpnAt=default(DateTime);vpnNotice=message;}
                status.Text=message+" "+warning;
            }finally{
                closingApp=false;refresh.IsEnabled=true;
                if(IsVisible){
                    Render(true);
                    stamp.Text=T("Снимок в ","Snapshot at ")+snap.At.ToString("HH:mm:ss");
                }
            }
        }
    }
}
