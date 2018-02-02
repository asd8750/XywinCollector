using System;
using System.Collections.Concurrent;

namespace CollectorCore
{
    /// <summary>
    /// The TQueueFIFO class is used to order TargetRequests in the order they were submitted.  Simple First-in, First-out.
    /// </summary>
    public class TQueueFIFO : TQueueBase, IDisposable
    {
 
        private readonly ConcurrentQueue<TargetRequest> _tReqQueue = new ConcurrentQueue<TargetRequest>();

        //
        //  Properties/Methods 
        //
        override public int RequestCount
        { get { return _tReqQueue.Count; } }


        override public TargetRequest DequeueRequest()
        {
            TargetRequest tReq;

            lock (TQueueLock)
            {
                _tReqQueue.TryDequeue(out tReq);
            }
            return tReq;
        }

        
         override public void EnqueueRequest(TargetRequest tReq, TimeSpan? delayTime = null)
        {
            _tReqQueue.Enqueue(tReq);
        }

        
        //
        //  Constructors
        //
        public TQueueFIFO(TQueueControllerBase controller, string queueName) : base (controller, queueName) { }

        public void Dispose()
        {
            if (RequestCount > 0)
                throw new ApplicationException("Queues are not empty");
        }
    }
}
