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
        Initializing = 0,   // Just created and being initialized by the requestor

        NotPersisted,       // Ready for use, not yet persisted to the repository
        Persisted,          // REady for use, also appears in the repository

        Writeable,          // In-use by the table persisting classes

        Closed          // Closed, no longer available for use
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

        protected static TableDef GetTableDef(MonitorControl mc,  string schemaName, string tableName, ConfigQuery cnfQry = null)
        {
            //  Instantiate the TableDef object
            //
            TableDef tDef = (TableDef)mc.GetCachedObject("Repository", // was "TableDef"
                $"[{schemaName}].[{tableName}]", // Full table name
                () =>
                    {
                        TableDef newTableDef = new TableDef(mc, schemaName, tableName, cnfQry);
                        return newTableDef;
                    }
                );
            return tDef;
        }


        // =========================================================================================
        //
        //  Instance Properties
        //
        // =========================================================================================

        protected object TableLock = new object(); // Object used just for locks
        protected object LockHolder = null;  // Object reference to the current lock holder

        //private MonitorControl _mc = null; // Referencce to the MonitorControl object

        //
        //  Names
        //
        public virtual string TableName { get; private set; }
        public virtual string SchemaName { get; private set; }
        public virtual string FullTableName => throw new NotImplementedException();

        //
        //  Configuration 
        //
        public ConfigQuery CnfQuery { get; private set; } // Reference to the ConfigQuery associated with TargetQuery.  Used to create table
        public ResultSignature TableSig { get; private set; } // Data column signature of this table

        public TableDef Staging = null; // null or reference to Staging TableDef
         

        //
        //  TableDef Status
        //
        public TableDefStatus Status = TableDefStatus.Initialized; // start in Initialized state
        //public bool StatusChanging = false; // Set true when the status is being changed

        public TaskUnit OwnerTU{ get; private set; } // Reference to the owning 

        //public bool JustCreated { get; protected set; }   // True if the repository contains this table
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
                if (!StatusChanging)
                {
                    if (Status == firstStatus) // We are the first if "firstStatus" is present
                    {
                        StatusChanging = true; // Set as true;
                        Status = waitStatus; // Set to "waitStatus" for subsequent callers
                        return true;
                    }
                }
                else
                {
                    while (StatusChanging)
                    {
                        Monitor.Wait(TableLock, new TimeSpan(0, 0, 0, 0, 250)); // Wait a quarter second
                        Monitor.PulseAll(TableLock);
                    }
                }
            }

            return false; // Subsequent callers receive th false status
        }



        public bool IsOpen
        {
            get
            {
                lock (TableLock)
                {
                    if (OwnerTU == null) return false;
 
                    switch (Status)
                    {
                        case TableDefStatus.Initialized:
                            return false;

                        case TableDefStatus.NotPersisted:
                        case TableDefStatus.Persisted:
                        case TableDefStatus.Writeable:
                            return true;

                        case TableDefStatus.Closed:
                            return false;

                        default:
                            return false;
                    }
                }
            }
        }


        /// <summary>
        /// Open the repository table for writing/appending.  Check the repository for existance of this table. 
        /// If it exists, retrieve the signature and merge it into the TableDef skeletin signature.
        /// </summary>
        public void Open(RepProviderBase repository, TaskUnit tUnit)
        {
            bool persisted = false;

            lock (TableLock)
            {
                //
                //  Make sure that this TableDef is owned by this TaskUnit or is closed and unowned.
                //
                if (OwnerTU == null)
                {
                    OwnerTU = tUnit; // Assign this TableDef to the requesting TU
                    StatusChanging = true;  // Definitely the first requester, mark this as changing
                }
                else if (OwnerTU == tUnit)  // Cannot be requested by another TaskUnit
                {
                    while (StatusChanging)  // Loop until the main thread finishes preparing the table
                    {
                        Monitor.Wait(TableLock, new TimeSpan(0, 0, 0, 0, 250)); // Wait a quarter second
                        Monitor.PulseAll(TableLock);
                    }
                    if (Status != TableDefStatus.Writeable)
                        throw new ApplicationException("Open: Not in Writeable state");
                    return;
                }
                else
                {
                    throw new ApplicationException("TableDef is owned by another TaskUnit");
                }
            }

            //  The first thread to open the table will proceed to the main portion of this method.  Subsequent
            //  caller threads will be held in a lock/wait/pule loop until the table finishes opening.  After that,
            //  this method returns 'true'
            //
            if (IsFirstOrWait(TableDefStatus.Initialized, TableDefStatus.Opening))
            {

                //  Build the initial table signature from the system columns specified in the query
                //
                TableSig = new ResultSignature(); // Add a blank signature
                foreach (ResultSignatureCol sysCol in CnfQuery.SysColumns.Where(sc => sc.SysCol != null).Select(sc => sc.SysCol))
                {
                    ResultSignatureCol newCol = sysCol.Copy(); // Shallow copy the object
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
                    Monitor.PulseAll(TableLock); // Wake up anyone wating for this table      
                }
            }

        }



        public void SynchronizeRepositoryTable(RepProviderBase repository, TargetRequest tReq)
        {
            if (IsFirstOrWait(TableDefStatus.NotPersisted, TableDefStatus.Persisting))
            {
                //  No table exists, create the table
                //
                ResultSignature updSig = repository.CompareSignatures(this,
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
        }



        /// <summary>
        /// Write the datatable within the TargetRequest 
        /// </summary>
        /// <param name="tReq"></param>
        /// <returns></returns>
        public bool WriteData(RepProviderBase repository, TargetRequest tReq)
        {
            ResultSignature updSig = null;

            if (Status == TableDefStatus.NotPersisted)
                SynchronizeRepositoryTable(repository, tReq); //  Make sure the table is actually persisted before we write data

            //  Performa any tasks before the first TargetRequest results are persisted to the table
            //
            if (IsFirstOrWait(TableDefStatus.Persisted, TableDefStatus.Receiving))
            {
                //  Queue a completion task to perform any final operation after the TaskUnit is completed
                //
                tReq.RequestingTU.AddCompletionTask(new QueuedTask(Completion_TableDef, this, tReq.RequestingTU));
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

            lock (TableLock)
            {
                ++WriteCount;
            }

            return true;
        }


        /// <summary>
        /// Close the table for additional data insertions.  If staging is active, merge staging data with main table
        /// </summary>
        /// <returns></returns>
        public bool Close(RepProviderBase repository, TaskUnit ownerTU, bool dropTable = false)
        {
            lock (TableLock)
            {
                if (dropTable)
                {
                    _mc.DropCachedObject("TableDef", this.FullTableName); // Remove this TableDef from 
                    repository.DropTable(FullTableName);
                }
            }

            return true;
        }



        // =========================================================================================
        //
        //  QUEUED COMPLETION Methods
        //
        // =========================================================================================

        /// <summary>
        /// Invoked at the completion of the Task that wrote to this table
        /// </summary>
        /// <param name="pList"></param>
        public void Completion_TableDef(List<object> pList)
        {
            MonitorControl mc = pList[0] as MonitorControl; // Reference to the MontiroControl block
            TaskUnit tUnit = ((pList.Count > 1) ? pList[1] : null) as TaskUnit;

            if (mc == null)
                throw new ApplicationException("CompletionTableDef first param must be MnoitorControl");
            if (tUnit == null)
                throw new ApplicationException("CompletionTableDef second param must be TaskUnit");

            Close();
        }


        /// <summary>
        /// Invoked at the completion of the Task that used this for a staging operation into a more permanent table
        /// </summary>
        /// <param name="pList"></param>
        public void Completion_StagingTable(List<object> pList)
        {
            MonitorControl mc = pList[0] as MonitorControl; // Reference to the MontiroControl block
            TaskUnit tUnit = ((pList.Count > 1) ? pList[1] : null) as TaskUnit;
            TableDef tDefStg = ((pList.Count > 2) ? pList[2] : null) as TableDef;

            if (mc == null)
                throw new ApplicationException("CompletionTableDef first param must be MnoitorControl");
            if (tUnit == null)
                throw new ApplicationException("CompletionTableDef second param must be TaskUnit");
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
        public TableDef(MonitorControl mc, string schemaName, string tableName, ConfigQuery cnfQry = null)
        {
            //  Initialize the properties
            //
            _mc = mc;
            SchemaName = schemaName;
            TableName = tableName;
            CnfQuery = cnfQry;

            JustCreated = false; // Table doesn't exist
        }

    }
}
