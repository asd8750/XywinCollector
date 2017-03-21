using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace MonitorLib
{

    public enum TQueueStatus
    {
        Idle = 0,
        Queued = 1,
        Running = 2
    }

    /// <summary>
    /// The TQueueController holds queued TargetRequests in separate queues.  Each queue is destined for a specific "target" object.  When work is queued for 
    /// a specific target, a worker object is instantiated.  The worker will take the next TQueue with queued requests and process them.
    /// </summary>
    public class TQueueController //: ITQueueEnqueue
    {
        public string Name { get; protected set; }  // Name of this queue controller
        public MonitorControl MC { get; set; }

        public Type WorkerType = null;

        //
        //  Threading and throttling properties
        //
        public bool StopAllWorkers = false;
        public DateTime LastWorkerStartTime = DateTime.Parse("2000-01-01");  // When the last worker was started, used for next thread delay

        public int MaxWorkers { get; protected set; }   // Maximum number of worker threads
        public int MaxIdleTime { get; protected set; }  // Max worker idle time (sec) before stopping the worker thread
        public int NextStartDelay { get; protected set; } // Number of seconds to wait before starting another worker thread
        public int SlowThreads { get; protected set; }  // Number of threads allowed to run slow requests
        public bool FastFirst { get; protected set; } // Task dequeue direction 
        public bool Throttle { get; protected set; } // If true, check memory pressure beore initiating the next task
        public int MaxRequeueCount { get; protected set; } // Maximum number of times a request can be requeued

        public readonly ConcurrentDictionary<int, TQueueWorker> ActiveWorkerList = new ConcurrentDictionary<int, TQueueWorker>();

        //
        //  Queues and lists
        //
        public object TQueueControlLock = new object();


        public readonly ConcurrentDictionary<string, TQueue> ExistingTQueues = new ConcurrentDictionary<string, TQueue>();
        public readonly ConcurrentQueue<string> TQueueNames = new ConcurrentQueue<string>();

        public string NextTQueueName { get; protected set; } // string name of the queue that will received finished work
        public TQueueController NextStageQueue { get; set; }

        /// <summary>
        /// Create a new instance of a TQueueController derived class
        /// </summary>
        /// <param name="mc"></param>
        /// <param name="name"></param>
        /// <param name="maxThreads"></param>
        /// <param name="maxIdleTime"></param>
        /// <param name="nextStartDelay"></param>
        /// <param name="slowThreads"></param>
        /// <param name="qType"></param>
        /// <param name="nextQueueName"></param>
        /// <returns></returns>
        public static TQueueController CreateQueueController(MonitorControl mc, string name, int maxThreads,
            int maxIdleTime, int nextStartDelay, int slowThreads, int maxRequeue, string qType, bool throttleSpeed, string nextQueueName = "")
        {
            TQueueController qCntrl = null;

            //  If a queue controller has already been created, use it.  Else create a new instance
            //
            if (!mc.AllQueueControllers.TryGetValue(name, out qCntrl))
            {
                //  Build the name of the new 
                string tqcName = string.Format("{0}{1}", "MonitorLib.TQueueController", qType);
                Type tQueueControllerType = System.Type.GetType(tqcName);
                if (tQueueControllerType == null)
                {
                    tqcName = qType; // Try using just the supplied rolename
                    tQueueControllerType = System.Type.GetType(tqcName);
                    if (tQueueControllerType == null)
                    {
                        throw new ApplicationException(string.Format("Cannot find TQueueController class: {0}",
                            tqcName));
                    }
                }
                qCntrl =
                    (TQueueController)
                        Activator.CreateInstance(tQueueControllerType,
                            new object[] {});
                qCntrl.MC = mc;
                qCntrl.Name = name;
                mc.AllQueueControllers.Add(name, qCntrl);
            }
            else
            {
                if (qCntrl.ShortTypeName() != qType)
                    throw new ApplicationException(string.Format("Cannot change TQueueController type: '{0}' -> '{1}'",
                        qCntrl.ShortTypeName(), qType));
            }

            //  Now initialize the new controller object
            //
            qCntrl.MaxWorkers = (maxThreads < 1) ? 1 : maxThreads; // Save supplied max worker count
            qCntrl.MaxIdleTime = (maxIdleTime < 0) ? 0 : maxIdleTime;
            qCntrl.NextStartDelay = (nextStartDelay < 0) ? 0 : nextStartDelay;
            qCntrl.SlowThreads = (slowThreads < maxThreads) ? slowThreads : maxThreads - 1;
            qCntrl.Throttle = throttleSpeed;
            qCntrl.MaxRequeueCount = maxRequeue;

            qCntrl.NextTQueueName = nextQueueName; // Set the next queue step

            return qCntrl;
        }


        public static TQueueController GetExistingController(MonitorControl mc, string qName)
        {
            if (mc.AllQueueControllers.ContainsKey(qName))
                return mc.AllQueueControllers[qName];           // Return existing queue controller reference
            return mc.AllQueueControllers["[-Standard-]"];      // Return reference to the standard queue definition
        }


        //
        //  Request processing implementation specific Methods
        //
        public virtual string ShortTypeName()
        {
            if (GetType().Name.Equals("TQueueController", StringComparison.InvariantCultureIgnoreCase))
                return "[Base]";
            if (GetType().Name.StartsWith("TQueueController", StringComparison.InvariantCultureIgnoreCase))
                return GetType().Name.Replace("TQueueController", "", StringComparison.InvariantCultureIgnoreCase);
            return GetType().Name;
        }

        public virtual TQueueWorker GetNewWorkerInstance()
        {
            throw new ApplicationException("TQueueController:GetNewWorkerInstance not implemented.");
        }

        public virtual object GetDestObject(TargetRequest tReq)
        {
            throw new ApplicationException("TQueueController:GetDestObject not implemented.");
        }

        public virtual string GetDestObjectName(TargetRequest tReq)
        {
            throw new ApplicationException("TQueueController:GetDestObjectName not implemented.");
        }


        // 
        //  Queue management - Enqueue and Dequeue Methods
        // 
        public virtual void RequestCompletion(TargetRequest tReq)
        {
            MC.WorkQueueCompletion.EnqueueRequest(tReq);   // Place this request on the completion queue
        }


        public void EnqueueRequest(TargetRequest tReq)
        {
            TQueue destTQueue;
            lock (TQueueControlLock)
            {
                if (!ExistingTQueues.TryGetValue(GetDestObjectName(tReq),
                    out destTQueue)) // Is there an existing TQueue?
                {
                    destTQueue = new TQueue(GetDestObjectName(tReq),
                        GetDestObject(tReq)); // No, create a new one
                    ExistingTQueues.TryAdd(GetDestObjectName(tReq),
                        destTQueue);
                }
                destTQueue.EnqueueRequest(tReq); // Enqueue the TargetRequest into the proper group queue
                RequeueTQueueNoLock(destTQueue);
            }
        }

        //
        public void MoveRequestToNextStage(TargetRequest tReq)
        {
            if (NextStageQueue != null)
                NextStageQueue.EnqueueRequest(tReq);
        }


        public void RequeueTQueueNoLock(TQueue destTQueue)
        {
            if (destTQueue.RequestCount > 0)
            {
                if (destTQueue.Status == TQueueStatus.Idle)
                {
                    if (TQueueNames.Contains(destTQueue.Name))
                        throw new ApplicationException(
                            string.Format("RequeueTQueueNoLock: TQueueNames already contains '{0}'", destTQueue.Name));
                    destTQueue.Status = TQueueStatus.Queued;
                    TQueueNames.Enqueue(destTQueue.Name);
                }
            }
            else
            {
                TQueue tmpTQueue;
                if (!ExistingTQueues.TryRemove(destTQueue.Name, out tmpTQueue))
                    throw new ApplicationException(string.Format(
                        "TQueue doesn't exist in ExistingTQueues {0}", destTQueue.Name));
                destTQueue.Dispose();
            }
        }


        public TQueue GetNextTQueue()
        {
            TQueue queueWithWork = null;
            lock (TQueueControlLock)
            {
                string queueObjName = "";
                TQueueNames.TryDequeue(out queueObjName);
                if (queueObjName != null)
                    if (ExistingTQueues.ContainsKey(queueObjName)) // Does the TQueue exist?
                    {
                        queueWithWork = ExistingTQueues[queueObjName];
                        queueWithWork.Status = TQueueStatus.Running;    // Mark the queue as "running"
                    }
                    else
                        throw new ApplicationException(string.Format("ExistingTQueues does not contain enqueued: '{0}'", queueObjName));
            }
            return queueWithWork;
        }


        public bool WorkerStartUp()
        {
            lock (TQueueControlLock)
            {
                //  Are the conditions okay for another thread creation?
                //
                if ((ExistingTQueues.Count == 0) || (ActiveWorkerList.Count >= MaxWorkers) ||
                    ((DateTime.Now - LastWorkerStartTime).TotalSeconds < NextStartDelay))
                    return false;

                //  Start the new worker and add it to the list
                //
                TQueueWorker newQWorker = GetNewWorkerInstance();
                Thread newQWorkerThread = new Thread(newQWorker.ProcessQueuedWork);
                newQWorkerThread.IsBackground = true;
                ActiveWorkerList.TryAdd(newQWorker.GetHashCode(),
                    newQWorker);
                LastWorkerStartTime = DateTime.Now; // Record the time this was started
                newQWorkerThread.Start();
                return true;
            }
        }

        /// <summary>
        /// Called from the terminating TQueue worker.  It's thread entry is removed from our housekeeping list.
        /// </summary>
        /// <param name="closingTQueueWorker">Reference to the TQueueWorker object being terminated</param>
        public void WorkerShutDown(TQueueWorker closingTQueueWorker)
        {
            lock (TQueueControlLock)
            {
                TQueueWorker wrkObj;
                ActiveWorkerList.TryRemove(closingTQueueWorker.GetHashCode(), // Remove us from the active thread list
                                           out wrkObj);
            }
        }

        //
        //  Constructors
        // 
        public TQueueController()
        {
        }
    }


    [Flags]
    public enum TQueueTaskCompletionStatus
    {
        Success = 0x00,
        Failure = 0x01,
        StopLoop = 0x02,
        RequeueRequest = 0x04,
        DisposeQueuedRequests = 0x08
    }

    /// <summary>
    /// The TQueue holds the pending TargetRequests that have been queued for the destined "target" object
    /// </summary>
    public class TQueue : IDisposable
    {
        public object DestinationObj { get; private set; }   // Destination object for all queued TargetRequests

        public TQueueStatus Status = TQueueStatus.Idle;
        public string Name { get; private set; }

        private readonly ConcurrentQueue<TargetRequest> _tReqQueueFast = new ConcurrentQueue<TargetRequest>();
        private readonly ConcurrentQueue<TargetRequest> _tReqQueueSlow = new ConcurrentQueue<TargetRequest>();

        public int RequestCount
        { get { return _tReqQueueFast.Count + _tReqQueueSlow.Count; } }

        public TargetRequest DequeueRequest(bool slowFirst = false)
        {
            TargetRequest tReq;
            if (slowFirst)
            {
                if (_tReqQueueSlow.TryDequeue(out tReq))
                    return tReq;  // Remove the next request on the slow queue if one exists
                if (_tReqQueueFast.TryDequeue(out tReq))
                    return tReq;  // Remove the next request on the queue if one exists
            }
            else
            {
                if (_tReqQueueFast.TryDequeue(out tReq))
                    return tReq;  // Remove the next request on the queue if one exists
                if (_tReqQueueSlow.TryDequeue(out tReq))
                    return tReq;  // Remove the next request on the slow queue if one exists
            }
            return null;
        }

        public void EnqueueRequest(TargetRequest tReq, bool isFast = true)
        {
            if (isFast)
                _tReqQueueFast.Enqueue(tReq);
            else
                _tReqQueueSlow.Enqueue(tReq);
        }

        public void Dispose()
        {
            if (RequestCount > 0)
                throw new ApplicationException("Queues are not empty");
            DestinationObj = null;
        }

        //  Constructors
        //
        public TQueue(string groupName, object destObject)
        {
            Name = groupName;
            DestinationObj = destObject;
        }
    }

}