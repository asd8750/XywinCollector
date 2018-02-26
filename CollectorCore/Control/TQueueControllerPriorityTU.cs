using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace CollectorCore
{

    /// <summary>
    /// The TQueueControllerFIFO class will prioritize requests based on their submitting Task start time.
    /// Requests from earlier Tasks are processed sooner than requests from Tasks that started later.
    /// </summary>
    public class TQueueControllerPriorityTU : TQueueControllerBase, IDisposable
    {
        private int _requestCount = 0;

        // Queue structures
        //
        // Count of submitted TargetRequests per Target by Task
        private SortedList<int, SortedDictionary<int, int>> _queueSorter = new SortedList<int, SortedDictionary<int, int>>();  // 

        // List of queued TargetRequests by Target
        private SortedList<int, SortedDictionary<int, Queue<TargetRequest>>> _targetQueue = new SortedList<int, SortedDictionary<int, Queue<TargetRequest>>>();


        // ==================================================================================================
        //  
        //  TargetRequest queue management methods
        //
        // ==================================================================================================
        public override int QCount => _requestQueue.Count;

        //  
        //  Enqueue the supplied TargetRequest to the proper TQueue for processing
        //
        override public void EnqueueRequest(TargetRequest tReq, TimeSpan? delayTime = null)
        {
            lock (tqControllerLock)
            {
                int runningSeq = tReq.RequestingTU.RunningSeq;  // Execution sequence value
                int targetCode = tReq.Target.Code;  // Save the Target Code

                //  Update the sorter entry
                //
                if (!_queueSorter.ContainsKey(tReq.RequestingTU.RunningSeq))
                    _queueSorter.Add(runningSeq, new SortedDictionary<int, int>()); // Add en entry for the Task              

                if (!_queueSorter[runningSeq].ContainsKey(targetCode))
                    _queueSorter[runningSeq].Add(targetCode, 0);  // Add entry for the target
                _queueSorter[runningSeq][targetCode] += 1;

                //  Add the request to the target queue
                if (!_targetQueue.ContainsKey(targetCode))
                    _targetQueue.Add(targetCode, new SortedDictionary<int, Queue<TargetRequest>>());
                if (!_targetQueue[targetCode].ContainsKey(runningSeq))
                    _targetQueue[targetCode].Add(runningSeq, new Queue<TargetRequest>());
                _targetQueue[targetCode][runningSeq].Enqueue(tReq);
            }
        }

        //  
        //  Dequeue an entry from the main queue
        //
        //public override TargetRequest DequeueRequest()
        //{
        //    TargetRequest tReq = null;
        //    _requestQueue.TryDequeue(out tReq); // Attempt to dequeue the next request
        //    return tReq;
        //}


        // ==================================================================================================
        //  
        //  TQUEUE queue management methods
        //
        // ==================================================================================================
        //
        //  For the FIFO TQueue - Only return a TQueue if there are items on the TQueueController queue
        //
        public TQueueBase GetNextTQueue()
        {
            TQueueBase queueBaseWithWork = null;
            if (QCount > 0)
                queueBaseWithWork = new TQueueFIFO(this);
            return queueBaseWithWork;
        }

        //
        //  For the FIFO TQueue - We do not need to requeue anything since the TQueue is a direct passthru 
        //  into the main TQueueController queue
        //
        public override void RequeueTQueue(TQueueBase srcTQ) { }


        //
        //  Constructors
        // 
        public TQueueControllerPriorityTU(MonitorControl mc, string name, Type workerType, TQueueControllerSettings tqSettings) :
            base(mc, name, workerType, tqSettings) { }

        public void Dispose()
        {
            if (!_requestQueue.IsEmpty)
                throw new ApplicationException("TQueueControllerFIFO queue not empty at Dispose");
            _requestQueue = null;
        }
    }


    public class TQueuePriorityTU : TQueueBase
    {
        //  For the FIFO - Get queue count directly from the TQueueController
        //
        public override int RequestCount => Controller.QCount;

        //
        //  For the FIFO - Dequeue requests directly from the TQueueController
        //
        public override TargetRequest DequeueRequest()
        {
            return Controller.DequeueRequest(); // In FIFO, the controller holds the only queue
        }

        //  
        //  For the FIFO - Enqueue the supplied TargetRequest to the Controller queue
        //
        public override void EnqueueRequest(TargetRequest tReq, TimeSpan? delayTime = null)
        {
            Controller.EnqueueRequest(tReq, delayTime); // Add this request to the queue
        }

        //  Constructor
        //
        public TQueuePriorityTU(TQueueControllerBase controller) : base(controller) { }
    }

}