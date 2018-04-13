using System;
using System.Data.SqlClient;

namespace CollectorCore
{   

    public class TQueueWorkerPersist : TQueueWorkerBase, IDisposable
    {

        protected RepProviderBase Repository;
        protected TableDef PersistingTableDef = null;


        //  The TQueueWorkerPersist class will persist the DataTable that was created when the TargetRequest 
        //  query was processed against the Target.  The data will be persisted in a database table in the Repository.
        //


        public override void PreprocessTQueue(TQueueBase tQueue)
        {
            TargetRequest tReq = tQueue.DequeueRequest(true); //  Get an earlier look at the first queue entry in the TQueue
            if (tReq == null) return;  // Return if no items

            PersistingTableDef = tReq.RequestingTU.RepTableDef;  // Get the TableDef frorm the TaskUnit
            PersistingTableDef.Open(Repository);   // Open the TableDef
        }


        public override TReqReturnStatus PreProcessTargetRequest(TargetRequest tReq)
        {
            return TReqReturnStatus.Success;
        }


        public override TReqReturnStatus ProcessTargetRequest(TargetRequest tReq)
        {
            try
            {
                //  Perform some validation checks on the result object
                //
                if ((tReq.ResultTable == null) || (tReq.ResultTable.Rows.Count <= 0))
                    return TReqReturnStatus.Success;  // Null or zero rows

                if (tReq.ResultSignature == null)
                    throw new ApplicationException("No result signatures for this TargetRequest");

                //  Now write the data to the repository table
                //
                PersistingTableDef.WriteData(Repository, tReq);


                return TReqReturnStatus.Success;
            }

            catch (SqlException ex)
            {
                tReq.CaughtException =
                    new ApplicationException(
                        string.Format("TQueueWorkerPersist SqlException: {0} - {1}",
                            tReq.Target.Name,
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
            Repository = RepProviderBase.LoadRepProvider(mc);  // Instantiate a repository object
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
