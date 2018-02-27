using System;
using System.Text;
using System.Threading;

namespace CollectorCore
{

    public class TQueueWorkerCompletion : TQueueWorkerBase
    {

        //  The Completion worker must execute the TargetRequest CompleteRequest method for each queued object.
        //  This will notify the submitting Task that the request has completed.
        //
        public override TReqReturnStatus ProcessTargetRequest(TargetRequest tReq)
        {
            tReq.CompleteRequest(); // Perform final TargetQuery completion tasks
            return TReqReturnStatus.Success;
        }

        public TQueueWorkerCompletion(MonitorControl mc, TQueueControllerBase tQueueCtl) : base(mc, tQueueCtl) { }
    }

}
