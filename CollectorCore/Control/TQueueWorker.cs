using System;
using System.Threading;

namespace MonitorLib
{

    /// <summary>
    /// The TQueueWorker is instantiated in a separate thread to process TargetRequest objects queued to the specific 
    /// destined "target" object
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public class TQueueWorker
    {
        public Thread MyThread = null; // Reference to this worker's thread entry     

        protected TQueueController _qController = null; // Reference to the controlling worker pool
        protected TQueue currentTQueue = null;
        public DateTime LastRequestTime = DateTime.Now; // Time when the last request was processed

        //  Queue worker methods
        //
        public void ProcessQueuedWork()
        {
            MyThread = Thread.CurrentThread;
            TQueueTaskCompletionStatus lastReqStatus = TQueueTaskCompletionStatus.Success;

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

                        if ((_qController.Throttle) && (_qController.MC.MemLimitReached))
                            break;  // Exit the loop if throttling is enabled and mem pressure is high

                        //  We have a queue with requests
                        //
                        if ((currentTQueue = _qController.GetNextTQueue()) == null) 
                            break ; // If no queues found with work, then exit this loop  

                        LastRequestTime = DateTime.Now; // Mark this step as work accomplished for timing (idle) purposes

                        lastReqStatus = PrepareTQueue(currentTQueue);

                        //  Process the all queued TargetRequest objects
                        //
                        if (lastReqStatus == TQueueTaskCompletionStatus.Success)
                        {
                            while ((tReq = currentTQueue.DequeueRequest()) != null)
                            {
                                lastReqStatus = ProcessTargetRequest(tReq);
                                LastRequestTime = DateTime.Now; // We have processed a request

                                if (lastReqStatus == TQueueTaskCompletionStatus.Success)
                                {
                                    _qController.MoveRequestToNextStage(tReq); // Success - Move to the next state
                                }
                                else if (((lastReqStatus & TQueueTaskCompletionStatus.RequeueRequest) ==
                                          TQueueTaskCompletionStatus.RequeueRequest) &&
                                         (tReq.RequeueCount < _qController.MaxRequeueCount))
                                {
                                    ++tReq.RequeueCount; // Add to the requeue count
                                    currentTQueue.EnqueueRequest(tReq); // Requeue this request for another try
                                }
                                else
                                    _qController.RequestCompletion(tReq);
                                tReq = null;


                                if ((lastReqStatus & TQueueTaskCompletionStatus.StopLoop) ==
                                    TQueueTaskCompletionStatus.StopLoop) // StopLoop - Exit the loop if needed
                                    break;

                                if ((_qController.Throttle) && (_qController.MC.MemLimitReached))
                                    break; // Exit the loop if throttling is enabled and mem pressure is high

                                if (!IsTargetOpen()) break;
                            }
                        }

                        // After exiting the request processing loop -- check if all remaining requests should be disposed
                        //
                        if ((lastReqStatus & TQueueTaskCompletionStatus.DisposeQueuedRequests) ==
                            TQueueTaskCompletionStatus.DisposeQueuedRequests)
                        {
                            while ((tReq = currentTQueue.DequeueRequest()) != null)
                            {
                                _qController.RequestCompletion(tReq);
                                LastRequestTime = DateTime.Now; // We have processed a request
                            }
                        }

                        //  Mark the group idle and then try requeuing the group.  That only works if the queued request count > 0
                        //
                        FinishTQueue(currentTQueue); // Perform any needed cleanup
                        lock (_qController.TQueueControlLock)
                        {
                            currentTQueue.Status = TQueueStatus.Idle; // Mark this group as idle
                            _qController.RequeueTQueueNoLock(currentTQueue);
                        }
                        currentTQueue = null;
                    }

                    //  when there is no work, sleep for a bit if it hasn't been too long since we did work
                    //
                    lock (_qController.MC.SleepLock)
                    {
                        if (_qController.MC.MemLimitReached) GC.Collect();
                        Monitor.Wait(_qController.MC.SleepLock);
                        if ((DateTime.Now - LastRequestTime).TotalSeconds > _qController.MaxIdleTime)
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
        public virtual TQueueTaskCompletionStatus PrepareTQueue(TQueue tQueue)
        {
            throw new NotImplementedException();
        }

        public virtual bool IsTargetOpen()
        {
            return true;
        }

        public virtual TQueueTaskCompletionStatus ProcessTargetRequest(TargetRequest tReq)
        {
            throw new NotImplementedException();
        }

        public virtual void FinishTQueue(TQueue tQueue)
        {
            throw new NotImplementedException();
        }

        public virtual void LogRequestException(TargetRequest tReq)
        {
            throw new NotImplementedException();
        }


        //  Constructors
        //
        public TQueueWorker(TQueueController tQueueCtl)
        {
            _qController = tQueueCtl;
        }

        public TQueueWorker()
        {
        }
    }

}