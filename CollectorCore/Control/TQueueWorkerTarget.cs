using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;

namespace CollectorCore
{

    public class TQueueWorkerTarget : TQueueWorkerBase
    {
        protected TargetBase CurrentTarget { get; set; }  // Reference to any open Target


        //    public override TReqReturnStatus PrepareTQueue(TQueueBase tQueueBase)
        //    {
        //        TargetBase currentTarget = (TargetBase) tQueueBase.DestinationObj;

        //        if (currentTarget.IsOpen)
        //            throw new ApplicationException("Target is unexpectedly open");
        //        currentTarget.Open();
        //        if (!currentTarget.IsOpen)
        //        {
        //            if (currentTarget.OpenFailures < _mc.MConfig.MaxOpenAttempts)
        //                return TReqReturnStatus.Failure;
        //            currentTarget.IsTargetUnreachable = true;
        //            return TReqReturnStatus.DisposeQueuedRequests | TReqReturnStatus.Failure;
        //        }

        //        return TReqReturnStatus.Success;
        //    }

        //public override void FinishTQueue(TQueueBase tQueueBase)
        //{
        //    TargetBase currentTarget = (TargetBase) tQueueBase.DestinationObj;
        //    if (currentTarget != null)
        //    {
        //        currentTarget.Close();
        //    }
        //}

        //public override bool IsTargetOpen()
        //{
        //    TargetBase currentTarget = (TargetBase) CurrentTQueue.DestinationObj;
        //    return currentTarget.IsOpen;
        //}

        public override TReqReturnStatus PreProcessTargetRequest(TargetRequest tReq)
        {
            try
            {
                if (CurrentTarget == null) CurrentTarget = tReq.Target; // Make this request's target our current
                if (CurrentTarget.Name == tReq.Target.Name)
                {
                    if (!CurrentTarget.IsOpen)  // If the target is not open, try to open it
                        return CurrentTarget.Open();
                }
                else
                {
                    if (CurrentTarget.IsOpen) CurrentTarget.Close();  // Close the old Target
                    return CurrentTarget.Open();
                }
                return TReqReturnStatus.Success;  // Already open
            }
            catch (Exception e)
            {
                tReq.CaughtException = e;
                return TReqReturnStatus.Failure;
            }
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
        //public override void LogRequestException(TargetRequest tReq)
        //{
        //    throw new NotImplementedException();
        //}


        //
        //  Constructor
        //
        public TQueueWorkerTarget(MonitorControl mc, TQueueControllerBase tQueueCtl) : base(mc, tQueueCtl)
        {
            CurrentTarget = null;  // Ensure the Target reference is null
        }
    }
}
