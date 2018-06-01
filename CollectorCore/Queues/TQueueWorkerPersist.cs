using System;
using System.Collections.Generic;
using System.Data.SqlClient;

namespace CollectorCore
{

    public class TQueueWorkerPersist : TQueueWorkerBase,
                                       IDisposable
    {
        //  Instance properties
        //
        protected RepProviderBase Repository;
        protected TableDef PersistingTableDef = null;

        //  The TQueueWorkerPersist class will persist the DataTable that was created when the TargetRequest 
        //  query was processed against the Target.  The data will be persisted in a database table in the Repository.
        //


        // ==========================================================================================
        //
        //  Class override methods
        //
        // =========================================================================================

        public override void PreprocessTQueue(TQueueBase tQueue)
        {
            TargetRequest tReq = tQueue.DequeueRequest(true); //  Get an earlier look at the first queue entry in the TQueue
            if (tReq == null) return; // Return if no items

            PersistingTableDef = tReq.RequestingTU.RepTableDef; // Get the TableDef frorm the TaskUnit
            PersistingTableDef.OpenWrite(Repository); // Open the TableDef
        }


        public override TReqReturnStatus PreProcessTargetRequest(TargetRequest tReq)
        {
            if (PersistingTableDef.Status != TableDefStatus.Receiving) { }


            return TReqReturnStatus.Success;
        }


        public override TReqReturnStatus ProcessTargetRequest(TargetRequest tReq)
        {
            try
            {
                //  Perform some validation checks on the result object
                //
                if ((tReq.ResultTable == null) || (tReq.ResultTable.Rows.Count <= 0))
                    return TReqReturnStatus.Success; // Null or zero rows

                if (tReq.ResultSignature == null)
                    throw new ApplicationException("No result signatures for this TargetRequest");

                //  Make sure the table is ready for data insert
                //
                if (PersistingTableDef.Status != TableDefStatus.Writeable)
                {

                }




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


        // ==========================================================================================
        //
        //  Derived class specific methods
        //
        // ==========================================================================================

        public void PrepareOutputTable()
        {
            //  Determine the repository table name
            //
            TableDefPersistScope pType = tdStep.TCnfQuery.PersistScope; // Get the query's specified persist scope
            Dictionary<string, string> nameParts = TableNameParts(this, pType);
            RepTableDef = TableDef.GetTableDef(TRun.MC, nameParts["SchemaName"], nameParts["TableName"], tdStep.TCnfQuery); // Request the TableDef object

            //  Set any end of processing tasks for this table
            //
            switch (pType)
            {
                case TableDefPersistScope.Global:
                case TableDefPersistScope.Site:
                    nameParts = TableNameParts(this, TableDefPersistScope.Staging);
                    RepStagingTableDef = TableDef.GetTableDef(TRun.MC, nameParts["SchemaName"], nameParts["TableName"], tdStep.TCnfQuery); // Request the TableDef object
                    TUQueuedTasks.AddCompletionTask(new QueuedTask(RepStagingTableDef.Completion_StagingTable, RepTableDef, RepStagingTableDef, this));
                    break;

                case TableDefPersistScope.Task:
                    TUQueuedTasks.AddCompletionTask(new QueuedTask(RepTableDef.CompletionDropTable, RepTableDef));
                    break;
            }

        }


        // ==========================================================================================
        //
        //  Constructor
        //
        // ==========================================================================================
        public TQueueWorkerPersist(MonitorControl mc, TQueueControllerBase tQueueCtl) :
            base(mc, tQueueCtl)
        {
            Repository = RepProviderBase.LoadRepProvider(mc); // Instantiate a repository object
        }

        public void Dispose()
        {
            if (Repository != null) // Cleanup and dispose of the repository object
            {
                Repository.Dispose();
                Repository = null;
            }
        }
    }

}
