using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace CollectorCore
{
    /// <summary>
    /// The TQueuePriority class will strongly prioritize requests from Tasks based on their start time.  TargetRequests from 
    /// Tasks started earlier will be preferred over requests submitted by Tasks started at a later time.
    /// </summary>

    public class TQueuePriority : TQueueBase,
                                  IDisposable
    {
        private int _requestCount = 0;

        // Queue structures
        //
        // Count of submitted TargetRequests per Target by Task
        private SortedList<int, SortedDictionary<int, int>> _queueSorter = new SortedList<int, SortedDictionary<int, int>>();  // 

        // List of queued TargetRequests by Target
        private SortedList<int, SortedDictionary<int,Queue<TargetRequest>>> _targetQueue = new SortedList<int, SortedDictionary<int, Queue<TargetRequest>>>();

        //
        //  Properties/Methods 
        //
        override public int RequestCount
        {
            get { return _requestCount; } // Count of queued TargetRequests
        }


        override public void EnqueueRequest(TargetRequest tReq, TimeSpan? delayTime = null)
        {
            lock (TQueueLock)
            {
                int runningSeq = tReq.RequestingTU.RunningSeq;  // Execution sequence value
                int targetCode = tReq.Target.Code;  // Save the Target Code

                //  Update the sorter entry
                //
                if (!_queueSorter.ContainsKey(tReq.RequestingTU.RunningSeq))
                    _queueSorter.Add(runningSeq, new SortedDictionary<int, int>()); // Add en entry for the Task              

                if (!_queueSorter[runningSeq].ContainsKey(targetCode))
                    _queueSorter[runningSeq].Add(targetCode, 0);  // Add entry for the target
                _queueSorter[runningSeq][targetCode] += 1;

                //  Add the request to the target queue
                if (!_targetQueue.ContainsKey(targetCode))
                    _targetQueue.Add(targetCode, new SortedDictionary<int, Queue<TargetRequest>>());
                if (!_targetQueue[targetCode].ContainsKey(runningSeq))
                    _targetQueue[targetCode].Add(runningSeq, new Queue<TargetRequest>());
                _targetQueue[targetCode][runningSeq].Enqueue(tReq);
            }
        }


        override public TargetRequest DequeueRequest()
        {
            TargetRequest tReq;

            lock (TQueueLock)
            {
                _tReqQueue.TryDequeue(out tReq);
            }
            return tReq;
        }


        //
        //  Constructors
        //
        public TQueuePriority(TQueueControllerBase controller, string queueName) : base(controller, queueName) { }

        public void Dispose()
        {
            if (RequestCount > 0)
                throw new ApplicationException("Queues are not empty");
        }
    }
}
