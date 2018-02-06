using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;

namespace CollectorCore
{
    public class TQueueControllerTarget : TQueueControllerBase
    {
        public override TQueueWorkerBase GetNewWorkerInstance()
        {
            return new TQueueWorkerTarget(this);    // Create an instance of our specific worker
        }

        //public override object GetDestObject(TargetRequest tReq)
        //{
        //    return (TargetBase) tReq.Target;
        //}

        //public override string GetDestObjectName(TargetRequest tReq)
        //{
        //    return tReq.Target.Name;
        //}

        public TQueueControllerTarget(MonitorControl mc)
            : base(mc) { }
    }


    public class TQueueWorkerTarget : TQueueWorkerBase
    {

        public override TQueueTaskCompletionStatus PrepareTQueue(TQueueBase tQueueBase)
        {
            TargetBase currentTarget = (TargetBase) tQueueBase.DestinationObj;

            if (currentTarget.IsOpen)
                throw new ApplicationException("Target is unexpectedly open");
            currentTarget.Open();
            if (!currentTarget.IsOpen)
            {
                if (currentTarget.OpenFailures < _qController.MC.MConfig.MaxOpenAttempts)
                    return TQueueTaskCompletionStatus.Failure;
                currentTarget.IsTargetUnreachable = true;
                return TQueueTaskCompletionStatus.DisposeQueuedRequests | TQueueTaskCompletionStatus.Failure;
            }

            return TQueueTaskCompletionStatus.Success;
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
            TargetBase currentTarget = (TargetBase) CurrentTQueueBase.DestinationObj;
            return currentTarget.IsOpen;
        }

        public override TQueueTaskCompletionStatus ProcessTargetRequest(TargetRequest tReq) 
        {
            TQueueTaskCompletionStatus finalStatus; // = TQueueTaskCompletionStatus.Failure;

            try
            {
                tReq.Target.ExecuteTargetRequest(tReq); // Allow the provider specific Target code to execute the data query
                finalStatus = TQueueTaskCompletionStatus.Success;
            }

            catch (Exception ex)
            {
                tReq.CaughtException = ex; // Capture the exception details
                tReq.Target.LastException = ex;
                finalStatus = TQueueTaskCompletionStatus.Failure;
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
        public TQueueWorkerTarget(TQueueControllerBase tQueueCtl) : base(tQueueCtl) { }
    }
}
