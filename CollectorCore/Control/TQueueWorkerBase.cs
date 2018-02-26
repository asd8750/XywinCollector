using System;
using System.Threading;

namespace CollectorCore
{

    [Flags]
    public enum TReqReturnStatus
    {
        Success = 0x00,
        Failure = 0x01,
        StopLoop = 0x02,
        RequeueRequest = 0x04,
        DisposeQueuedRequests = 0x08
    }


    /// <summary>
    /// The TQueueWorkerBase is instantiated in a separate thread to process TargetRequest objects queued to the specific 
    /// destined "target" object
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public class TQueueWorkerBase
    {
        public Thread MyThread = null; // Reference to this worker's thread entry     

        protected MonitorControl _mc; // reference to the Monitorcontrol instance
        private TQueueControllerBase controller = null; // Reference to the controlling worker pool
        protected TQueueBase CurrentTQueue = null;
        public DateTime LastRequestTime = DateTime.Now; // Time when the last request was processed

        public TQueueControllerBase Controller
        {
            get => controller;
            protected set => controller = value;
        }

        bool IsTReqStatus(TReqReturnStatus tReqStatus, TReqReturnStatus flag) => ((tReqStatus & flag) == flag);


        /// <summary>
        /// The ProcessQueuedWork method is the core of the TQueueWorker process that takes queued TargetRequest objects and 
        /// submits them in turn to the associated TQueueWorkerBase derived class to get processed.  Once processed
        /// the TQueueWorker returns a status along with any exception objects generated during worker processing.
        /// Depending on the reurned status, the TargetRequest is then passed to the next TQueueController in the 
        /// TQueueRequestPath directing this tasks requests.  On error, the request is passed directly to the
        /// last step in the TQueueRequestPath.  (i.e. Completion)
        /// 
        /// This method cannot be overridden.
        /// </summary>
        public void ProcessQueuedWork()
        {
            MyThread = Thread.CurrentThread;
            TReqReturnStatus lastReqStatus = TReqReturnStatus.Success;

            try
            {
                LastRequestTime = DateTime.Now; // Record our startup time
                while (Controller.StopAllWorkers == false)
                {
                    TargetRequest tReq = null;
                    while ((!Controller.Settings.IsThrottled || !_mc.MemLimitReached))
                    {

                        if ((CurrentTQueue = Controller.GetNextTQueue()) == null) //  Look for the next TQueue with waiting requests
                            break; // If no queues found with work, then exit this loop  

                        try
                        {
                            //  Process the all queued TargetRequest objects
                            //
                            lastReqStatus = PrepareTQueue(CurrentTQueue);
                            if (IsTReqStatus(lastReqStatus, TReqReturnStatus.Success))
                            {
                                while ((!Controller.Settings.IsThrottled || !_mc.MemLimitReached)
                                       && !IsTReqStatus(lastReqStatus, TReqReturnStatus.StopLoop))
                                {
                                    if ((tReq = CurrentTQueue.DequeueRequest()) != null)
                                    {
                                        lastReqStatus = PreProcessTargetRequest(tReq);
                                        if (lastReqStatus == TReqReturnStatus.Success)
                                        {
                                            lastReqStatus = ProcessTargetRequest(tReq);
                                            if (lastReqStatus == TReqReturnStatus.Success)
                                            {
                                                lastReqStatus = PostProcessTargetRequest(tReq);
                                            }
                                        }
                                        LastRequestTime = DateTime.Now; // We have processed a request

                                        //  Request comppleted -- Now evaluate the results
                                        //
                                        if (IsTReqStatus(lastReqStatus, TReqReturnStatus.Success)) 
                                        {
                                            Controller.SendRequestToNextStage(tReq); // Success - Move to the next state
                                            tReq = null;
                                        }
                                        else
                                        {
                                            if (IsTReqStatus(lastReqStatus, TReqReturnStatus.RequeueRequest) && 
                                                (tReq.RequeueCount < Controller.Settings.MaxRequeueCount))
                                            {
                                                ++tReq.RequeueCount; // Add to the requeue count
                                                CurrentTQueue.EnqueueRequest(tReq); // Requeue this request for another try
                                                tReq = null;
                                            }
                                            else if (IsTReqStatus(lastReqStatus, TReqReturnStatus.DisposeQueuedRequests))
                                            {
                                                do
                                                {
                                                    Controller.SendRequestToCompletion(tReq);
                                                } while ((tReq = CurrentTQueue.DequeueRequest()) != null);
                                                tReq = null;
                                                break;
                                            }
                                            else
                                                tReq = null;
                                        }
                                    }

                                }
                            }
                        }

                        catch (Exception ex)
                        {
                            // After exiting the request processing loop -- check if all remaining requests should be disposed
                            //
                            if (tReq != null)
                            {
                                if (tReq.CaughtException == null) tReq.CaughtException = ex;
                                Controller.SendRequestToCompletion(tReq);                              
                            }
                        }

                        finally
                        {
                            //  Mark the group idle and then try requeuing the group.  That only works if the queued request count > 0
                            //
                            Controller.RequeueTQueue(CurrentTQueue); // Requeue any requests still in the TQueue
                            FinishTQueue(CurrentTQueue); // Perform any needed TQueue cleanup
                            lock (Controller.TQueueControlLock)
                            {
                                CurrentTQueue.Status = TQueueState.Idle; // Mark this group as idle
                                Controller.RequeueTQueue(CurrentTQueue); // Requeue any unfinished requests
                            }

                            CurrentTQueue.Dispose(); //  Clean up and free the finished TQueue
                            CurrentTQueue = null;
                        }
                    }

                    if (_mc.MemLimitReached) GC.Collect();  // If we are tight on memory, call garbage collection

                    //  when there is no work, sleep for a bit if it hasn't been too long since we did work
                    //
                    if (Controller.QCount == 0)
                    {
                        lock (_mc.SleepLock)
                        {
                            //  Check for max idle worker idle time
                            //
                            if ((DateTime.Now - LastRequestTime).TotalSeconds > Controller.Settings.MaxIdleTime)
                                if (Controller.QCount == 0)
                                    break; // Stop the worker thread if it is idle too long
                            Monitor.Wait(_mc.SleepLock);
                        }
                    }
                }
            }

            finally
            {
                //  Shutdown this thread and cleanup - regardless of what happens
                //
                Controller.WorkerShutDown(this);
                Controller = null;
            }
        }


        // ===============================================================================================================
        //  Implementation specific methods  --  Override these methods as needed
        // ===============================================================================================================
        //

        /// <summary>
        /// Perform any actions needed to prepare the environment for processing this TargetRequest
        /// </summary>
        /// <param name="tReq">Reference to the queued TargetRequest</param>
        /// <returns>Result status from request processing (Enum TReqReturnStatus)</returns>
        public virtual TReqReturnStatus PreProcessTargetRequest(TargetRequest tReq)
        {
            return TReqReturnStatus.Success;
        }


        /// <summary>
        /// Perform any actions needed to process the request described in this TargetRequest
        /// </summary>
        /// <param name="tReq">Reference to the queued TargetRequest</param>
        /// <returns>Result status from request processing (Enum TReqReturnStatus)</returns>
        public virtual TReqReturnStatus ProcessTargetRequest(TargetRequest tReq)
        {
            throw new NotImplementedException();
        }


        /// <summary>
        /// Perform any actions needed to prepare the environment for processing this TargetRequest
        /// </summary>
        /// <param name="tReq">Reference to the queued TargetRequest</param>
        /// <returns>Result status from request processing (Enum TReqReturnStatus)</returns>
        public virtual TReqReturnStatus PostProcessTargetRequest(TargetRequest tReq)
        {
            return TReqReturnStatus.Success;
        }


        /// <summary>
        /// Perform any operations needed prior to processing requests from the TQueue
        /// </summary>
        /// <param name="tQueueBase">Reference to the TQueue</param>
        /// <returns>Return the Queue status</returns>
        public virtual TReqReturnStatus PrepareTQueue(TQueueBase tQueueBase)
        {
            return TReqReturnStatus.Success;
        }

        public virtual void FinishTQueue(TQueueBase tQueueBase) { }


        /// <summary>
        /// Log any exception rom this request
        /// </summary>
        /// <param name="tReq"></param>
        public virtual void LogRequestException(TargetRequest tReq)
        {
            throw new NotImplementedException();
        }


        // ===============================================================================================================
        //  Constructors
        // ===============================================================================================================
        public TQueueWorkerBase(MonitorControl mc, TQueueControllerBase tQueueCtl)
        {
            _mc = mc;
            Controller = tQueueCtl;
        }

        public TQueueWorkerBase() { }
    }

}