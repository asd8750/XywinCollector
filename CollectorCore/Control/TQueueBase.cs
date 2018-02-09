using System;
using System.Collections.Concurrent;

namespace CollectorCore
{

    public enum TQueueState
    {
        Idle = 0,  // No TargetRequests queued
        Queued = 1,  // TargetRequests queued and waiting for processing
        Running = 2  // Currently being processed
    }


    /// <summary>
    /// The TQueueBase holds the pending TargetRequests that have been queued for the destined "target" object.
    /// TQueueBase uses a simple ConcurrentQueue object to handleTargetRequesr queuing and dequeuing.  This base class
    /// can be overridden if an alternate queue item ordering is needed and/or another object needs to be queued.
    /// </summary>
    public class TQueueBase : IDisposable
    {
        //  TQueue instance information
        //
        public string QueueName { get; protected set; }

        public TQueueState Status = TQueueState.Idle;

        protected TQueueControllerBase Controller;  // Reference to our TQueueController object
        protected object TQueueLock = new object();   // TQueue lock object

        //public object DestinationObj { get; private set; }   // Destination object for all queued TargetRequests

        //  Queue processing information
        //
        private readonly ConcurrentQueue<TargetRequest> _tReqQueue = new ConcurrentQueue<TargetRequest>();

        //
        //  Properties/Methods -- All should be overridden when customizing a derived class for other objects and
        //                        queuing methodologies
        //
        /// <summary>
        /// Return the number ofo objects on the queue
        /// </summary>
        public virtual int RequestCount
        { get { throw new NotImplementedException();} }

        /// <summary>
        /// Remove tne next TargetRequest from the queue and return it to the caller.
        /// </summary>
        /// <returns>Reerence to the TargetRquest from the queue</returns>
        public virtual TargetRequest DequeueRequest()
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// Place the submitted TargetRequest onto the queue
        /// </summary>
        /// <param name="tReq">TargetRequest reference</param>
        /// <param name="delayTime">If not null, delay execution eligibility for this TargetRequest</param>
        public virtual void EnqueueRequest(TargetRequest tReq, TimeSpan? delayTime = null)
        {
            throw new NotImplementedException();
        }

        
        //
        //  Constructors
        //
        public TQueueBase(TQueueControllerBase controller, string queueName)
        {
            QueueName = queueName;
            Controller = controller;
        }

        public void Dispose()
        {
            if (RequestCount > 0)
                throw new ApplicationException("Queues are not empty");
        }
    }
}
