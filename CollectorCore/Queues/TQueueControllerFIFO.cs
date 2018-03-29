using System;
using System.Collections.Concurrent;

namespace CollectorCore
{

    /// <summary>
    /// The TQueueControllerFIFO class holds queued TargetRequests in a single simple first-in, first-out queue.
    /// </summary>
    public class TQueueControllerFIFO : TQueueControllerBase, IDisposable
    {
        private  ConcurrentQueue<TargetRequest> _requestQueue = new ConcurrentQueue<TargetRequest>();


        // ==================================================================================================
        //  
        //  TargetRequest queue management methods
        //
        // ==================================================================================================
        public override int QCount => _requestQueue.Count;

        //  
        //  Enqueue the supplied TargetRequest to the proper TQueue for processing
        //
        public override void EnqueueRequest(TargetRequest tReq, TimeSpan? delayTime = null)
        {
            _requestQueue.Enqueue(tReq); // Add this request to the queue
        }

        //  
        //  Dequeue an entry from the main queue
        //
        public override TargetRequest DequeueRequest(bool peek = false)
        {
            TargetRequest tReq = null;
            if (peek)
                _requestQueue.TryPeek(out tReq); // Attempt to peek the next request
            else
                _requestQueue.TryDequeue(out tReq); // Attempt to dequeue the next request

            return tReq;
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
            TQueueBase queueBaseWithWork = null;
            if (QCount > 0)
                queueBaseWithWork = new TQueueFIFO(this);
            return queueBaseWithWork;
        }

        //
        //  For the FIFO TQueue - We do not need to requeue anything since the TQueue is a direct passthru 
        //  into the main TQueueController queue
        //
        public override void ReleaseTQueue(TQueueBase srcTQ, TimeSpan? delayTime = null)
        { }


        //
        //  Constructors
        // 
        public TQueueControllerFIFO(MonitorControl mc, string name, Type workerType, TQueueControllerSettings tqSettings) :
            base(mc, name, workerType, tqSettings) { }

        public void Dispose()
        {
            if (!_requestQueue.IsEmpty)
                throw new ApplicationException(string.Format("{0} queue not empty at Dispose", this.GetType().Name));
            _requestQueue = null;
        }
    }


    public class TQueueFIFO : TQueueBase
    {
        //  For the FIFO - Get queue count directly from the TQueueController
        //
        public override int RequestCount => Controller.QCount;

        //
        //  For the FIFO - Dequeue requests directly from the TQueueController
        //
        public override TargetRequest DequeueRequest(bool peek = false)
        {
            return Controller.DequeueRequest(peek); // In FIFO, the controller holds the only queue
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
        public TQueueFIFO(TQueueControllerBase controller) : base(controller) { }
    }

}