using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

namespace CollectorCore
{

    /// <summary>
    /// The TQueueControllerPriorityTable class will prioritize requests based on their persisting table name.
    /// Data persist requests will be grouped by table and then by request time.
    /// </summary>
    public class TQueueControllerPriorityTable : TQueueControllerBase, IDisposable
    {
        private int _requestCount = 0;

        // Queue structures
        //

        // List of queued TargetRequests by Task Seq
        private SortedList<int, ConcurrentQueue<TargetRequest>> _taskTableQueue = new SortedList<int, ConcurrentQueue<TargetRequest>>();
 

        // ==================================================================================================
        //  
        //  TargetRequest queue management methods
        //
        // ==================================================================================================
        public override int QCount => _requestCount;

        //  
        //  Enqueue the supplied TargetRequest to the proper TQueue for processing
        //
        override public void EnqueueRequest(TargetRequest tReq, TimeSpan? delayTime = null)
        {
            lock (tqControllerLock)
            {
                int runningSeq = tReq.RequestingTU.RunningSeq;  // Execution sequence value

                //  Add the request to the target queue
                //
                if (!_taskTableQueue.ContainsKey(runningSeq))
                    _taskTableQueue.Add(runningSeq, new ConcurrentQueue<TargetRequest>());
                _taskTableQueue[runningSeq].Enqueue(tReq);

                ++_requestCount;  // Increment the total queued count
            }
        }


        // ==================================================================================================
        //  
        //  TQUEUE queue management methods
        //
        // ==================================================================================================
        //
        //  For the FIFO TQueue - Only return a TQueue if there are items on the TQueueController queue
        //
        public override TQueueBase GetNextTQueue()
        {
            ConcurrentQueue<TargetRequest> tReqList = null;
            lock (tqControllerLock)
            {
                if (_taskTableQueue.Count <= 0) return null;  // Return if nothing queued to persist
                tReqList = _taskTableQueue.ElementAt(0).Value; // Get the next list of TargetRequests for the earliest Task
                _taskTableQueue.RemoveAt(0); // No, Remove this Task entry
                _requestCount -= tReqList.Count;  // Decrement the total controller queued request count
            }

            TQueuePriority workTQueue = new TQueuePriority(this, tReqList);  // Put the TargetRequest queue into a TQueuePriorityTable object
            return workTQueue;
        }

        //
        //  For the FIFO TQueue - We do not need to requeue anything since the TQueue is a direct passthru 
        //  into the main TQueueController queue
        //
        public override void ReleaseTQueue(TQueueBase srcTQ, TimeSpan? delayTime = null)
        {
            TargetRequest tReq = null;
            while ((tReq = srcTQ.DequeueRequest()) != null)
            {
                this.EnqueueRequest(tReq);
            }
        }


        //
        //  Constructors
        // 
        public TQueueControllerPriorityTable(MonitorControl mc, string name, Type workerType, TQueueControllerSettings tqSettings) :
            base(mc, name, workerType, tqSettings) { }

        public void Dispose()
        {
            if (_taskTableQueue.Count > 0)
                throw new ApplicationException(string.Format("{0} queue not empty at Dispose", this.GetType().Name));
            _taskTableQueue = null;
        }
    }


    //public class TQueuePriorityTable : TQueueBase
    //{
    //    private ConcurrentQueue<TargetRequest>_workQueue = new ConcurrentQueue<TargetRequest>();

    //    //  For the FIFO - Get queue count directly from the TQueueController
    //    //
    //    public override int RequestCount => _workQueue.Count;

    //    //
    //    //  For the FIFO - Dequeue requests directly from the TQueueController
    //    //
    //    public override TargetRequest DequeueRequest()
    //    {
    //        TargetRequest tReq = null;
    //        _workQueue.TryDequeue(out tReq);
    //        return tReq; // In FIFO, the controller holds the only queue
    //    }

    //    //  
    //    //  For the FIFO - Enqueue the supplied TargetRequest to the Controller queue
    //    //
    //    public override void EnqueueRequest(TargetRequest tReq, TimeSpan? delayTime = null)
    //    {
    //        _workQueue.Enqueue(tReq); // Add this request to the queue
    //    }

    //    //  Constructor
    //    //
    //    public TQueuePriorityTable(TQueueControllerBase controller, ConcurrentQueue<TargetRequest> workQueue) : base(controller)
    //    {
    //        _workQueue = workQueue;  // Save the reference to our work queue
    //    }
    //}

}