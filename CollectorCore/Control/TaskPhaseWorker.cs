using System;
using System.Collections.Generic;

using System.Linq;
using System.Threading;

namespace CollectorCore
{
    //public class TaskPhaseWorker : IDisposable
    //{
    //    //
    //    //  ExecutePhase  --  Execute all queries and methods associated with this phase.
    //    //
    //    //public void ExecutePhase(TaskContext tCtx, TaskPhase currentPhase, DateTime captureTime, DataTable vTrgtList)
    //    public void ExecutePhase(TaskUnit tuBase, TaskPhase currentPhase, DateTime captureTime)
    //    {
    //        DateTime phaseStartTime = DateTime.Now; // Phase start time

    //        if (tuBase.Counts.CountSubmitted != 0)
    //            throw new ApplicationException("ExecutePhase: Non-zero CountSubmitted at start");
    //        //tuBase.TotalActiveRequests = 0;

    //        //
    //        //  Enclose the phase actions within a try/catch structure
    //        //
    //        //try
    //        //{
    //        //    //  Get the list of queries that are configured for the current phase 
    //        //    //
    //        //    var phaseQueries = tuBase.TrgtQueryList.Where(p => p.Phase == currentPhase).ToList();
    //        //    if (phaseQueries.Count <= 0) return; // Return if no queries configured for this phase

    //        //    //  Use the Query "Order" attribute to separate the queries into different groups by "Order" value. 
    //        //    //  Then submit/persist each "Order" query group separately.
    //        //    //  
    //        //    var orderQueryGroups = phaseQueries.Select(p => p.Order).OrderBy(p => p).Distinct().ToList();

    //        //    foreach (int orderLevel in orderQueryGroups)
    //        //    {
    //        //        List<TargetQueryBase> phaseQueriesByOrder = phaseQueries.Where(p => p.Order == orderLevel).ToList();
    //        //        // Create a fresh activity tracker for this phase
    //        //        //tCtx.ActiveRequestsByQuery = new Dictionary<TargetQueryBase, TaskTargetQueryContext>();

    //        //        //
    //        //        //  Step - Loop through each TargetQueryBase objects in the query list
    //        //        //
    //        //        foreach (TargetQueryBase trgtQry in phaseQueriesByOrder)
    //        //        {
    //        //            //  Prepare the query progress status object
    //        //            //
    //        //            // TODO: Move query status block into the TargetQueryBase
    //        //            //
    //        //            TaskTargetQueryContext tqCtx = new TaskTargetQueryContext()
    //        //            {
    //        //                TargetQuery = trgtQry
    //        //            };
    //        //            //tCtx.ActiveRequestsByQuery.Add(trgtQry, tqCtx); // Add  new entry for this query
    //        //            string iListName = (!string.IsNullOrEmpty(trgtQry.TargetList)) ? trgtQry.TargetList : tuBase.InfoListName;

    //        //            InfoList defInfoList = InfoList.CreateInfoList(tuBase.MC, tuBase.Name, iListName);

    //        //            lock (tuBase.MC.MCDbConn.RepDbLock)
    //        //            {
    //        //                defInfoList.FillValueCollection(tuBase.MC.MCDbConn);
    //        //            }     

    //        //            //  Now pass the query to the collection of targets
    //        //            //
    //        //            //DataTable vtrgtList = defInfoList.ValueCollection;
    //        //            using (DvrGroupList trgtList = new DvrGroupList("[Target]", defInfoList.ValueCollection))
    //        //            {
    //        //                foreach (List<DvrGroupRow> trgtGrpRows in trgtList.ByGroup(trgtList.ColumnNames.GetRange(0,1).ToList()))  // TODO: add InfoList
    //        //                {
    //        //                    string firstGroupKey = trgtList.ColumnNames[0];
    //        //                    TargetBase trgt = TargetBase.CreateTarget(tuBase.MC, trgtQry.ProviderName, 
    //        //                        trgtGrpRows[0][firstGroupKey].ToString(), null);  // Target name is the first column in the first row
    //        //                    trgtQry.SubmitQuery(tuBase, trgt, captureTime, trgtGrpRows);
    //        //                }
    //        //            }
    //        //            tqCtx.Closed = true; // No more targets for this query during this phase
    //        //        }

    //        //        while (tuBase.TotalActiveRequests > 0)
    //        //            // Wait here until all the outstanding queries requests are satisfied
    //        //            lock (tuBase.MC.SleepLock)
    //        //            {
    //        //                Monitor.Wait(tuBase.MC.SleepLock);
    //        //            }
    //        //    }

    //        //    //  This phase/order is complete
    //        //    //
    //        //    foreach (TargetQueryBase tTrgtQry in tuBase.ActiveRequestsByQuery.Keys.ToList())
    //        //    {
    //        //        TaskTargetQueryContext ttqc = tuBase.ActiveRequestsByQuery[tTrgtQry];
    //        //        if (ttqc.CountActive > 0)
    //        //            throw new ApplicationException(
    //        //                string.Format("TaskPhaseWorker: Phase/Order completion: Query '{0}' has {1} requests active",
    //        //                    tTrgtQry.Name, ttqc.CountActive));
    //        //        //tCtx.ActiveRequestsByQuery[tTrgtQry].TargetQuery = null;
    //        //        //tCtx.ActiveRequestsByQuery.Remove(tTrgtQry);
    //        //    }

    //        //    RepCache.StorePhaseCompletion // Log this completion
    //        //        (tuBase,
    //        //            currentPhase.ToString(),
    //        //            1,
    //        //            captureTime,
    //        //            phaseStartTime,
    //        //            DateTime.Now);
    //        //}
    //        //catch (Exception ex)
    //        //{
    //        //    tuBase.Exception = ex; // Capture the last global exception
    //        //    SerializableException serEx = new SerializableException(tuBase.Exception);

    //        //    RepCache.StorePhaseCompletion
    //        //        (tuBase,
    //        //            currentPhase.ToString(),
    //        //            1,
    //        //            captureTime,
    //        //            phaseStartTime,
    //        //            DateTime.Now,
    //        //            serEx.SerializedXML);
    //        //    throw new ApplicationException("TaskPhaseWorker: Captured exception",
    //        //        ex);
    //        //}
    //        //finally
    //        //{
    //        //    ; // TODO: Release task temporary items
    //        //}
    //    }

    //    //
    //    //  Constructors
    //    //
    //    public TaskPhaseWorker() {}

    //    public void Dispose()
    //    {
    //        ;
    //    }
    //}
}