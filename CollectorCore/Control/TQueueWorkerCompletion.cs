using System;
using System.Text;
using System.Threading;

namespace CollectorCore
{
    public class TQueueControllerCompletion : TQueueControllerBase
    {
        private string _qObject = "Completion";

        public override TQueueWorkerBase GetNewWorkerInstance()
        {
            return new TQueueWorkerCompletion(this); // No worker needed
        }

        public override object GetDestObject(TargetRequest tReq)
        {
            return (string) _qObject;
        }

        public override string GetDestObjectName(TargetRequest tReq)
        {
            return _qObject;
        }

        public TQueueControllerCompletion()
            : base() { }
    }


    public class TQueueWorkerCompletion : TQueueWorkerBase
    {
        public override bool IsTargetOpen()
        {
            return true;
        }

        public override TQueueTaskCompletionStatus PrepareTQueue(TQueue tQueue)
        {
            return TQueueTaskCompletionStatus.Success;
        }

        public override void FinishTQueue(TQueue tQueue) { }

        public override void LogRequestException(TargetRequest tReq) { }

        public override TQueueTaskCompletionStatus ProcessTargetRequest(TargetRequest tReq)
        {
            tReq.TargetQuery.CompleteQueryToTarget(tReq); // Perform final TargetQuery completion tasks
            RepCache.StoreLoggingRequestException(tReq); // Store any captured exceptions to the logging table
            tReq.CloseRequest(); //  Release all resources tied to the TargetRequest

            return TQueueTaskCompletionStatus.Success;
        }

        public TQueueWorkerCompletion(TQueueControllerBase tQueueCtl) : base(tQueueCtl) { }
    }

}
