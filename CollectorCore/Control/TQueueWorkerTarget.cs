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
        protected TargetConnectionBase CurrentTargetConn = null;  // Reference to a TargetConnectionBase derived object for our data source


        public override TReqReturnStatus ProcessTargetRequest(TargetRequest tReq) 
        {
            TReqReturnStatus finalStatus; // = TReqReturnStatus.Failure;

            try
            {
                //  First step: make sure the target is available and open
                //
                if (CurrentTarget == null)
                {
                    CurrentTarget = tReq.Target; // Make this request's target our current
                    if (CurrentTargetConn != null)
                        throw new ApplicationException("Non-null TargetConnect when noTarget reference present");
                }
                if (CurrentTarget.Name != tReq.Target.Name)
                {
                    if ((CurrentTargetConn != null) && CurrentTargetConn.IsOpen)
                    {
                        CurrentTargetConn.Close(); // Close the old Target
                        CurrentTargetConn.Dispose();
                        CurrentTargetConn = null;
                    }
                    CurrentTarget = tReq.Target; // Get the reference to this requests target
                }
                if (CurrentTargetConn == null)
                    CurrentTargetConn = CurrentTarget.CreateTargetConnection();
                if (!CurrentTargetConn.IsOpen) // If the target is not open, try to open it
                    CurrentTargetConn.Open();

                //  Next step: invoke the implementation specific request processing method
                //
                CurrentTargetConn.ExecuteTargetRequest(tReq); // Allow the provider specific Target code to execute the data query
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
            CurrentTargetConn = null;
        }
    }
}
