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
        public override TargetRequest DequeueRequest()
        {
            TargetRequest tReq = null;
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
        public TQueueControllerFIFO(MonitorControl mc, string name, Type workerType, TQueueControllerSettings tqSettings) :
            base(mc, name, workerType, tqSettings) { }

        public void Dispose()
        {
            if (!_requestQueue.IsEmpty)
                throw new ApplicationException("TQueueControllerFIFO queue not empty at Dispose");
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
        public TQueueFIFO(TQueueControllerBase controller) : base(controller) { }
    }

}