using System;
using System.Collections.Concurrent;
using System.Threading;

namespace CollectorCore
{
    /// <summary>
    /// This system is a queued message processing engine.
    /// 
    /// A Task submits work requests (TargetRequests) to be process via a series of steps defined by the TaskRequestPath class.  
    /// 
    /// The TaskRequestPath is just a list of queues (TQueueControllers).  Each queue will perform some action and then pass the request to the next TQueueController
    /// in the "RequestPath".  The last TQueueController in every TaskRequestPath chain is the "Completion" TQueueController.  The TQueueControllerCompletion step 
    /// will notify the submitting Task that the request has been completed and Dispose the TargetRequest.
    /// 
    /// The TQueueController objects hold all the work requests submitted by Tasks in its queue structure.  How the tasks are arranged and processed is controlled 
    /// by these objects.  The TQueueControllerBase is the parent class that defines the properties and methods that all derived classes are expected to honor.  
    /// The included derived classes are the FIFO (first-in, first-out) simple queue and the PriorityTU (prioritize requests submitted by earlier Tasks).
    /// 
    /// When the TQueueController is ready to process queued requests, it will instantiate a TQueueWorker derived class that has been designated for this
    /// TQueueController's requests.  The TQueueWorker is started in a separate thread.  The TQueueController can be configured to start up additional threads if 
    /// the queue still contains more requests after a defined/configured wait period.
    /// 
    /// The TQueueWorker obtains one or more queued requests from the TQueueController.  The requests are selected by the TQueueController and placed into a TQueueBase 
    /// derived class.
    /// The returned TQueue and its associated requests are processed solely by the requesting TQueueWorker thread.  Once the TQueue is exhausted, the TQueueWorker
    /// will request another TQueue from the TQueueController.  This continues until all TQueueController queued requests are processed.
    /// 
    /// Once a request is processed by the TQueueWorker, it is then passed to the next TQueueController in the current TaskRequestPath. 
    /// 
    /// </summary>
    public class TQueueControllerBase
    {
        //  Informational and configuration properties
        //
        protected object tqControllerLock = new object();  // Lock for this controller
        protected MonitorControl _mc { get; set; }

        public string Name { get; protected set; } // Name of this queue controller

        public TQueueControllerBase NextQueueController { get; set; } // Reference o the next Queue for requests on this queue
        public TQueueControllerSettings Settings = null; // new ConfigMonitor.QueueSettings();

        //  Properties set by SetRequestPathStep method
        //
        private TaskRequestPath _tqRequestPath = null; // Reference to the TaskRequestPath list
        private int _tqRequestPathIndex = -1; // 0-based position of this TQueueController in the containing TaskRequestPath list

        //  TQueueWorker properties
        //
        protected Type TQueueWorkerType = null;  // Verified Type of the associated worker class

        //  Execution properties
        //
        public object TQueueControlLock = new object();

        public bool StopAllWorkers = false;
        public DateTime LastWorkerStartTime = DateTime.Parse("2000-01-01"); // When the last worker was started, used for next thread delay
        public readonly ConcurrentDictionary<int, TQueueWorkerBase> ActiveWorkerList = new ConcurrentDictionary<int, TQueueWorkerBase>();

        //
        //  Return the number of items still queued on this controller
        //
        public virtual int QCount => 0;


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
        public void SetRequestPathStep(TaskRequestPath tqReqPath, int pathStep)
        {
            if (_tqRequestPath == null)
            {
                _tqRequestPath = tqReqPath; // Reference to the containing TaskRequestPath
                _tqRequestPathIndex = pathStep; // Our position in the TaskRequestPath list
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
        //  Enqueue the supplied TargetRequest to the proper TQueue for processing
        //
        public virtual void EnqueueRequest(TargetRequest tReq, TimeSpan? delayTime = null)
        {
            throw new NotImplementedException();
        }


        //  
        //  Enqueue the supplied TargetRequest to the proper TQueue for processing
        //
        public virtual TargetRequest DequeueRequest(bool peek = false)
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
        public virtual void ReleaseTQueue(TQueueBase srcTQ, TimeSpan? delayTime = null)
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


        /// <summary>
        /// Log any exception rom this request
        /// </summary>
        /// <param name="tReq"></param>
        public virtual void LogException(Exception ex)
        {
            _mc.LogException(ex);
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