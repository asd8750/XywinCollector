using System;
using System.Collections.Concurrent;
using System.Threading;

namespace CollectorCore
{

    [Flags]
    public enum TReqReturnStatus
    {
        Success = 0x00,
        Failure = 0x01,
        StopLoop = 0x02,
        RequeueRequest = 0x04,
        DisposeQueuedRequests = 0x08
    }


    public class TQueueSettings
    {
        public int MaxWorkers { get; set; } // Maximum number of worker threads
        public int MaxIdleTime { get; set; } // Max worker idle time (sec) before stopping the worker thread
        public int NextStartDelay { get; set; } // Number of seconds to wait before starting another worker thread
        public int SlowThreads { get; set; } // Number of threads allowed to run slow requests
        public bool FastFirst { get; set; } // Task dequeue direction 
        public bool IsThrottled { get; set; } // If true, check memory pressure beore initiating the next task
        public int MaxRequeueCount { get; set; } // Maximum number of times a request can be requeued

        public string NextQueueName { get; }
        //public TQueueControllerBase NextQueueController; // Reference o the next Queue for requests on this queue

        public TQueueSettings(MonitorControl mc, bool? isThrottled = null, bool? fastFirst = null, int? maxWorkers = null, int? maxIdleTime = null,
                              int? nextStartDelay = null, int? slowThreads = null, int? maxRequeueCount = null, string nextQueueName = "")
        {
            FastFirst = fastFirst ?? mc.MConfig.DefQSettings.FastFirst;
            IsThrottled = isThrottled ?? mc.MConfig.DefQSettings.IsThrottled;
            MaxWorkers = (maxWorkers == null) ? mc.MConfig.DefQSettings.MaxWorkers : ((maxWorkers < 1) ? 1 : (int) maxWorkers);
            MaxIdleTime = (maxIdleTime == null) ? mc.MConfig.DefQSettings.MaxIdleTime : ((maxIdleTime < 1) ? 1 : (int) maxIdleTime);
            NextStartDelay = (nextStartDelay == null) ? mc.MConfig.DefQSettings.NextStartDelay : ((nextStartDelay < 1) ? 1 : (int) nextStartDelay);
            SlowThreads = (slowThreads == null) ? mc.MConfig.DefQSettings.SlowThreads : ((slowThreads < 1) ? 1 : (int) slowThreads);
            MaxRequeueCount = (maxRequeueCount == null) ? mc.MConfig.DefQSettings.MaxRequeueCount : ((maxRequeueCount < 1) ? 1 : (int) maxRequeueCount);
            NextQueueName = (string.IsNullOrEmpty(nextQueueName)) ? mc.MConfig.StandardQueueNameCompletion : nextQueueName;
        }
    }


    /// <summary>
    /// The TQueueControllerBase holds queued TargetRequests in separate queues.  Each queue is destined for a specific "target" object.  When work is queued for 
    /// a specific target, a worker object is instantiated.  The worker will take the next TQueue with queued requests and process them.
    /// </summary>
    public class TQueueControllerBase
    {
        public MonitorControl MC { get; set; }

        public string Name { get; protected set; } // Name of this queue controller
        //public TQueueControllerBase NextStageQueue { get; set; }
        //public string NextTQueueName { get; protected set; } // string name of the queue that will received finished work

        protected object TQueueControlLock = new object();
        public bool StopAllWorkers = false;

        //public Type WorkerType = null;

        //
        //  Threading and throttling properties
        //

        public TQueueSettings Settings = null; // new ConfigMonitor.QueueSettings();

        public DateTime LastWorkerStartTime = DateTime.Parse("2000-01-01"); // When the last worker was started, used for next thread delay

        public readonly ConcurrentDictionary<int, TQueueWorkerBase> ActiveWorkerList = new ConcurrentDictionary<int, TQueueWorkerBase>();

        //
        //  Queues and lists
        //

        //public readonly ConcurrentDictionary<string, TQueueBase> ExistingTQueues = new ConcurrentDictionary<string, TQueueBase>(StringComparer.CurrentCultureIgnoreCase);
        //public readonly ConcurrentQueue<string> TQueueNames = new ConcurrentQueue<string>();


        public static TQueueControllerBase CreateQueueController(MonitorControl mc, string name, int maxThreads,
                                                                 int maxIdleTime, int nextStartDelay, int slowThreads, int maxRequeue, string qType, bool isThrottled, string nextQueueName = "")
        {
            return null;
        }

        public static TQueueControllerBase CreateQueueController(MonitorControl mc, string name, string controllerTypeName, TQueueSettings tqSettings)
            //{
            //    return null;
            //}

            //public static TQueueControllerBase CreateQueueController(MonitorControl mc, string name, int maxThreads,
            //                                                             int maxIdleTime, int nextStartDelay, int slowThreads, int maxRequeue, string qType, bool isThrottled, string nextQueueName = "")
        {
            TQueueControllerBase newController = null;

            //  If a queue controller has already been created, use it.  Else create a new instance
            //
            if (!mc.DefinedQueueControllers.TryGetValue(name, out newController))
            {
                //  Build the name of the new 
                string tqFullControllerClassName = string.Format("{0}{1}", "CollectorCore.TQueueController.", controllerTypeName);
                Type tQueueControllerType = System.Type.GetType(tqFullControllerClassName);
                if (tQueueControllerType == null)
                {
                    tqFullControllerClassName = controllerTypeName; // Try using just the supplied rolename
                    tQueueControllerType = System.Type.GetType(tqFullControllerClassName);
                    if (tQueueControllerType == null)
                    {
                        throw new ApplicationException(string.Format("Cannot find TQueueControllerBase derived class: {0}",
                            tqFullControllerClassName));
                    }
                }
                newController =
                    (TQueueControllerBase)
                    Activator.CreateInstance(tQueueControllerType,
                        new object[]{ mc, name, tqSettings });
                //newController.MC = mc;
                //newController.Name = name;
                mc.DefinedQueueControllers.Add(name, newController);
            }
            else
            {
                throw new ApplicationException(string.Format("Queue Controller: {0} already exists",
                    name));
            }

            //  Now initialize the new controller object
            //
            //newController.Settings.MaxWorkers = (maxThreads < 1) ? 1 : maxThreads; // Save supplied max worker count
            //newController.Settings.MaxIdleTime = (maxIdleTime < 0) ? 0 : maxIdleTime;
            //newController.Settings.NextStartDelay = (nextStartDelay < 0) ? 0 : nextStartDelay;
            //newController.Settings.SlowThreads = (slowThreads < maxThreads) ? slowThreads : maxThreads - 1;
            //newController.Settings.IsThrottled = isThrottled;
            //newController.Settings.MaxRequeueCount = maxRequeue;

            //newController.NextTQueueName = nextQueueName; // Set the next queue step

            return newController;
        }


        public static TQueueControllerBase GetExistingController(MonitorControl mc, string qName)
        {
            if (mc.DefinedQueueControllers.ContainsKey(qName))
                return mc.DefinedQueueControllers[qName]; // Return existing queue controller reference
            return mc.DefinedQueueControllers["[-Standard-]"]; // Return reference to the standard queue definition
        }


        //
        //  Request processing implementation specific Methods
        //
        //public virtual string ShortTypeName()
        //{
        //    if (GetType().Name.Equals("TQueueControllerBase", StringComparison.InvariantCultureIgnoreCase))
        //        return "[Base]";
        //    if (GetType().Name.StartsWith("TQueueController", StringComparison.InvariantCultureIgnoreCase))
        //        return GetType().Name.Replace("TQueueController", "");
        //    return GetType().Name;
        //}

        public virtual TQueueWorkerBase GetNewWorkerInstance()
        {
            throw new ApplicationException("TQueueControllerBase:GetNewWorkerInstance not implemented.");
        }

        //
        //  Queued Object Information
        //
        //  Return the queued object (Overridden by all derived classes)
        //
        //public virtual object GetDestObject(TargetRequest tReq)
        //{
        //    throw new ApplicationException("TQueueControllerBase:GetDestObject not implemented.");
        //}

        ////
        ////  Return the string name of the object (Overridden by all derived classes)
        ////
        //public virtual string GetDestObjectName(TargetRequest tReq)
        //{
        //    throw new ApplicationException("TQueueControllerBase:GetDestObjectName not implemented.");
        //}


        // ==================================================================================================
        //  
        //  TargetRequest queue management methods
        //
        // ==================================================================================================
        //  
        //  Enqueue the supplied TargetRequest to the proper TQueue for processing
        //
        public virtual void EnqueueRequest(TargetRequest tReq, TimeSpan? delayTime = null)
        {
            throw new NotImplementedException();
        }

        //
        //  Pass a successfully processed TargetRequest to the next Queue in the queue chain
        //
        public void SendRequestToNextStage(TargetRequest tReq)
        {
            if (NextStageQueue == null)
                throw new ApplicationException("TQueueControllerBase: No destination queue defined after this queue stage");
            NextStageQueue.EnqueueRequest(tReq);
        }

        //
        //  Pass the TargetRequest directly to the Completion queue for disposal and cleanup
        //
        public virtual void RequestCompletion(TargetRequest tReq)
        {
            MC.WorkQueueCompletion.EnqueueRequest(tReq); // Place this request on the completion queue
        }


        // ==================================================================================================
        //  
        //  TQUEUE queue management methods
        //
        // ==================================================================================================
        //
        //  Requeue the TQueue back to the ControllerQueue for reprocessing all attached TargetRequests
        //
        //public void RequeueTQueueNoLock(TQueueBase destTQueueBase)
        //{
        //    if (destTQueueBase.RequestCount > 0)
        //    {
        //        if (destTQueueBase.Status == TQueueStatus.Idle)
        //        {
        //            if (TQueueNames.Contains(destTQueueBase.Name))
        //                throw new ApplicationException(
        //                    string.Format("RequeueTQueueNoLock: TQueueNames already contains '{0}'", destTQueueBase.Name));
        //            destTQueueBase.Status = TQueueStatus.Queued;
        //            TQueueNames.Enqueue(destTQueueBase.Name);
        //        }
        //    }
        //    else
        //    {
        //        TQueueBase tmpTQueueBase;
        //        if (!ExistingTQueues.TryRemove(destTQueueBase.Name, out tmpTQueueBase))
        //            throw new ApplicationException(string.Format(
        //                "TQueue doesn't exist in ExistingTQueues {0}",
        //                destTQueueBase.Name));
        //        destTQueueBase.Dispose();
        //    }
        //}

        public virtual void RequeueTQueue(TQueueBase srcTQ)
        {
            TargetRequest tReq;
            while ((tReq = srcTQ.DequeueRequest()) != null)
            {
                this.EnqueueRequest(tReq);
            }
            srcTQ.Dispose();
        }


        //
        //  Get the next TQueue that has TargetRequests ready for processing
        //
        public virtual TQueueBase GetNextTQueue()
        {
            throw new NotImplementedException();
        }


        // ==================================================================================================
        //  
        //  Start up a TQueueWorker thread to handle queued requests on this TQueueController
        //
        public bool WorkerStartUp()
        {
            lock (TQueueControlLock)
            {
                //  Are the conditions okay for another thread creation?
                //
                if ((ExistingTQueues.Count == 0) || (ActiveWorkerList.Count >= Settings.MaxWorkers) ||
                    ((DateTime.Now - LastWorkerStartTime).TotalSeconds < Settings.NextStartDelay))
                    return false;

                //  Start the new worker and add it to the list
                //
                TQueueWorkerBase newQWorker = GetNewWorkerInstance();
                Thread newQWorkerThread = new Thread(newQWorker.ProcessQueuedWork);
                newQWorkerThread.IsBackground = true;
                if (!ActiveWorkerList.TryAdd(newQWorker.GetHashCode(),
                    newQWorker))
                    throw new ApplicationException(string.Format("Cannot add TQWorker: {0}", this.Name));
                LastWorkerStartTime = DateTime.Now; // Record the time this was started
                newQWorkerThread.Start();
                return true;
            }
        }

        /// <summary>
        /// Called from the terminating TQueue worker.  It's thread entry is removed from our housekeeping list.
        /// </summary>
        /// <param name="closingTQueueWorker">Reference to the TQueueWorkerBase object being terminated</param>
        public void WorkerShutDown(TQueueWorkerBase closingTQueueWorker)
        {
            lock (TQueueControlLock)
            {
                TQueueWorkerBase wrkObj;

                if (!ActiveWorkerList.TryRemove(closingTQueueWorker.GetHashCode(), // Remove us from the active thread list
                    out wrkObj))
                    throw new ApplicationException(string.Format("Cannot remove TQWorker: {0}", this.Name));
            }
        }

        //
        //  Constructors
        // 
        protected TQueueControllerBase(MonitorControl mc, string name, TQueueSettings tqSettings)
        {
            MC = mc;
            Name = name;
            Settings = tqSettings;
        }

    }

}