using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;

namespace CollectorCore
{

    /// <summary>
    /// The TQueueControllerFIFO class holds queued TargetRequests in separate queues.  Each queue is destined for a specific "target" object.  
    /// When work is queued for a specific target, a worker object is instantiated.  The worker will take the next TQueue with queued requests 
    /// and process them.
    /// </summary>
    public class TQueueControllerFIFO : TQueueControllerBase
    {
        private readonly ConcurrentQueue<TargetRequest> _requestQueue = new ConcurrentQueue<TargetRequest>();

  
        // ==================================================================================================
        //  
        //  TargetRequest queue management methods
        //
        // ==================================================================================================
        //  
        //  Enqueue the supplied TargetRequest to the proper TQueue for processing
        //
        override public void EnqueueRequest(TargetRequest tReq, TimeSpan? delayTime = null)
        {
            TQueueBase destTQueueBase;
            lock (TQueueControlLock)
            {
                if (!ExistingTQueues.TryGetValue(GetDestObjectName(tReq),
                    out destTQueueBase)) // Is there an existing TQueue?
                {
                    destTQueueBase = new TQueueBase(this, GetDestObjectName(tReq),
                        GetDestObject(tReq)); // No, create a new one
                    ExistingTQueues.TryAdd(GetDestObjectName(tReq),
                        destTQueueBase);
                }
                destTQueueBase.EnqueueRequest(tReq); // Enqueue the TargetRequest into the proper group queue
                RequeueTQueueNoLock(destTQueueBase);
            }
        }

        //
        //  Pass a successfully processed TargetRequest to the next Queue in the queue chain
        //
        public void MoveRequestToNextStage(TargetRequest tReq)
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
            _mc.WorkQueueCompletion.EnqueueRequest(tReq); // Place this request on the completion queue
        }


        // ==================================================================================================
        //  
        //  TQUEUE queue management methods
        //
        // ==================================================================================================
        //
        //  Requeue the TQueue back to the ControllerQueue for reprocessing all attached TargetRequests
        //
        public void RequeueTQueueNoLock(TQueueBase destTQueueBase)
        {
            if (destTQueueBase.RequestCount > 0)
            {
                if (destTQueueBase.Status == TQueueState.Idle)
                {
                    if (TQueueNames.Contains(destTQueueBase.Name))
                        throw new ApplicationException(
                            string.Format("RequeueTQueueNoLock: TQueueNames already contains '{0}'", destTQueueBase.Name));
                    destTQueueBase.Status = TQueueState.Queued;
                    TQueueNames.Enqueue(destTQueueBase.Name);
                }
            }
            else
            {
                TQueueBase tmpTQueueBase;
                if (!ExistingTQueues.TryRemove(destTQueueBase.Name, out tmpTQueueBase))
                    throw new ApplicationException(string.Format(
                        "TQueue doesn't exist in ExistingTQueues {0}",
                        destTQueueBase.Name));
                destTQueueBase.Dispose();
            }
        }


        //
        //  Get the next TQueue that has TargetRequests ready for processing
        //
        public TQueueBase GetNextTQueue()
        {
            TQueueBase queueBaseWithWork = null;
            lock (TQueueControlLock)
            {
                string queueObjName = "";
                TQueueNames.TryDequeue(out queueObjName);
                if (queueObjName != null)
                    if (ExistingTQueues.ContainsKey(queueObjName)) // Does the TQueue exist?
                    {
                        queueBaseWithWork = ExistingTQueues[queueObjName];
                        queueBaseWithWork.Status = TQueueState.Running; // Mark the queue as "running"
                    }
                    else
                        throw new ApplicationException(string.Format("ExistingTQueues does not contain enqueued: '{0}'", queueObjName));
            }
            return queueBaseWithWork;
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
                if ((ExistingTQueues.Count == 0) || (ActiveWorkerList.Count >= MaxWorkers) ||
                    ((DateTime.Now - LastWorkerStartTime).TotalSeconds < NextStartDelay))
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
        public TQueueControllerFIFO(MonitorControl mc, string name, string workerTypeName, TQueueControllerSettings tqSettings) : 
            base (mc, name, workerTypeName, tqSettings)
        {
          
        }
    }


}