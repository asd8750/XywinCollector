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

        //public override object GetDestObject(TargetRequest tReq)
        //{
        //    return (string) _qObject;
        //}

        //public override string GetDestObjectName(TargetRequest tReq)
        //{
        //    return _qObject;
        //}

        public TQueueControllerCompletion(MonitorControl mc, string name, TQueueControllerSettings tqSettings)
            : base(mc, name, tqSettings) { }
    }


    public class TQueueWorkerCompletion : TQueueWorkerBase
    {
        public override bool IsTargetOpen()
        {
            return true;
        }

        public override TReqReturnStatus PrepareTQueue(TQueueBase tQueueBase)
        {
            return TReqReturnStatus.Success;
        }

        public override void FinishTQueue(TQueueBase tQueueBase) { }

        public override void LogRequestException(TargetRequest tReq) { }

        public override TReqReturnStatus ProcessTargetRequest(TargetRequest tReq)
        {
            tReq.CompleteRequest(); // Perform final TargetQuery completion tasks
            return TReqReturnStatus.Success;
        }

        public TQueueWorkerCompletion(TQueueControllerBase tQueueCtl) : base(tQueueCtl) { }
    }

}
