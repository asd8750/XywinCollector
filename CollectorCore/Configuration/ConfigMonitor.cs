using System;

using AlgerSoftwareDesigns.AlgerLib;

namespace CollectorCore
{

    public class ConfigMonitor
    {
        //  Monitor Identification
        //
        public string Name = string.Empty; // Monitor name
        public string Description = string.Empty; // Monitor description text

        //
        //  Default query configuration
        //
        public string DefProviderName = ""; // Default provider name 
        public bool DefQueryEnabled = true; // If true, query will be scheduled for execution
        public int DefQueryOrder = 0; // Default order grouping for this query

        public TableDefPersistScope DefQueryScope = TableDefPersistScope.Site;

        public TaskPhase DefQueryPhase = TaskPhase.CollectObservations;

        public string PathStandardQueries = "";

        //  Administrator information
        //
        public string AdminEmailAddress = String.Empty; // Email address of administrator
        public string SmtpIPAddress = string.Empty; // IP Address of SMTP email forwarder

        //
        //  Repository connection information
        //
        public struct RepositorySettings
        {
            public string ProviderName; // Name of the repository database interface abstraction class
            public string InstanceName; // Instance name of the repository
            public int PortNumber; // Optional TCP/IP port number
            public string DatabaseName; // Instance repository database name
            public int ConnectTimeout; // Standard repository connection timeout in seconds
            public string ConnectionString; // Completed connection string
        }

        public RepositorySettings RepoSettings = new RepositorySettings(){ ConnectTimeout = 180, PortNumber = 0 };


        //  Scheduler timer settings
        //
        public int TimerDelay = 300; // Delay in ms before first timer firing
        public int TimerRepeat = 1000; // Delay in ms between timer firings 
        public int MaxSchedulerThreads = 2; // Maximum number of task scheduler threads

        public int SqlCommandTimeout = 300; // Default SQL command timeout in seconds

        //  Standard queue names
        //
        public TQueueControllerSettings DefQCSettings = null;

        //  Memory management settings
        //
        public int MaxMemoryLimitMB = 1500; // Memory allocation limit (MB) where throttling starts

        public Int64 MaxMemoryLimit
        {
            get { return ((Int64) MaxMemoryLimitMB) * (1024 * 1024); } // Memory allocation limit (bytes) where throttling starts
        }

        //  Connection settings
        //
        public int MaxOpenAttempts = 3; // Maximum number of attempts to open a connection to a target

        public ConfigMonitor(MonitorControl mc) { }
    }
}
