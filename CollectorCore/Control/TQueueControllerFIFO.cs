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

        public override int QCount
        {
            get => _requestQueue.Count;
        }

        //  
        //  Enqueue the supplied TargetRequest to the proper TQueue for processing
        //
        override public void EnqueueRequest(TargetRequest tReq, TimeSpan? delayTime = null)
        {
            _requestQueue.Enqueue(tReq); // Add this request to the queue
        }

      

        // ==================================================================================================
        //  
        //  TQUEUE queue management methods
        //
        // ==================================================================================================
        //
        //  Requeue the TQueue back to the ControllerQueue for reprocessing all attached TargetRequests
        //



        //
        //  Get the next TQueue that has TargetRequests ready for processing
        //
        public TQueueBase GetNextTQueue()
        {
            TQueueBase queueBaseWithWork = new TQueueFIFO(this);
            return queueBaseWithWork;
        }



        //
        //  Constructors
        // 
        public TQueueControllerFIFO(MonitorControl mc, string name, Type workerType, TQueueControllerSettings tqSettings) :
            base(mc, name, workerType, tqSettings) { }

    }


    public class TQueueFIFO : TQueueBase
    {
        public override TargetRequest DequeueRequest()
        {
            return Controller.DequeueRequest(); // In FIFO, the controller holds the only queue
        }

        public TQueueFIFO(TQueueControllerBase controller) : base(controller)
        {
        }
    }



}