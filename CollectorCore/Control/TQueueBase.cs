using System;
using System.Collections.Concurrent;


namespace CollectorCore
{
    /// <summary>
    /// The TQueueBase holds the pending TargetRequests that have been queued for the destined "target" object.
    /// TQueueBase uses a simple ConcurrentQueue object to handleTargetRequesr queuing and dequeuing.  This base class
    /// can be overridden if an alternate queue item ordering is needed and/or another object needs to be queued.
    /// </summary>
    public class TQueueBase : IDisposable
    {
        //  TQueue instance information
        //
        public string Name { get; private set; }

        public object DestinationObj { get; private set; }   // Destination object for all queued TargetRequests


        //  Queue processing information
        //
        public TQueueStatus Status = TQueueStatus.Idle;

        private TQueueControllerBase _controller;  // Reference to our TQueueController object
        private object TQueueLock = new object();   // TQueue lock object

        private readonly ConcurrentQueue<TargetRequest> _tReqQueue = new ConcurrentQueue<TargetRequest>();

        //
        //  Properties/Methods -- All should be overridden when customizing a derived class for other objects and
        //                        queuing methodologies
        //
        public virtual int RequestCount
        { get { return _tReqQueue.Count; } }

        public virtual TargetRequest DequeueRequest()
        {
            TargetRequest tReq;

            lock (TQueueLock)
            {
                _tReqQueue.TryDequeue(out tReq);
            }
            return tReq;
        }

        public virtual void EnqueueRequest(TargetRequest tReq)
        {
            _tReqQueue.Enqueue(tReq);
        }

        
        //
        //  Constructors
        //
        public TQueueBase(TQueueControllerBase controller, string groupName, object destObject)
        {
            Name = groupName;
            DestinationObj = destObject;
            _controller = controller;
        }

        public void Dispose()
        {
            if (RequestCount > 0)
                throw new ApplicationException("Queues are not empty");
            DestinationObj = null;
        }
    }
}
