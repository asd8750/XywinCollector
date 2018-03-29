using System;
using System.Collections.Concurrent;


namespace CollectorCore
{

    public class TQueuePriority : TQueueBase
    {
        private ConcurrentQueue<TargetRequest> _workQueue = new ConcurrentQueue<TargetRequest>();

        //  For the FIFO - Get queue count directly from the TQueueController
        //
        public override int RequestCount => _workQueue.Count;

        //
        //  For the FIFO - Dequeue requests directly from the TQueueController
        //
        public override TargetRequest DequeueRequest(bool peek = false)
        {
            TargetRequest tReq = null;
            if (peek)
                _workQueue.TryPeek(out tReq);
            else
                _workQueue.TryDequeue(out tReq);
            return tReq; // In FIFO, the controller holds the only queue
        }

        //  
        //  For the FIFO - Enqueue the supplied TargetRequest to the Controller queue
        //
        public override void EnqueueRequest(TargetRequest tReq, TimeSpan? delayTime = null)
        {
            _workQueue.Enqueue(tReq); // Add this request to the queue
        }

        //  Constructor
        //
        public TQueuePriority(TQueueControllerBase controller, ConcurrentQueue<TargetRequest> workQueue) : base(controller)
        {
            _workQueue = workQueue;  // Save the reference to our work queue
        }
    }
}
