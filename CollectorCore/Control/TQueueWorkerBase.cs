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
        protected TQueueControllerBase _qController = null; // Reference to the controlling worker pool
        protected TQueueBase CurrentTQueueBase = null;
        public DateTime LastRequestTime = DateTime.Now; // Time when the last request was processed
 
        //  Queue worker methods
        //
        public void ProcessQueuedWork()
        {
            MyThread = Thread.CurrentThread;
            TReqReturnStatus lastReqStatus = TReqReturnStatus.Success;

            try
            {
                LastRequestTime = DateTime.Now; // Record our startup time
                while (_qController.StopAllWorkers == false)
                {
                    //  Look for the next TQueue with waiting requests
                    //
                    while (true)
                    {
                        TargetRequest tReq = null;

                        if ((_qController.Settings.IsThrottled) && (_mc.MemLimitReached))
                            break; // Exit the loop if throttling is enabled and mem pressure is high

                        //  We have a queue with requests
                        //
                        if ((CurrentTQueueBase = _qController.GetNextTQueue()) == null)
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
                                    _qController.SendRequestToNextStage(tReq); // Success - Move to the next state
                                }
                                else if (((lastReqStatus & TReqReturnStatus.RequeueRequest) ==
                                          TReqReturnStatus.RequeueRequest) &&
                                         (tReq.RequeueCount < _qController.Settings.MaxRequeueCount))
                                {
                                    ++tReq.RequeueCount; // Add to the requeue count
                                    CurrentTQueueBase.EnqueueRequest(tReq); // Requeue this request for another try
                                }
                                else
                                    _qController.SendRequestToCompletion(tReq);
                                tReq = null;


                                if ((lastReqStatus & TReqReturnStatus.StopLoop) ==
                                    TReqReturnStatus.StopLoop) // StopLoop - Exit the loop if needed
                                    break;

                                if ((_qController.Settings.IsThrottled) && (_mc.MemLimitReached))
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
                                _qController.SendRequestToCompletion(tReq);
                                LastRequestTime = DateTime.Now; // We have processed a request
                            }
                        }

                        //  Mark the group idle and then try requeuing the group.  That only works if the queued request count > 0
                        //
                        FinishTQueue(CurrentTQueueBase); // Perform any needed cleanup
                        lock (_qController.TQueueControlLock)
                        {
                            CurrentTQueueBase.Status = TQueueState.Idle; // Mark this group as idle
                            _qController.RequeueTQueueNoLock(CurrentTQueueBase);
                        }
                        CurrentTQueueBase = null;
                    }

                    //  when there is no work, sleep for a bit if it hasn't been too long since we did work
                    //
                    lock (_mc.SleepLock)
                    {
                        if (_mc.MemLimitReached) GC.Collect();
                        Monitor.Wait(_mc.SleepLock);
                        if ((DateTime.Now - LastRequestTime).TotalSeconds > _qController.Settings.MaxIdleTime)
                            if (_qController.ExistingTQueues.Count == 0)
                                break; // Stop the worker thread if it is idle too long
                    }
                }
            }

            finally
            {
                //  Shutdown this thread and cleanup - regardless of what happens
                //
                _qController.WorkerShutDown(this);
                _qController = null;
            }
        }


        //  Implementation specific methods
        //
        public virtual bool IsTargetOpen()
        {
            return true;
        }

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
            _qController = tQueueCtl;
        }

        public TQueueWorkerBase() {}
    }

}