using System;
using System.Collections.Concurrent;

namespace CollectorCore
{
    /// <summary>
    /// The TQueueFIFO class is used to order TargetRequests in the order they were submitted.  Simple First-in, First-out.
    /// </summary>
    public class TQueueFIFO_Alt : TQueueBase, IDisposable
    {
 
        private readonly ConcurrentQueue<TargetRequest> _tReqQueue = new ConcurrentQueue<TargetRequest>();

        //
        //  Properties/Methods 
        //
        public override int RequestCount
        { get { return _tReqQueue.Count; } }


        public override TargetRequest DequeueRequest()
        {
            TargetRequest tReq;

            lock (TQueueLock)
            {
                _tReqQueue.TryDequeue(out tReq);
            }
            return tReq;
        }


        public override void EnqueueRequest(TargetRequest tReq, TimeSpan? delayTime = null)
        {
            _tReqQueue.Enqueue(tReq);
        }


        //
        //  Constructors
        //
        public TQueueFIFO_Alt(TQueueControllerBase controller, string queueName) : base (controller, queueName) { }

        public void Dispose()
        {
            if (RequestCount > 0)
                throw new ApplicationException("Queues are not empty");
        }
    }

}
