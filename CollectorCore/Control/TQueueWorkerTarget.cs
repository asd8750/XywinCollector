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


        //public override TReqReturnStatus PreProcessTargetRequest(TargetRequest tReq)
        //{
        //    try
        //    {
        //        if (CurrentTarget == null) CurrentTarget = tReq.Target; // Make this request's target our current
        //        if (CurrentTarget.Name == tReq.Target.Name)
        //        {
        //            if (!CurrentTarget.IsOpen)  // If the target is not open, try to open it
        //                return CurrentTarget.Open();
        //        }
        //        else
        //        {
        //            if (CurrentTarget.IsOpen) CurrentTarget.Close();  // Close the old Target
        //            return CurrentTarget.Open();
        //        }
        //        return TReqReturnStatus.Success;  // Already open
        //    }
        //    catch (Exception e)
        //    {
        //        tReq.CaughtException = e;
        //        return TReqReturnStatus.Failure;
        //    }
        //}


        public override TReqReturnStatus ProcessTargetRequest(TargetRequest tReq) 
        {
            TReqReturnStatus finalStatus; // = TReqReturnStatus.Failure;

            try
            {
                //  First step: make sure the target is available and open
                //
                if (CurrentTarget == null) CurrentTarget = tReq.Target; // Make this request's target our current
                if (CurrentTarget.Name != tReq.Target.Name)
                {
                    if (CurrentTarget.IsOpen) CurrentTarget.Close(); // Close the old Target
                    CurrentTarget = tReq.Target; // Get the reference to this requests target
                }
                if (!CurrentTarget.IsOpen) // If the target is not open, try to open it
                    CurrentTarget.Open();

                //  Next step: invoke the implementation specific request processing method
                //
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
        //  Constructor
        //
        public TQueueWorkerTarget(MonitorControl mc, TQueueControllerBase tQueueCtl) : base(mc, tQueueCtl)
        {
            CurrentTarget = null;  // Ensure the Target reference is null
        }
    }
}
