using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace CollectorCore
{

    // ================================================================================================================
    //
    //  Enumerations
    //
    // ================================================================================================================
    public enum TableDefStatus
    {
        Initialized = 0,
        Opening,
        NotPersisted,
        Persisting,
        Persisted,
        Receiving,
        Closed,
        Finished
    }


    public enum TableDefPersistScope
    {
        Unknown = 0, // Unknown - Load as error

        Staging = 10, // Staging - Visible while data is bulk loading during the TaskUnit execution
        Session = 6, // Session - visible only during this execution session
        Phase = 5, // Temporary - Visible only during this task phase
        Task = 4, // Temporary - Visible only to this task

        Site = 2, // Permanent - Visible to only this site
        Global = 1 // Permanent - Visible to all sites
    }

    //  Event Handling Event Args
    //
    //public class TableDefCompletionEventArgs : EventArgs
    //{
    //    public DateTime TimeReached { get; set; }
    //}


    /// <summary>
    /// 
    /// </summary>
    public class TableDef
    {

        // =========================================================================================
        //
        //  Static Methods
        //
        // =========================================================================================
        //public static TableDef GetTableDef(TaskUnit tUnit, TableDefPersistScope? persistType = null)
        //{
        //    //  Validate the parameters
        //    //
        //    if (tUnit == null)
        //        throw new ApplicationException("Null tUnit supplied to GetTableDef"); // Validate the arguments

        //    MonitorControl mc = tUnit.TRun.MC;

        //    //  Determine the repository table name
        //    //
        //    TableDefPersistScope pType = persistType ?? tUnit.CnfQry.PersistScope; // Get the query's specified persist scope
        //    Dictionary<string, string> nameParts = TableNameParts(tUnit, pType);

        //    TableDef tDef = GetTableDef(mc, nameParts["SchemaName"], nameParts["TableName"], tUnit.CnfQry);  // Request the TableDef object

        //    return tDef;
        //}


        public static TableDef GetTableDef(MonitorControl mc, string schemaName, string tableName, ConfigQuery cnfQry = null)
        {
            //  Select the proper repository TableDef derived class
            //
            //Type derivedType = mc.ModMgr.GetDerivedClassType("TableDef", mc.MConfig.RepoSettings.ProviderName);
            //if (derivedType == null)
            //    throw new ApplicationException(string.Format("Unknown TableDef type -> {0}", mc.MConfig.RepoSettings.ProviderName));

            //  Instantiate the TableDef object
            //
            TableDef tDef = (TableDef)mc.GetCachedObject("Repository",  // was "TableDef"
                $"[{schemaName}].[{tableName}]",  // Full table name
                () =>
                    {
                    TableDef newTableDef = new TableDef(schemaName, tableName, cnfQry);
                        //(TableDef)Activator.CreateInstance(derivedType,
                        //    new object[]{
                        //        schemaName,
                        //        tableName,
                        //        cnfQry,
                        //    }); // Instantiate the QueryBase derived object

                    return newTableDef;
                    });
            return tDef;
        }




        ///// <summary>
        ///// Generate the repository table name based on the given TaskUnit and any optional persist type.
        ///// </summary>
        ///// <param name="tUnit">TaskUNit associated with this query table</param>
        ///// <param name="persistType">(Optional) Override persistance scopr</param>
        ///// <returns>Returns a Dictionary with "SchemaName', "TableName" and "FullTableName"</returns>
        //public static Dictionary<string, string> TableNameParts(TaskUnit tUnit, TableDefPersistScope? persistType = null)
        //{
        //    string schemaName = ""; // Returned schema name
        //    string tableName = ""; // Returned table nameVi

        //    TableDefPersistScope pType = persistType ?? tUnit.CnfQry.PersistScope; // Get the query's specified persist scope
        //    switch (pType) // Use supplied persistScope over query configured value
        //    {
        //        case TableDefPersistScope.Global:
        //            schemaName = "Global";
        //            tableName = tUnit.CnfQry.TableName;
        //            break;

        //        case TableDefPersistScope.Site:
        //            schemaName = tUnit.TRun.MC.Site; // Get the site name
        //            tableName = tUnit.CnfQry.TableName;
        //            break;

        //        case TableDefPersistScope.Session:
        //            schemaName = tUnit.TRun.MC.Site; // Get the site name
        //            tableName = string.Format("{0}@Session_{1}",
        //                tUnit.CnfQry.TableName,
        //                DateTime.Now.ToShortDateString());
        //            break; //TODO: Replace with session ID

        //        case TableDefPersistScope.Staging:
        //        case TableDefPersistScope.Task:
        //        case TableDefPersistScope.Phase:
        //            schemaName = tUnit.TRun.MC.Site; // Get the site name
        //            tableName = string.Format("{0}@{1}_{2}",
        //                tUnit.CnfQry.TableName,
        //                pType.ToString(),
        //                tUnit.TRun.Seq);
        //            break;

        //        default:
        //            throw new ApplicationException("Unknown TableDefPersistScope given");
        //    }

        //    return new Dictionary<string, string>{
        //        { "SchemaName", schemaName },
        //        { "TableName", tableName },
        //        { "FullTableName", string.Format("[{0}].[{1}]", schemaName, tableName) }
        //    }; // Return a list of table name parts
        //}


        // =========================================================================================
        //
        //  Instance Properties
        //
        // =========================================================================================

        private object TableLock = new object(); // Object used just for locks

        //
        //  Names
        //
        public string TableName { get; private set; }
        public string SchemaName { get; private set; }
        public string FullTableName => string.Format("[{0}].[{1}]", SchemaName, TableName);

        //
        //  Configuration 
        //
        public ConfigQuery CnfQuery { get; private set; } // Reference to the ConfigQuery associated with TargetQuery.  Used to create table
        public ResultSignature TableSig { get; private set; } // Data column signature of this table

        public TableDef Staging = null;  // null or reference to Staging TableDef
        


        //
        //  TableDef Status
        //
        public TableDefStatus Status = TableDefStatus.Initialized; // start in Initialized state
        public bool JustCreated { get; protected set; }   // True if the repository contains this table
        public int WriteCount { get; protected set; }
        


        //
        //  Index properties
        //
        public int IndexCount => CnfQuery.Indexes.Count;

        public ConfigQueryIndex TableIndex(int iIndex) => CnfQuery.Indexes[iIndex];

        public ConfigQueryIndex TableIndex(string iName)
        {
            int iIndex =
                CnfQuery.Indexes
                        .Select((item, idx) => new{ Item = item, Index = idx })
                        .First(x => String.Compare(x.Item.Name, iName, StringComparison.OrdinalIgnoreCase) == 0)
                        .Index;
            return TableIndex(iIndex);
        }

 


        // =========================================================================================
        //
        //  Instance Methods
        //
        // =========================================================================================

        private bool IsFirstOrWait(TableDefStatus firstStatus, TableDefStatus waitStatus)
        {
            lock (TableLock)
            {
                if (Status == firstStatus) // We are the first if "firstStatus" is present
                {
                    Status = waitStatus; // Set to "waitStatus" for subsequent callers
                    return true;
                }
            }

            while (Status == waitStatus)
            {
                lock (TableLock)
                {
                    Monitor.Wait(TableLock, new TimeSpan(0, 0, 0, 0, 250)); // Wait a quarter second
                    Monitor.PulseAll(TableLock);
                }
            }

            return false; // Subsequent callers receive th false status
        }



        /// <summary>
        /// Check the repository for existance of this table.  If it exists, retrieve the signature and 
        /// merge it into the TableDef skeletin signature.
        /// </summary>
        public bool Open(RepProviderBase repository)
        {
            bool persisted = false;

            //  The first thread to open the table will proceed to the main portion of this method.  Subsequent
            //  caller threads will be held in a lock/wait/pule loop until the table finishes opening.  After that,
            //  this method returns 'true'
            //
            if (!IsFirstOrWait(TableDefStatus.Initialized, TableDefStatus.Opening))
                return true;  // Return with open table

            //  Build the initial table signature from the system columns specified in the query
            //
            TableSig = new ResultSignature();  // Add a blank signature
            foreach (ResultSignatureCol sysCol in CnfQuery.SysColumns.Where(sc => sc.SysCol != null).Select(sc => sc.SysCol))
            {
                ResultSignatureCol newCol = sysCol.Copy();  // Shallow copy the object
                newCol.IsSystemCol = true;
                TableSig.AddColumn(newCol);
            }

            //  First check for an existing persisted table in the repository.  Return a reference to the table ResultSignature
            //  object if the table exists.  No table, return null and we will use the skeleton signature from the ConfigQuery.
            //
            ResultSignature curSig = repository.TableExists(SchemaName, TableName);
            persisted = (curSig != null); // Test if table exists in the repository

            if (persisted)
            {
                TableSig = repository.CompareSignatures(this, curSig, TableSig, true); // Compare the existing table signature with the new signature 
            }

            //  Compare the current table signature with the skeleton signature and update the current table to reflect any additions
            //
            lock (TableLock)
            {
                Status = (persisted) ? TableDefStatus.Persisted : TableDefStatus.NotPersisted;
                Monitor.PulseAll(TableLock);  // Wake up anyone wating for this table      
            }

            return true;  // Table now considered open
        }



        /// <summary>
        /// Write the datatable within the TargetRequest 
        /// </summary>
        /// <param name="tReq"></param>
        /// <returns></returns>
        public bool WriteData(RepProviderBase repository, TargetRequest tReq)
        {
            ResultSignature updSig = null;

            //  Make sure the table is actually persisted before we write data
            //
            if (IsFirstOrWait(TableDefStatus.NotPersisted, TableDefStatus.Persisting))
            {
                //  No table exists, create the table
                //
                updSig = repository.CompareSignatures(this,
                    TableSig,
                    tReq.ResultSignature,
                    false); // Compare the existing table signature with the new signature 
                TableSig = updSig; // The initial table signature is completed
                repository.CreateTable(SchemaName, TableName, TableSig, CnfQuery); // Create/persist the destination table

                //  Now create the initial index
                //
                lock (TableLock)
                {
                    Status = TableDefStatus.Persisted; // Mark the table as prepared
                    Monitor.PulseAll(TableLock); // Wake up all users
                }
            }

            //  Performa any tasks before the first TargetRequest results are persisted to the table
            //
            if (IsFirstOrWait(TableDefStatus.Persisted, TableDefStatus.Receiving))
            {
                //  Queue a completion task to perform any final operation after the TaskUnit is completed
                //
                tReq.RequestingTU.AddCompletionTask(new TaskUnitCompletionTask(CompletionTask, this));
                JustCreated = true;
                WriteCount = 0; // Clear the write count

                lock (TableLock)
                {
                    Status = TableDefStatus.Persisted; // Mark the table as prepared
                    Monitor.PulseAll(TableLock); // Wake up all users
                }

            }


            //  Check new datatable for any signature changes
            //
            TableSig = repository.CompareSignatures(this, TableSig, tReq.ResultSignature, true); // update the table and signature if needed
            repository.DataTableInsert(this, tReq); // Insert this data straight into the destination table

            lock(TableLock)
            {
                ++WriteCount;
            }

            return true;
        }


        /// <summary>
        /// Close the table for additional data insertions.  If staging is active, merge staging data with main table
        /// </summary>
        /// <returns></returns>
        public bool Close()
        {
            //TODO: If staged, complete 

            return true;
        }


        public void CompletionTask(object cmplObj)
        {
            TableDef tDef = cmplObj as TableDef;

            if (tDef == null)
                throw new ApplicationException("TableDef Completion supplied non-TableDef parameter");
            if (this != tDef)
                throw new ApplicationException("TableDef Completion Task Type Mismatch");
            
           
        }

        /// <summary>
        /// PreparePersistTable is invoked prior to the first persiste request.  The repository is checked for an existing table.
        /// If found, its signature is derived.
        /// If not found, the current target request resultset signature is used as the basis for the new table.  The table 
        /// is created in the repository.
        /// </summary>
        //public void PreparePersistTable(RepDbControlBase connRep, TargetRequest tReq)
        //{
        //    //  Perform the only table existence check
        //    //
        //    if (!TableVerified) 
        //        TableExists = connRep.TableExists(SchemaName, TableName); // Test if the repository table exist?
        //    TableVerified = true;

        //    //  If the table exists, then determine the table signature
        //    //
        //    if (TableExists)
        //    {
        //        TableSig = GenerateExistingTableSignature(connRep);
        //    }

        //    //  If the table doesn't exist, create a base signature and then cerate the repository table
        //    //
        //    else
        //    {
        //        TableSig = new ResultSignature();
        //        if ((CnfQuery.SysColumns != null) && (CnfQuery.SysColumns.Count > 0))
        //        {
        //            List<ResultSignatureCol> tsCols = (from sCol in ResultSignature.StdSysCols.Values
        //                                               join qCol in CnfQuery.SysColumns on sCol.Label equals qCol.SysCol.Label
        //                                               select sCol).ToList();
        //            foreach (ResultSignatureCol tsCol in tsCols)
        //            {
        //                TableSig.AddColumn(tsCol);
        //                TableSig[tsCol.Label].IsNullable = false;
        //            }
        //        }
        //        ReviewQuerySignature(connRep, tReq);

        //        //  Process all indexes.  1) Locate the primary index
        //        //
        //        foreach (ConfigQueryIndex cfi in CnfQuery.Indexes)
        //        {
        //            foreach (ConfigIndexColumn cic in cfi.Columns.Values)
        //            {
        //                ResultSignatureCol rCol = TableSig.Columns.Find(p => string.Compare(cic.Name, p.Label, StringComparison.CurrentCultureIgnoreCase) == 0);
        //                if (rCol != null)
        //                {
        //                    if (cfi.IsPrimaryKey)
        //                        {
        //                            rCol.IsNullable = false;
        //                            rCol.IsKey = true;
        //                        }
        //                    cic.Name = rCol.Name;
        //                }
        //            }
        //            //if (cfi.IsPrimaryKey)
        //            //{
        //            //    foreach (string cName in cfi.Columns.Keys)
        //            //    {
        //            //        foreach (ResultSignatureCol rCol in TableSig.Columns)
        //            //        {
        //            //            if (string.Compare(rCol.Label, cName, StringComparison.InvariantCultureIgnoreCase) == 0)
        //            //        }
        //            //    }
        //            //    break;
        //            //}
        //        }

        //        CreateRepositoryTable(connRep, tReq);
        //        TableExists = true;
        //    }

        //    //  Process all indexes.  1) Locate the primary index
        //    //
        //    foreach (ConfigQueryIndex cfi in CnfQuery.Indexes)
        //    {
        //        foreach (ConfigIndexColumn cic in cfi.Columns.Values)
        //        {
        //            ResultSignatureCol rCol = TableSig.Columns.Find(p => string.Compare(cic.Name, p.Label, StringComparison.CurrentCultureIgnoreCase) == 0);
        //            if (rCol != null)
        //            {
        //                if (cfi.IsPrimaryKey)
        //                {
        //                    rCol.IsNullable = false;
        //                    rCol.IsKey = true;
        //                }
        //                cic.Name = rCol.Name;
        //            }
        //        }
        //        //if (cfi.IsPrimaryKey)
        //        //{
        //        //    foreach (string cName in cfi.Columns.Keys)
        //        //    {
        //        //        foreach (ResultSignatureCol rCol in TableSig.Columns)
        //        //        {
        //        //            if (string.Compare(rCol.Label, cName, StringComparison.InvariantCultureIgnoreCase) == 0)
        //        //        }
        //        //    }
        //        //    break;
        //        //}
        //    }
        //}


        //public void PersistQueryResult(RepDbControlBase connRep, TargetRequest tReq)
        //{
        //    if (!TableVerified)
        //        PreparePersistTable(connRep, tReq); // Prepare the repository table for data, if not already done

        //    ReviewQuerySignature(connRep, tReq); // Check new result signature for new or updated columes and adjust the repository table
        //    PersistTableBulk(connRep, tReq); // Save the new results into the repository table
        //}





        //private void PrepareNewTableDef(ConfigQuery cnfQry)
        //{
        //    //  Add the extra columns information from the query XML configuration object
        //    //
        //    //_extraColumns = new List<KVPair<string, string>>();
        //    //if ((cnfQuery.SysColumns != null) && (cnfQuery.SysColumns.Count > 0))
        //    //    foreach (string cName in cnfQuery.SysColumns.Keys)
        //    //        _extraColumns.Add(new KVPair<string, string>(cName, cnfQuery.SysColumns[cName]));

        //    //  Start the blank signature with the query's defined system columns
        //    //
        //    foreach (var sCol in cnfQry.SysColumns)
        //    {
        //        if (ResultSignature.StdSysCols.ContainsKey(sCol.Name))
        //        {
        //            TableSig.AddColumn(ResultSignature.StdSysCols[sCol.Name].Copy());
        //        }
        //    }

        //    //  Save the index information for this table
        //    //
        //    //TableIndexes = cnfQuery.Indexes;

        //    ////  Add the index information from the query XML configuration object
        //    ////
        //    //_tableIndexes = new List<KVPair<string, List<KVPair<string, string>>>>();
        //    //if ((cnfQuery.Indexes != null) && (cnfQuery.Indexes.Count > 0))
        //    //    foreach (string iName in cnfQuery.Indexes.Keys)
        //    //    {
        //    //        int idx = _tableIndexes.Count;
        //    //        _tableIndexes.Add(new KVPair<string, List<KVPair<string, string>>>(iName,
        //    //            new List<KVPair<string, string>>()));
        //    //        foreach (string cName in cnfQuery.Indexes[iName].SysColumns.Keys)
        //    //        {
        //    //            _tableIndexes[idx].Value.Add(new KVPair<string, string>(cName,
        //    //                cnfQuery.Indexes[iName][cName]));
        //    //        }
        //    //    }

        //    //  Add any "extra" columns to the current table signature
        //    //
        //    //foreach (KVPair<string, string> xCol in _extraColumns)
        //    //{
        //    //    if (
        //    //        StdSysCols.All(p =>
        //    //            String.Compare(p.Value.Label,
        //    //                xCol.Key,
        //    //                StringComparison.OrdinalIgnoreCase) != 0))
        //    //        continue; // Look for system value columns

        //    //    if ((TableSig.Columns.Count > 0) &&
        //    //        (TableSig.Columns.Any(p => String.Compare(p.Label,
        //    //            xCol.Key,
        //    //            StringComparison.OrdinalIgnoreCase) == 0)))
        //    //        continue; // Look for system value column

        //    //    if (TableSig.ID != 0)
        //    //    {
        //    //        TableSigID = 0;
        //    //    }
        //    //    TableSig.AddColumn(StdSysCols[xCol.Key].Copy()); // Add to the table column signature
        //}



        ////
        ////  Table / Index Manipulation Methods
        ////
        //public virtual void CreateRepositoryTable(RepDbControlBase connRep, ConfigQuery cnfQry, ResultSignature tabSig)
        //{
        //    throw new ApplicationException("Not implemented");
        //}


        //
        //  Constructors
        //
        public TableDef(string schemaName, string tableName, ConfigQuery cnfQry = null)
        {
            //  Initialize the properties
            //
            SchemaName = schemaName;
            TableName = tableName;
            CnfQuery = cnfQry;

            JustCreated = false;    // Table doesn't exist
        }

    }
}
