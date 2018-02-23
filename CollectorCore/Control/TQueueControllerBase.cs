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


    /// <summary>
    /// The TQueueControllerBase holds queued TargetRequests in separate queues.  Each queue is destined for a specific "target" object.  When work is queued for 
    /// a specific target, a worker object is instantiated.  The worker will take the next TQueue with queued requests and process them.
    /// </summary>
    public class TQueueControllerBase
    {
        //  Informational and configuration properties
        //
        protected MonitorControl _mc { get; set; }

        public string Name { get; protected set; } // Name of this queue controller

        public TQueueControllerBase NextQueueController { get; set; } // Reference o the next Queue for requests on this queue
        public TQueueControllerSettings Settings = null; // new ConfigMonitor.QueueSettings();

        //  Properties set by SetRequestPathStep method
        //
        private TQueueRequestPath _tqRequestPath = null; // Reference to the TQueueRequestPath list
        private int _tqRequestPathIndex = -1; // 0-based position of this TQueueController in the containing TQueueRequestPath list

        //  TQueueWorker properties
        //
        protected Type TQueueWorkerType = null;  // Verified Type of the associated worker class

        //  Execution properties
        //
        public object TQueueControlLock = new object();


        public bool StopAllWorkers = false;
        public DateTime LastWorkerStartTime = DateTime.Parse("2000-01-01"); // When the last worker was started, used for next thread delay
        public readonly ConcurrentDictionary<int, TQueueWorkerBase> ActiveWorkerList = new ConcurrentDictionary<int, TQueueWorkerBase>();
       
        
        // ======================================================================================
        //
        //  Static Object Factory
        //
        public static TQueueControllerBase CreateQueueController(MonitorControl mc,
                                                                 string name,
                                                                 string controllerTypeName,
                                                                 string workerTypeName,
                                                                 TQueueControllerSettings tqSettings)
        {
            TQueueControllerBase newController = null;

            //  Determine the full class name of the supplied worker class name supplied
            //
            string tqFullWorkerClassName = string.Format("{0}{1}", "CollectorCore.TQueueWorker", workerTypeName); // Assume an abbreviated name
            Type tQueueWorkerType = System.Type.GetType(tqFullWorkerClassName);
            if (tQueueWorkerType == null)
            {
                tqFullWorkerClassName = workerTypeName; // Try using just the supplied worker name, as is
                tQueueWorkerType = System.Type.GetType(tqFullWorkerClassName);
                if (tQueueWorkerType == null)
                {
                    throw new ApplicationException(string.Format("Cannot find TQueueWorkerBase derived class: {0}",
                        tqFullWorkerClassName));
                }
            }

            //  If a queue controller has already been created, use it.  Else create a new instance
            //
            string tqFullControllerClassName = string.Format("{0}{1}", "CollectorCore.TQueueController", controllerTypeName);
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
                    new object[]{ mc, name, tQueueWorkerType, tqSettings });

            //  Log this object creation
            //
            mc.AddErrorMsg(string.Format("TQueueControllerBase: Created [{0}] Controller:'{1}' Worker:'{2}'",
                name,
                tQueueControllerType.FullName,
                tQueueWorkerType.FullName));

            return newController;
        }


        // ==================================================================================================
        //  
        //  RequestPath related methods
        //  
        // ==================================================================================================
        //  
        public void SetRequestPathStep(TQueueRequestPath tqReqPath, int pathStep)
        {
            if (_tqRequestPath == null)
            {
                _tqRequestPath = tqReqPath; // Reference to the containing TQueueRequestPath
                _tqRequestPathIndex = pathStep; // Our position in the TQueueRequestPath list
            }
            else
            {
                throw new ApplicationException("TQueueControllerBase: SetRequestPathStep already called.");
            }
        }

        //
        //  Pass a successfully processed TargetRequest to the next Queue in the queue chain
        //
        public void SendRequestToNextStage(TargetRequest tReq)
        {
            _tqRequestPath.SubmitRequest(tReq, _tqRequestPathIndex + 1); // Send to the next TQueueController in the list after the current one
        }

        //
        //  Pass the TargetRequest directly to the Completion queue for disposal and cleanup
        //
        public virtual void SendRequestToCompletion(TargetRequest tReq)
        {
            _tqRequestPath.SubmitRequest(tReq, 999999); // A rediculously high path index will send the tRq=eq ti the completion queue
        }


        // ==================================================================================================
        //  
        //  TargetRequest queue management methods
        //
        // ==================================================================================================

        //
        //  Return the number of items still queued on this controller
        //
        public virtual int QCount { get => 0; }


        //  
        //  Enqueue the supplied TargetRequest to the proper TQueue for processing
        //
        public virtual void EnqueueRequest(TargetRequest tReq, TimeSpan? delayTime = null)
        {
            throw new NotImplementedException();
        }


        //  
        //  Enqueue the supplied TargetRequest to the proper TQueue for processing
        //
        public virtual TargetRequest DequeueRequest()
        {
            throw new NotImplementedException();
        }


        //
        //  Get the next TQueue that has TargetRequests ready for processing
        //
        public virtual TQueueBase GetNextTQueue()
        {
            throw new NotImplementedException();
        }


        //  Return this TQueue back for later processing
        //
        public virtual void RequeueTQueue(TQueueBase srcTQ)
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
                if ((this.QCount == 0) || (ActiveWorkerList.Count >= Settings.MaxWorkers) ||
                    ((DateTime.Now - LastWorkerStartTime).TotalSeconds < Settings.NextStartDelay))
                    return false;

                //  Start the new worker and add it to the list
                //
                TQueueWorkerBase newQWorker = 
                    (TQueueWorkerBase)
                    Activator.CreateInstance(TQueueWorkerType,
                        new object[] { _mc, this });  // Instantiate a new worker object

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
        protected TQueueControllerBase(MonitorControl mc, string name, Type workerType, TQueueControllerSettings tqSettings)
        {
            _mc = mc;
            Name = name;
            TQueueWorkerType = workerType;
            Settings = tqSettings;
        }

    }

}