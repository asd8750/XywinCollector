using System;
using System.Text;
using System.Threading;

namespace CollectorCore
{

    public class TQueueWorkerCompletion : TQueueWorkerBase
    {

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

        public TQueueWorkerCompletion(MonitorControl mc, TQueueControllerBase tQueueCtl) : base(mc, tQueueCtl) { }
    }

}
