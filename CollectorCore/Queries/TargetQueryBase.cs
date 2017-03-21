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

    //public enum TargetQuerySubmitAction
    //{
    //    Once = 0,
    //    Union,
    //    UnionAll,
    //    Separate
    //}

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
        public object QueryLock = new object();

        public ConfigQuery CnfQuery { get; private set; }

        public string Name
        {
            get { return CnfQuery.Name; }
        }

        public int Order
        {
            get { return CnfQuery.Order; }
        }

        public TaskPhase Phase
        {
            get { return CnfQuery.Phase; }
        }

        public string ProviderName
        {
            get { return CnfQuery.ProviderName; }
        }

        public string TargetList { get; set; }

        public string SchemaName
        {
            get { return CnfQuery.SchemaName; }
        }

        public string TableName
        {
            get { return CnfQuery.TableName; }
        }

        public string FullTableName
        {
            get { return CnfQuery.FullTableName; }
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
            TargetQueryBase newTrgtQry = (TargetQueryBase) Activator.CreateInstance(derivedType, new object[]{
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

        public virtual ResultSignature FetchResultSignature()
        {
            throw new ApplicationException("Method not implemented");
        }

        public virtual void SubmitQuery(TaskUnitBase tuBase, TargetBase trgt, DateTime captureTime, List<DvrGroupRow> trgtGrpRows)
        {
            string querySourceStr = CnfQuery.QueryText;

            List<PreLoadValueCollectionItem> preLoadedValues = new List<PreLoadValueCollectionItem>()
            {
                //TODO: 
                /*
                new PreLoadValueCollectionItem(){Name="[MC]", RowList=tuBase.MC.VcMonitorControl},
                new PreLoadValueCollectionItem(){Name="[Task]", RowList=tuBase.VcTask},
                new PreLoadValueCollectionItem(){Name="[Target]",RowList=trgtGrpRows}
                 */
            };

            using (TextSubstitution tsubQuery = new TextSubstitution(null /*tuBase.MC */, CnfQuery.QueryText, preLoadedValues)) //TODO:
            {
                tsubQuery.Generate(qryStr => { InitiateQueryToTarget(tuBase, trgt, qryStr, captureTime); });
            }
        }

        //  
        //  Build the TargetRequest object and submit it to the target for processing
        //
        public void InitiateQueryToTarget(TaskUnitBase tuBase, TargetBase trgt, string qrySourceStr, DateTime captureTime)
        {
            TargetRequest tReq = new TargetRequest(tuBase, this, trgt, qrySourceStr, captureTime);

            Interlocked.Increment(ref tuBase.Counts.CountSubmitted);

            //TaskTargetQueryContext ttqCtx = tuBase.ActiveRequestsByQuery.AddOrUpdate(this,
            //    new TaskTargetQueryContext(),
            //    (trgtQry, tqCtx) => tqCtx);

            //Interlocked.Increment(ref ttqCtx.CountActive);
            //Interlocked.Increment(ref ttqCtx.CountSubmitted);

            tReq.Target.SubmitQuery(tReq);
        }

        public void CompleteQueryToTarget(TargetRequest tReq)
        {
            /*
            TaskContext pwc = tReq.RequestingTU;

            TaskTargetQueryContext ttqCtx = pwc.ActiveRequestsByQuery[this];

            Interlocked.Increment(ref ttqCtx.CountCompleted);
            Interlocked.Decrement(ref ttqCtx.CountActive);

            Interlocked.Decrement(ref pwc.TotalActiveRequests);

            if (pwc.TotalActiveRequests == 0) 
                lock (pwc.MC.SleepLock)
                {
                    Monitor.PulseAll(pwc.MC.SleepLock);
                }
             */
        }


        // ===================================================================================
        //
        //  Constructors
        //
        public TargetQueryBase(MonitorControl mc, ConfigQuery cnfQry)
        {
            CnfQuery = cnfQry; // Save the ref to the parsed query config info

            //  Fetch/cache the associated TableDef object for persisting data
            //
            //SchemaName = mc.GetSchemaName(cnfQry.PersistScope);
            //TableName = mc.GetTableName(CnfQuery);

        }

        public TargetQueryBase()
        {
            TargetList = string.Empty;
        }
    }

}
