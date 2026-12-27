using System;
using System.Collections.Generic;
using System.Linq;

namespace RiverCheck
{
    public partial class Snapshot
    {
        // Null means that service membership could not be verified.
        public List<ServiceTarget> Services;
    }

    internal static class ManagementScan
    {
        internal static Snapshot Take()
        {
            var result = Engine.Scan();
            if (result.RoomOpen) return result;
            try { result.Services = ServiceControl.Scan(result.Items); }
            catch (Exception) { result.Services = null; }
            if (Engine.ClientStarted()) {
                result.RoomOpen = true;
                result.Services = null;
            }
            Attach(result);
            return result;
        }

        internal static void Attach(Snapshot result)
        {
            var hosted = result.Services == null ? null :
                new HashSet<int>(result.Services.Where(s => s.Pid > 0).Select(s => s.Pid));
            foreach (var p in result.Items) {
                p.ServiceHost = hosted != null && hosted.Contains(p.Pid);
                p.ServiceListUnavailable = hosted == null;
            }
        }
    }
}
