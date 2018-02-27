using System;
using System.Data;
using System.Data.SqlClient;

namespace CollectorCore
{   

    public class TQueueWorkerPersist : TQueueWorkerBase, IDisposable
    {
        protected RepDbControlBase RepControl = null;
         
        //  The TQueueWorkerPersist class will persist the DataTable that was created when the TargetRequest 
        //  query was processed against the Target.  The data will be persisted in a database table in the Repository.
        //
        public override TReqReturnStatus ProcessTargetRequest(TargetRequest tReq)
        {
            //TargetQueryBase trgtQuery;

            try
            {
                //  Test for results that have returned rows
                //
                if ((tReq.ResultTable != null) && (tReq.ResultTable.Rows.Count > 0))
                {
                    //trgtQuery = tReq.TargetQuery;
                    tReq.CurrentQueryText = "";

                    //  Perform some validation checks on the result object
                    //
                    if (tReq.ResultSignature == null)
                        throw new ApplicationException(
                            "No result signatures for this TargetRequest");


                    //TODO:
                    /*
                    //  Make sure we have a TableDef structure before calling for a persist
                    //
                    TaskTargetQueryContext tcqStatus = tReq.RequestingTU.ActiveRequestsByQuery[trgtQuery];
                    if (tcqStatus.TDef == null)
                    {
                        lock (trgtQuery.QueryLock)
                        {
                            tcqStatus.TDef = TableDef.FetchTableDef(_qController.MC,  trgtQuery); // Make sure we have a TableDef structure
                        }
                    }

                    //  Now go for tha actual persist action
                    //
                    switch (tcqStatus.TDef.PersistScope)
                    {
                        case TargetQueryPersistScope.Global:
                            tcqStatus.TDef.PersistQueryResult(RepControl, tReq);
                            break;

                        case TargetQueryPersistScope.Site:
                            tcqStatus.TDef.PersistQueryResult(RepControl, tReq);
                            break;
                    }
                    */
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
                        string.Format("TQueueWorkerPersist Exception: {0} - {1}", tReq.Target.Name,
                            tReq.CurrentQueryText),
                        ex); // Save this exception
                return TReqReturnStatus.Failure;
            }
        }


        //
        //  Constructor
        //
        public TQueueWorkerPersist(MonitorControl mc, TQueueControllerBase tQueueCtl) : 
            base(mc,tQueueCtl) { }

        public void Dispose()
        {
            if (RepControl != null)
            {
                RepControl.Dispose();
                RepControl = null;
            }
        }
    }

}
