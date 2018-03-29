using System;
using System.Data.SqlClient;

namespace CollectorCore
{   

    public class TQueueWorkerPersist : TQueueWorkerBase, IDisposable
    {

        protected RepProviderBase Repository; 

        //  The TQueueWorkerPersist class will persist the DataTable that was created when the TargetRequest 
        //  query was processed against the Target.  The data will be persisted in a database table in the Repository.
        //

        public override TReqReturnStatus ProcessTargetRequest(TargetRequest tReq)
        {
            try
            {
                //  Test for results that have returned rows
                //
                if ((tReq.ResultTable != null) && (tReq.ResultTable.Rows.Count > 0))
                {
                    //  Perform some validation checks on the result object
                    //
                    if (tReq.ResultSignature == null)
                        throw new ApplicationException("No result signatures for this TargetRequest");

                   



                }

                return TReqReturnStatus.Success;
            }

            catch (SqlException ex)
            {
                tReq.CaughtException =
                    new ApplicationException(
                        string.Format("TQueueWorkerPersist SqlException: {0} - {1}", tReq.Target.Name,
                            tReq.CurrentQueryText),
                        ex); // Save this exception

                for (Exception nex = ex; nex != null;)
                {
                    if (ex.Message.Contains("timeout period elapsed"))
                    {
                        return TReqReturnStatus.Failure | TReqReturnStatus.RequeueRequest;
                    }

                    nex = nex.InnerException; // If not found, check the inner exception
                }

                return TReqReturnStatus.Failure;
            }

            catch (Exception ex)
            {
                tReq.CaughtException =
                    new ApplicationException(
                        string.Format("TQueueWorkerPersist Exception: {0} - {1}",
                            tReq.Target.Name,
                            tReq.CurrentQueryText),
                        ex); // Save this exception
                return TReqReturnStatus.Failure;
            }
        }


        //
        //  Constructor
        //
        public TQueueWorkerPersist(MonitorControl mc, TQueueControllerBase tQueueCtl) :
            base(mc, tQueueCtl)
        {
            Repository = RepProviderBase.LoadRepProvider(mc, mc.RepProvider.GetType(), _mc.RepTarget);  // Instantiate a repository object
        }

        public void Dispose()
        {
            if (Repository != null)  // Cleanup and dispose of the repository object
            {
                Repository.Dispose();
                Repository = null;
            }
        }
    }

}
