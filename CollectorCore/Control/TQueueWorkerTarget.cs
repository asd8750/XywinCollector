using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;

namespace CollectorCore
{
    //public class TQueueControllerTarget : TQueueControllerBase
    //{
    //    //public override TQueueWorkerBase GetNewWorkerInstance()
    //    //{
    //    //    return new TQueueWorkerTarget(this);    // Create an instance of our specific worker
    //    //}

    //    //public override object GetDestObject(TargetRequest tReq)
    //    //{
    //    //    return (TargetBase) tReq.Target;
    //    //}

    //    //public override string GetDestObjectName(TargetRequest tReq)
    //    //{
    //    //    return tReq.Target.Name;
    //    //}

    //    public TQueueControllerTarget(MonitorControl mc)
    //        : base(mc) { }
    //}


    public class TQueueWorkerTarget : TQueueWorkerBase
    {

        public override TReqReturnStatus PrepareTQueue(TQueueBase tQueueBase)
        {
            TargetBase currentTarget = (TargetBase) tQueueBase.DestinationObj;

            if (currentTarget.IsOpen)
                throw new ApplicationException("Target is unexpectedly open");
            currentTarget.Open();
            if (!currentTarget.IsOpen)
            {
                if (currentTarget.OpenFailures < _mc.MConfig.MaxOpenAttempts)
                    return TReqReturnStatus.Failure;
                currentTarget.IsTargetUnreachable = true;
                return TReqReturnStatus.DisposeQueuedRequests | TReqReturnStatus.Failure;
            }

            return TReqReturnStatus.Success;
        }

        public override void FinishTQueue(TQueueBase tQueueBase)
        {
            TargetBase currentTarget = (TargetBase) tQueueBase.DestinationObj;
            if (currentTarget != null)
            {
                currentTarget.Close();
            }
        }

        public override bool IsTargetOpen()
        {
            TargetBase currentTarget = (TargetBase) CurrentTQueue.DestinationObj;
            return currentTarget.IsOpen;
        }

        public override TReqReturnStatus ProcessTargetRequest(TargetRequest tReq) 
        {
            TReqReturnStatus finalStatus; // = TReqReturnStatus.Failure;

            try
            {
                tReq.Target.ExecuteTargetRequest(tReq); // Allow the provider specific Target code to execute the data query
                finalStatus = TReqReturnStatus.Success;
            }

            catch (Exception ex)
            {
                tReq.CaughtException = ex; // Capture the exception details
                tReq.Target.LastException = ex;
                finalStatus = TReqReturnStatus.Failure;
            }
                  
            return finalStatus;
        }

        //
        //  Log any exception from the last execution
        //
        public override void LogRequestException(TargetRequest tReq)
        {
            throw new NotImplementedException();
        }


        //
        //  Constructor
        //
        public TQueueWorkerTarget(MonitorControl mc, TQueueControllerBase tQueueCtl) : base(mc, tQueueCtl) { }
    }
}
