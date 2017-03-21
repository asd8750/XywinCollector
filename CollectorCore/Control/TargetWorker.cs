using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using AlgerSoftwareDesigns.AlgerLib;

namespace MonitorLib
{
    public class TargetWorkerPool
    {
        private MonitorControl _mc = null;
        private int _maxWorkerThreads = 0;

        //
        //  Perist worker information
        // 
        public bool StopWorkers = false;
        public List<Thread> TargetThreads = new List<Thread>();

        public int ActiveTargetThreads = 0;

        public object TargetQueueLock = new object();
        public ConcurrentQueue<Target> TargetQueue = new ConcurrentQueue<Target>();

        //  Request Queueing
        //
        public void EnqueueTargetRequest(TargetRequest tReq)
        {
            lock (TargetQueueLock)
            {
                Target trgt = tReq.DestTarget;
                if (!trgt.IsTargetUnreachable)
                {
                    tReq.MoveToNextStage(TargetRequestState.InTargetQueue);
                    trgt.TargetRequestQueue.Enqueue(tReq);
                    EnqueueTarget(trgt);
                }
                else
                {
                    tReq.MoveToNextStage(TargetRequestState.Complete);  // Dispose of request is target not reachable
                }
            }
        }

        public void EnqueueTarget(Target trgt)
        {
            if (trgt.TargetRequestQueue.Count > 0)
            {
                if (trgt.Status == TargetState.Idle)
                {
                    trgt.Status = TargetState.Waiting;
                    TargetQueue.Enqueue(trgt);
                    if (ActiveTargetThreads == TargetThreads.Count)
                        StartWorkerThread();
                }
            }
            else
            {
                if (trgt.Status != TargetState.Idle)
                    throw new ApplicationException("Status should be idle");
                trgt.Status = TargetState.Idle;
            }
            if (_mc.TargetCache[trgt.GetType().Name][trgt.Name].Status != trgt.Status)
                throw new ApplicationException("Target cache status does not match Target object");
        }

        private void StartWorkerThread()
        {
            if (TargetThreads.Count < _maxWorkerThreads)
            {
                TargetWorker newPWorker = new TargetWorker(this, _mc);
                Thread newThrd = new Thread(newPWorker.ProcessTargetQueue);
                newThrd.IsBackground = true;
                newThrd.Start();
                TargetThreads.Add(newThrd);
            }
        }

        private void StopWorkerThread()
        {
            ;
        }

        //
        //  Constructor
        //
        public TargetWorkerPool(MonitorControl mc, int maxThreads)
        {
            _mc = mc;
            _maxWorkerThreads = maxThreads;
        }
    }


    public class TargetWorker
    {
        private TargetWorkerPool _parentPool = null;
        private MonitorControl _mc;
        private DateTime _lastTreqProcessed = DateTime.Now;
        //private int _idleCount = 0;

        public void ProcessTargetQueue()
        {
            Interlocked.Increment(ref _parentPool.ActiveTargetThreads);

            while (!_parentPool.StopWorkers)
            {
                Target trgt = null;
                TargetRequest tReq = null;

                while (true) // Loop until there are no more targets
                {
                    lock (_parentPool.TargetQueueLock)
                    {
                        if (!_parentPool.TargetQueue.TryDequeue(out trgt))
                            break;
                    }

                    if (trgt.Status != TargetState.Waiting)
                        throw new ApplicationException("Target status must be 'Queued' when on the queue");

                    trgt.Status = TargetState.Running;
                    trgt.LastException = null;

                    if ((!_mc.MemLimitReached) || (_mc.PersistPool.QueryWaitQueue.Count == 0)) // Or nothing to persist
                    {
                        //  Prepare the target to accept queries
                        //
                        try
                        {
                            if (trgt.IsOpen)
                                throw new ApplicationException("Target is unexpectedly open");
                            trgt.Open();
                            if (!trgt.IsOpen)
                            {
                                if (trgt.OpenFailures < _mc.MConfig.MaxOpenAttempts)
                                    throw new ApplicationException("Target open timed out");
                                trgt.IsTargetUnreachable = true;
                            }

                            //  Process TargetRequests queued for this target 
                            //
                            while ((!_parentPool.StopWorkers) && (!_mc.MemLimitReached) && (!trgt.IsTargetUnreachable) && trgt.IsOpen)
                            {
                                //if (!trgt.IsOpen)
                                //    throw new ApplicationException("Target is unexpectedly closed");

                                if (!trgt.TargetRequestQueue.TryDequeue(out tReq))
                                    break;

                                _lastTreqProcessed = DateTime.Now;  // Make note that we have processed work

                                tReq.MoveToNextStage(TargetRequestState.Executing);
                                try
                                {
                                    trgt.ExecuteTargetRequest(tReq);    // Allow the provider specific Target code to execute the data query
                                    
                                    tReq.MoveToNextStage(TargetRequestState.InPersistQueue);
                                    _mc.PersistPool.EnqueueTargetRequest(tReq);
                                }
                                catch (Exception ex)
                                {
                                    trgt.LastException = ex;
                                    tReq.CaughtException = ex; // Capture the exception details
                                    tReq.MoveToNextStage(TargetRequestState.Complete);
                                }
                                finally
                                {
                                    tReq = null;
                                }
                            }

                        }
                        catch (Exception ex)
                        {
                            trgt.LastException = ex;
                        }
                        finally
                        {
                            if (trgt.IsOpen)
                                trgt.Close();
                        }

                    }

                    //  Work complete (hopefully), final check for work and check for more targets with work.
                    //
                    lock(_parentPool.TargetQueueLock)
                    {
                        if (trgt.IsTargetUnreachable)
                        {
                            while (trgt.TargetRequestQueue.TryDequeue(out tReq))    // If target is unreachable, dispose of all queued requests
                            {
                                tReq.CaughtException =
                                    new ApplicationException(
                                        string.Format("{0} {1} Unreachable: TargetRequest disposed ",
                                                      trgt.GetType().Name, trgt.Name), trgt.LastException);
                                tReq.MoveToNextStage(TargetRequestState.Complete);
                            }
                            tReq = null;
                        }

                        if (trgt.Status != TargetState.Running)
                            throw new ApplicationException("Target status should be Running at this point");
                        trgt.Status = TargetState.Idle;
                        if (trgt.TargetRequestQueue.Count > 0)
                            _parentPool.EnqueueTarget(trgt);
                    }

                }

                //if (DateTime.Now.AddMinutes(-5) > _lastTreqProcessed)   // Has this thread been idle too long?
                //{
                //    lock (_parentPool.TargetQueueLock)
                //    {
                //        _parentPool.TargetThreads.Remove(Thread.CurrentThread); // Remove this thread from the active pool
                //    }
                //    return;  // Exit and stop this thread
                //}

                lock (_mc.SleepLock)
                    Monitor.Wait(_mc.SleepLock);        // Wait for more work
            }

            Interlocked.Decrement(ref _parentPool.ActiveTargetThreads);
        }

        public TargetWorker(TargetWorkerPool pool, MonitorControl mc)
        {
            _parentPool = pool;
            _mc = mc;
        }
    }
}
