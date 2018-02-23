using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading;

namespace CollectorCore
{    //public class TQueueControllerPersist : TQueueControllerBase
    //{
    //    //public override TQueueWorkerBase GetNewWorkerInstance()
    //    //{
    //    //    return new TQueueWorkerPersist(this); // Create an instance of our specific worker
    //    //}

    //    //public override object GetDestObject(TargetRequest tReq)
    //    //{
    //    //    //return tReq.RequestingContext.ActiveRequestsByQuery[tReq.TargetQuery].TDef;
    //    //    return tReq.RequestingTU.CnfQry; //TODO: tReq.RequestingTU.ActiveRequestsByQuery[tReq.TargetQuery].TargetQuery;
    //    //}

    //    //public override string GetDestObjectName(TargetRequest tReq)
    //    //{
    //    //    //return tReq.RequestingContext.ActiveRequestsByQuery[tReq.TargetQuery].TDef.FullTableName;
    //    //    return tReq.RequestingTU.CnfQry.FullTableName; //TODO: tReq.RequestingTU.ActiveRequestsByQuery[tReq.TargetQuery].TargetQuery.FullTableName;
    //    //}

    //    public TQueueControllerPersist(MonitorControl mc, string name, Type workerType, TQueueControllerSettings tqSettings)
    //        : base(mc, name, workerType, tqSettings) { }
    //}



    public class TQueueWorkerPersist : TQueueWorkerBase, IDisposable
    {
        protected RepDbControlBase RepControl = null;

        public override bool IsTargetOpen()
        {
            if (RepControl != null)
                if (RepControl.DbConn.State == ConnectionState.Open)
                    return true;
            return false;
        }

        public override TReqReturnStatus PrepareTQueue(TQueueBase tQueueBase)
        {
            if (RepControl != null)
                throw new ApplicationException("PrepareTQueue: connRep SqlConnection should be null");
            RepControl = RepDbControlBase.CreateRepDbControl(_mc, _mc.MConfig.RepoSettings.ProviderName);
        
            try
            {
                RepControl.Open();
                return TReqReturnStatus.Success;
            }
            catch (SqlException ex)
            {
                //TODO: Log repository open failure
            }
            return TReqReturnStatus.Failure;
        }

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


        public override void FinishTQueue(TQueueBase tQueueBase)
        {
            if (RepControl != null)
            {
                if (RepControl.DbConn.State != ConnectionState.Closed)
                    RepControl.Close();

                RepControl.Dispose();
                RepControl = null;
            }
        }

        public override void LogRequestException(TargetRequest tReq)
        {
            throw new NotImplementedException();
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
