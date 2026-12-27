using System;
using System.Collections.Generic;

namespace RiverCheck
{
    public enum Level { Close, Review, Info, Other }
    public class Proc
    {
        public int Pid;
        public int ParentPid;
        public string Name = "", Path = "", Product = "";
        public string Description = "", Company = "", Publisher = "", Signature = "unknown";
        public string[] Modules = new string[0];
        public long Started;
        public bool Owned, Python, HasWindow;
        public bool Restricted, Exiting, ServiceHost, ServiceListUnavailable;
        public IntPtr WindowHandle;
        public uint WindowThread;
        public int WindowCount;
    }
    public class Rule
    {
        public Level Level;
        public string Title = "", Why = "";
    }
    public partial class Snapshot
    {
        public List<Proc> Items = new List<Proc>();
        public bool RoomOpen;
        public int ModulesRead;
        public string Network = "";
        public DateTime At;
    }
}
