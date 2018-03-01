using System;
using System.Collections.Generic;

namespace CollectorCore
{
    public class ConfigTask
    {
        public string Name { get; set; }
        public int Index { get; set; }

        public List<string> QueryList { get; set; } // Name of the QueryGroup
        public string InfoListName { get; set; }

        public string RequestPathName { get; set; } // Name of the defined TaskRequestPath to be used to direct this tasks requests

        public bool Enabled { get; set; }
        public int DebugLevel { get; set; }

        //public TQueueControllerBase WorkQueueCtl { get; set; }
        public List<ConfigTaskWork> TaskWorkList = new List<ConfigTaskWork>();
    }

    public class ConfigTaskWork
    {
        public string Name;
        public bool Enabled = true;
        public string InfoListName;
        public string RequestPathName;
        public List<TaskPhase> Phases;
        public List<string> QueryList = new List<string>();
        public TaskSchedule Schedule = new TaskSchedule();
        //public TQueueControllerBase WorkQueueCtl;
        public List<ConfigTaskWorkStep> Steps = new List<ConfigTaskWorkStep>(); 
    }

    public class ConfigTaskWorkStep
    {
        public int Order;
        public List<string> QueryList = new List<string>(); 
    }

}
