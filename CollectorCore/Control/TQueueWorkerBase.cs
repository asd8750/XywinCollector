using System;
using System.Threading;

namespace CollectorCore
{

    /// <summary>
    /// The TQueueWorkerBase is instantiated in a separate thread to process TargetRequest objects queued to the specific 
    /// destined "target" object
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public class TQueueWorkerBase
    {
        public Thread MyThread = null; // Reference to this worker's thread entry     

        protected MonitorControl _mc;  // reference to the Monitorcontrol instance
        private TQueueControllerBase controller = null; // Reference to the controlling worker pool
        protected TQueueBase CurrentTQueueBase = null;
        public DateTime LastRequestTime = DateTime.Now; // Time when the last request was processed

        public TQueueControllerBase Controller { get => controller; protected set => controller = value; }

        //  Queue worker methods
        //
        public void ProcessQueuedWork()
        {
            MyThread = Thread.CurrentThread;
            TReqReturnStatus lastReqStatus = TReqReturnStatus.Success;

            try
            {
                LastRequestTime = DateTime.Now; // Record our startup time
                while (Controller.StopAllWorkers == false)
                {
                    //  Look for the next TQueue with waiting requests
                    //
                    while (true)
                    {
                        TargetRequest tReq = null;

                        if ((Controller.Settings.IsThrottled) && (_mc.MemLimitReached))
                            break; // Exit the loop if throttling is enabled and mem pressure is high

                        //  We have a queue with requests
                        //
                        if ((CurrentTQueueBase = Controller.GetNextTQueue()) == null)
                            break; // If no queues found with work, then exit this loop  

                        LastRequestTime = DateTime.Now; // Mark this step as work accomplished for timing (idle) purposes

                        lastReqStatus = PrepareTQueue(CurrentTQueueBase);

                        //  Process the all queued TargetRequest objects
                        //
                        if (lastReqStatus == TReqReturnStatus.Success)
                        {
                            while ((tReq = CurrentTQueueBase.DequeueRequest()) != null)
                            {
                                lastReqStatus = ProcessTargetRequest(tReq);
                                LastRequestTime = DateTime.Now; // We have processed a request

                                if (lastReqStatus == TReqReturnStatus.Success)
                                {
                                    Controller.SendRequestToNextStage(tReq); // Success - Move to the next state
                                }
                                else if (((lastReqStatus & TReqReturnStatus.RequeueRequest) ==
                                          TReqReturnStatus.RequeueRequest) &&
                                         (tReq.RequeueCount < Controller.Settings.MaxRequeueCount))
                                {
                                    ++tReq.RequeueCount; // Add to the requeue count
                                    CurrentTQueueBase.EnqueueRequest(tReq); // Requeue this request for another try
                                }
                                else
                                    Controller.SendRequestToCompletion(tReq);
                                tReq = null;


                                if ((lastReqStatus & TReqReturnStatus.StopLoop) ==
                                    TReqReturnStatus.StopLoop) // StopLoop - Exit the loop if needed
                                    break;

                                if ((Controller.Settings.IsThrottled) && (_mc.MemLimitReached))
                                    break; // Exit the loop if throttling is enabled and mem pressure is high

                                if (!IsTargetOpen()) break;
                            }
                        }

                        // After exiting the request processing loop -- check if all remaining requests should be disposed
                        //
                        if ((lastReqStatus & TReqReturnStatus.DisposeQueuedRequests) ==
                            TReqReturnStatus.DisposeQueuedRequests)
                        {
                            while ((tReq = CurrentTQueueBase.DequeueRequest()) != null)
                            {
                                Controller.SendRequestToCompletion(tReq);
                                LastRequestTime = DateTime.Now; // We have processed a request
                            }
                        }

                        //  Mark the group idle and then try requeuing the group.  That only works if the queued request count > 0
                        //
                        FinishTQueue(CurrentTQueueBase); // Perform any needed cleanup
                        lock (Controller.TQueueControlLock)
                        {
                            CurrentTQueueBase.Status = TQueueState.Idle; // Mark this group as idle
                            Controller.RequeueTQueue(CurrentTQueueBase);
                        }
                        CurrentTQueueBase = null;
                    }

                    //  when there is no work, sleep for a bit if it hasn't been too long since we did work
                    //
                    lock (_mc.SleepLock)
                    {
                        if (_mc.MemLimitReached) GC.Collect();
                        Monitor.Wait(_mc.SleepLock);
                        if ((DateTime.Now - LastRequestTime).TotalSeconds > Controller.Settings.MaxIdleTime)
                            if (Controller.QCount == 0)
                                break; // Stop the worker thread if it is idle too long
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


        //  Implementation specific methods
        //
        /// <summary>
        /// Determine if the target is open and ready for work
        /// </summary>
        /// <returns>true if open</returns>
        public virtual bool IsTargetOpen()
        {
            return true;
        }

        /// <summary>
        /// Perform any operations needed prior to processing requests from the TQueue
        /// </summary>
        /// <param name="tQueueBase">Reference to the TQueue</param>
        /// <returns>Return the Queue status</returns>
        public virtual TReqReturnStatus PrepareTQueue(TQueueBase tQueueBase)
        {
            throw new NotImplementedException();
        }

        public virtual TReqReturnStatus ProcessTargetRequest(TargetRequest tReq)
        {
            throw new NotImplementedException();
        }

        public virtual void FinishTQueue(TQueueBase tQueueBase)
        {
            throw new NotImplementedException();
        }

        public virtual void LogRequestException(TargetRequest tReq)
        {
            throw new NotImplementedException();
        }


        //  Constructors
        //
        public TQueueWorkerBase(MonitorControl mc, TQueueControllerBase tQueueCtl)
        {
            _mc = mc;
            Controller = tQueueCtl;
        }

        public TQueueWorkerBase() {}
    }

}