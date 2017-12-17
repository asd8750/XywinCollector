using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;

namespace CollectorCore
{
    // ================================================================================================================
    //
    //  Enumerations
    //
    // ================================================================================================================

    public enum TargetQueryPersistScope
    {
        Unknown = 0,
        Phase = 5, // Temporary - Visible only during this task phase
        Task = 4, // Temporary - Visible only to this task

        Site = 2, // Permanent - Visible to only this site
        Global = 1 // Permanent - Visible to all sites
    }


    public class TargetQueryBase
    {
        // ================================================================================================================
        //
        //  Properties
        //
        // ================================================================================================================

        //
        //  Query Properties
        //
        public MonitorControl MC { get; protected set; }

        public ConfigQuery CnfQuery { get; private set; }


        //public string FullTableName
        //{
        //    get { return CnfQuery.FullTableName; }
        //}

        public virtual Type TargetType
        {
            get { return typeof(TargetBase); } // Return the type of TargetBase variant that is associated with this TargetQuery
        }

        // ================================================================================================================
        //
        //  Static Methods
        //
        // ================================================================================================================
        //

        public static TargetQueryBase CreateTargetQuery(MonitorControl mc, ConfigQuery cnfQuery)
        {
            //
            //  Determine the query type provider
            //
            Type derivedType = mc.ModMgr.GetDerivedClassType("TargetQueryBase", cnfQuery.ProviderName);
            if (derivedType == null)
                throw new ApplicationException(string.Format("Unknown TargetQuery type -> {0}", cnfQuery.ProviderName));

            //
            //  Now create the TargetQuery object
            //
            TargetQueryBase newTrgtQry = (TargetQueryBase) Activator.CreateInstance(derivedType,
                new object[]{
                    mc,
                    cnfQuery
                }); // Instantiate the QueryBase derived object

            return newTrgtQry;
        }


        // ================================================================================================================
        //
        //  Methods 
        //
        // ================================================================================================================

        public virtual TargetBase GetTarget(List<DvrGroupRow> trgtGrpRows, string[] colNames = null)
        {

            TargetBase trgt = TargetBase.GetTarget(MC, this.TargetType, trgtGrpRows, colNames);
            return trgt;
        }

        public virtual void SubmitRequest(TargetRequest tReq, TargetBase trgt = null)
        {
            tReq.Target.SubmitQuery(tReq);
        }



        //public virtual ResultSignature FetchResultSignature()
        //{
        //    throw new ApplicationException("Method not implemented");
        //}

        //public virtual void SubmitQuery(TaskUnit tskU, DateTime captureTime, List<DvrGroupRow> trgtGrpRows) { }

        //public virtual void SubmitQuery(TaskUnit tuBase, TargetBase trgt, DateTime captureTime, List<DvrGroupRow> trgtGrpRows)
        //{
        //    string querySourceStr = CnfQuery.QueryText;

        //    List<PreLoadValueCollectionItem> preLoadedValues = new List<PreLoadValueCollectionItem>()
        //    {
        //        //TODO: 
        //        /*
        //        new PreLoadValueCollectionItem(){Name="[MC]", RowList=tuBase.MC.VcMonitorControl},
        //        new PreLoadValueCollectionItem(){Name="[Task]", RowList=tuBase.VcTask},
        //        new PreLoadValueCollectionItem(){Name="[Target]",RowList=trgtGrpRows}
        //         */
        //    };

        //    using (TextSubstitution tsubQuery = new TextSubstitution(null /*tuBase.MC */, CnfQuery.QueryText, preLoadedValues)) //TODO:
        //    {
        //        tsubQuery.Generate(qryStr => { InitiateQueryToTarget(tuBase, trgt, qryStr, captureTime); });
        //    }
        //}

        //  
        //  Build the TargetRequest object and submit it to the target for processing
        //
        //public void InitiateQueryToTarget(TaskUnit tskU, TargetBase trgt, string qrySourceStr, DateTime captureTime)
        //{
        //    TargetRequest tReq = new TargetRequest(tskU, trgt, qrySourceStr, captureTime);

        //    //Interlocked.Increment(ref tskU.Counts.CountSubmitted);

        //    //TaskTargetQueryContext ttqCtx = tuBase.ActiveRequestsByQuery.AddOrUpdate(this,
        //    //    new TaskTargetQueryContext(),
        //    //    (trgtQry, tqCtx) => tqCtx);

        //    //Interlocked.Increment(ref ttqCtx.CountActive);
        //    //Interlocked.Increment(ref ttqCtx.CountSubmitted);

        //    tReq.Target.SubmitQuery(tReq);
        //}

        //public void CompleteQueryToTarget(TargetRequest tReq)
        //{
        //    /*
        //    TaskContext pwc = tReq.RequestingTU;

        //    TaskTargetQueryContext ttqCtx = pwc.ActiveRequestsByQuery[this];

        //    Interlocked.Increment(ref ttqCtx.CountCompleted);
        //    Interlocked.Decrement(ref ttqCtx.CountActive);

        //    Interlocked.Decrement(ref pwc.TotalActiveRequests);

        //    if (pwc.TotalActiveRequests == 0) 
        //        lock (pwc.MC.SleepLock)
        //        {
        //            Monitor.PulseAll(pwc.MC.SleepLock);
        //        }
        //     */
        //}


        // ===================================================================================
        //
        //  Constructors
        //
        public TargetQueryBase(MonitorControl mc, ConfigQuery cnfQry)
        {
            CnfQuery = cnfQry; // Save the ref to the parsed query config info
            MC = mc;
        }

        public TargetQueryBase() { }
    }

}
