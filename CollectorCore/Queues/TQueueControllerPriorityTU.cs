using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

namespace CollectorCore
{

    /// <summary>
    /// The TQueueControllerPriorityTU class will prioritize requests based on their submitting Task start time.
    /// Requests from earlier Tasks are processed sooner than requests from Tasks that started later.
    /// </summary>
    public class TQueueControllerPriorityTU : TQueueControllerBase, IDisposable
    {
        private int _requestCount = 0;

        // Queue structures
        //

        // List of queued TargetRequests by Target
        private SortedList<int, SortedList<int, ConcurrentQueue<TargetRequest>>> _targetQueue = new SortedList<int, SortedList<int, ConcurrentQueue<TargetRequest>>>();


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
                int targetCode = tReq.Target.Code;  // Save the Target Code

                //  Add the request to the target queue
                //
                if (!_targetQueue.ContainsKey(runningSeq))
                    _targetQueue.Add(runningSeq, new SortedList<int, ConcurrentQueue<TargetRequest>>());
                if (!_targetQueue[runningSeq].ContainsKey(targetCode))
                    _targetQueue[runningSeq].Add(targetCode, new ConcurrentQueue<TargetRequest>());
                _targetQueue[runningSeq][targetCode].Enqueue(tReq);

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
                if (_targetQueue.Count <= 0) return null;
                tReqList = _targetQueue.ElementAt(0).Value.ElementAt(0).Value; // Get the next list of TargetRequests for the earliest Task
                _targetQueue.ElementAt(0).Value.RemoveAt(0); // Remove the top-most queue from the Task sorted list
                if (_targetQueue.ElementAt(0).Value.Count == 0) // Any more per target queues left in this Task?
                    _targetQueue.RemoveAt(0); // No, Remove this Task entry
                if (tReqList != null)
                    _requestCount -= tReqList.Count;  // Decrement the total controller queued request count
            }

            TQueuePriority workTQueue = null;
            if (tReqList != null)
                workTQueue = new TQueuePriority(this, tReqList);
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
        public TQueueControllerPriorityTU(MonitorControl mc, string name, Type workerType, TQueueControllerSettings tqSettings) :
            base(mc, name, workerType, tqSettings) { }

        public void Dispose()
        {
            if (_targetQueue.Count > 0)
                throw new ApplicationException(string.Format("{0} queue not empty at Dispose", this.GetType().Name));
            _targetQueue = null;
        }
    }


    //public class TQueuePriority : TQueueBase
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
    //    public TQueuePriority(TQueueControllerBase controller, ConcurrentQueue<TargetRequest> workQueue) : base(controller)
    //    {
    //        _workQueue = workQueue;  // Save the reference to our work queue
    //    }
    //}

}