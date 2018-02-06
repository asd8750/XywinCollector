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

        public TargetQueryPersistScope DefQueryScope = TargetQueryPersistScope.Site;
        public TaskPhase DefQueryPhase = TaskPhase.CollectObservations;
        public string DefQueryTablePrefix = "";
        public string DefQueryTableList = "";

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

        public RepositorySettings RepoSettings = new RepositorySettings(){ConnectTimeout = 180, PortNumber = 0};
        
        //public ALCredential RepoCredentials = new ALCredential(ALCredentialType.ADPassThrough); // Default to AD pass through
        //public int RepoCommandTimeout = 180; // Standard repository command timeout in seconds

        //public int DefMaxRequeue = 0;  // Default maximum number of requeues for a normal queue is zero
        public int DefMaxRequeue_Repository = 1;  // Max number of times a repository request is requeued

        //  Scheduler timer settings
        //
        public int TimerDelay = 300; // Delay in ms before first timer firing
        public int TimerRepeat = 1000; // Delay in ms between timer firings 
        public int MaxSchedulerThreads = 2; // Maximum number of task scheduler threads

        public int SqlCommandTimeout = 300; // Default SQL command timeout in seconds

        //  Standard queue names
        //
        public readonly string QueueNameStandard = "[-Standard-]";
        public readonly string QueueNameDefault = "[Default]";
        public readonly string QueueNamePersist = "[Persist]";
        public readonly string QueueNameCompletion = "[Completion]";

        //  Default queue threading configuration
        //
        //public int DefQueueThreads = 1; // Maximum number of queue worker threads
        //public int DefQueueIdleSeconds = 30; // Maximum number of thread idle seconds before thread termination is requested
        //public int DefQueueStartDelay = 5; // Number of seconds to wait between new thread creations
        //public int DefQueueSlowThreads = 0; // Number of threads that will handle slow queries
        //public int DefQueueMaxRequeue = 0; // Number of times a request can be requeued

        //public bool DefQueueFastFirst = true; // Task dequeue order: true-dequeue from fast queue first
        //public bool DefQueueThrottle = false; // If true, queued work will be delayed until memory is available

        public int DefQueueThreads_Completion = 1; // Number of threads handling the request finalization step
        public struct QueueSettings
        {
            public int MaxWorkers;  // Maximum number of worker threads
            public int MaxIdleTime; // Max worker idle time (sec) before stopping the worker thread
            public int NextStartDelay;  // Number of seconds to wait before starting another worker thread
            public int SlowThreads; // Number of threads allowed to run slow requests
            public bool FastFirst;  // Task dequeue direction 
            public bool Throttle;   // If true, check memory pressure beore initiating the next task
            public int MaxRequeueCount;  // Maximum number of times a request can be requeued
            public TQueueControllerBase NextQueueController; // Reference o the next Queue for requests on this queue
        }

        public QueueSettings DefQSettings = new QueueSettings()
        {
            MaxWorkers = 1, // Default max worker threads
            MaxIdleTime = 30, // Max idle seconds before extra thread is terminated
            NextStartDelay = 5, // Wait time in seconds before another thread is started if more work is available
            SlowThreads = 0, // Number of threads that will handle slow TargetRequests
            FastFirst = true, // Dequeue order, take from fast queue first
            Throttle = false, // Is queue eligible to be throttled
            MaxRequeueCount = 0 // Maximum number of times a request can be requeued for retry
        };

        //  Memory management settings
        //
        public int MaxMemoryLimitMB = 1500; // Memory allocation limit (MB) where throttling starts

        public Int64 MaxMemoryLimit
        {
            get { return ((Int64)MaxMemoryLimitMB)*(1024*1024); } // Memory allocation limit (bytes) where throttling starts
        }

        //  Connection settings
        //
        public int MaxOpenAttempts = 3; // Maximum number of attempts to open a connection to a target

        public ConfigMonitor()
        {
        }
    }
}
