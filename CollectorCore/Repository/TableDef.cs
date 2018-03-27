using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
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
        Staging,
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
        public static TableDef GetTableDef(TaskUnit tUnit, TableDefPersistScope? persistType = null)
        {
            //  Validate the parameters
            //
            if (tUnit == null)
                throw new ApplicationException("Null tUnit supplied to GetTableDef"); // Validate the arguments

            MonitorControl mc = tUnit.TRun.MC;

            //  Select the proper repository TableDef derived class
            //
            Type derivedType = mc.ModMgr.GetDerivedClassType("TableDef", mc.MConfig.RepoSettings.ProviderName);
            if (derivedType == null)
                throw new ApplicationException(string.Format("Unknown TableDef type -> {0}", mc.MConfig.RepoSettings.ProviderName));

            //  Determine the repository table name
            //
            TableDefPersistScope pType = persistType ?? tUnit.CnfQry.PersistScope; // Get the query's specified persist scope
            Dictionary<string, string> nameParts = TableNameParts(tUnit, pType);

            //  Instantiate a new TableDef object if one is not already in the object cache
            //
            TableDef tDef = (TableDef) mc.GetCachedObject("Repository",  // was "TableDef"
                nameParts["FullTableName"],  // Full table name
                () =>
                    {
                    TableDef newTableDef =
                        (TableDef) Activator.CreateInstance(derivedType,
                            new object[]{
                                tUnit.CnfQry,
                                nameParts["SchemaName"], // schemaName,
                                nameParts["TableName"], // tableName,
                                pType
                                //,tUnit
                            }); // Instantiate the QueryBase derived object

                        return newTableDef;
                    });
            return tDef;
        }


        /// <summary>
        /// Generate the repository table name based on the given TaskUnit and any optional persist type.
        /// </summary>
        /// <param name="tUnit">TaskUNit associated with this query table</param>
        /// <param name="persistType">(Optional) Override persistance scopr</param>
        /// <returns>Returns a Dictionary with "SchemaName', "TableName" and "FullTableName"</returns>
        public static Dictionary<string, string> TableNameParts(TaskUnit tUnit, TableDefPersistScope? persistType = null)
        {
            string schemaName = ""; // Returned schema name
            string tableName = ""; // Returned table nameVi

            TableDefPersistScope pType = persistType ?? tUnit.CnfQry.PersistScope; // Get the query's specified persist scope
            switch (pType) // Use supplied persistScope over query configured value
            {
                case TableDefPersistScope.Global:
                    schemaName = "Global";
                    tableName = tUnit.CnfQry.TableName;
                    break;

                case TableDefPersistScope.Site:
                    schemaName = tUnit.TRun.MC.Site; // Get the site name
                    tableName = tUnit.CnfQry.TableName;
                    break;

                case TableDefPersistScope.Session:
                    schemaName = tUnit.TRun.MC.Site; // Get the site name
                    tableName = string.Format("{0}@Session_{1}",
                        tUnit.CnfQry.TableName,
                        DateTime.Now.ToShortDateString());
                    break; //TODO: Replace with session ID

                case TableDefPersistScope.Staging:
                case TableDefPersistScope.Task:
                case TableDefPersistScope.Phase:
                    schemaName = tUnit.TRun.MC.Site; // Get the site name
                    tableName = string.Format("{0}@{1}_{2}",
                        tUnit.CnfQry.TableName,
                        pType.ToString(),
                        tUnit.TRun.Seq);
                    break;

                default:
                    throw new ApplicationException("Unknown TableDefPersistScope given");
            }

            return new Dictionary<string, string>{
                { "SchemaName", schemaName },
                { "TableName", tableName },
                { "FullTableName", string.Format("[{0}].[{1}]", schemaName, tableName) }
            }; // Return a list of table name parts
        }


        // =========================================================================================
        //
        //  Instance Properties
        //
        // =========================================================================================

        private object TableLock = new object(); // Object used just for locks

        //
        //  Name and status
        //
        public string TableName { get; private set; }
        public string SchemaName { get; private set; }
        public string FullTableName => string.Format("[{0}].[{1}]", SchemaName, TableName);

        //
        //  Configuration 
        //
        public ConfigQuery CnfQuery { get; private set; } // 

        public TableDef Parent = null;  // null or reference to parent TableDef of this staging table
        public TableDefPersistScope PersistType = TableDefPersistScope.Unknown;
        public TableDefStatus Status = TableDefStatus.Initialized; // start in Initialized state

        public bool TableVerified { get; protected set; } // True if repository checked for table presence
        public bool TableExists { get; protected set; }   // True if the repository contains this table

        public ResultSignature TableSig { get; private set; } // Data column signature of this table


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
            //  The first thread to open the table will proceed to the main portion of this method.  Subsequent
            //  caller threads will be held in a lock/wait/pule loop until the table finishes opening.  After that,
            //  this method returns 'true'
            //
            if (!IsFirstOrWait(TableDefStatus.Initialized, TableDefStatus.Opening))
                return true;  // Return with open table

            //  First check for an existing persisted table in the repository.  Return a reference to the table ResultSignature
            //  object if the table exists.  No table, return null and we will use the skeleton signature from the ConfigQuery.
            //
            ResultSignature curSig = repository.TableExists(SchemaName, TableName);

            if (curSig == null)
            {
                Status = TableDefStatus.NotPersisted;
            }
            else
            {
                ResultSignature newSig = repository.CompareSignatures(this, TableSig, curSig); // Compare the existing table signature with the new signature 
                TableSig = newSig;  // Initialize the 
                Status = TableDefStatus.Persisted;
            }

            //  Compare the current table signature with the skeleton signature and update the current table to reflect any additions
            //
            lock (TableLock)
            {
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
            //  Make sure the table is actually persisted before we write data
            //
            if (IsFirstOrWait(TableDefStatus.NotPersisted, TableDefStatus.Persisting))
            {
                ResultSignature
                    newSig = repository.CompareSignatures(this, TableSig,
                        tReq.ResultSignature); // Compare the existing table signature with the new signature 
                TableSig = newSig; // Initialize the 
                Status = TableDefStatus.Persisted;
            }


            //
            //  Build a temp table matching the datatables
            //

            //TODO: Start transaction

            //TODO: Add any system columns plus content to each input row

            //TODO: Bulk insert into a temp/staging tab;e

            SqlTransaction insTransaction = null;
            try
            {
                if (connRep.TableExists("Import", importTableName))
                    connRep.DropTable("Import", importTableName);

                //
                //  Drop any existing temp import table and create the table we need.
                //
                //insTransaction = connRep.BeginTransaction("Persist");
                string importTableSql = CreateImportTable(connRep,
                    tReq,
                    importFullTableName
                    //,insTransaction
                );

                //
                //  Setup to perform the SqlBulkInsert into a temp table
                //
                using (SqlBulkCopy sqlBlk = new SqlBulkCopy((SqlConnection) connRep.DbConn,
                    SqlBulkCopyOptions.TableLock,
                    (SqlTransaction) (connRep.TrnContext)))
                {
                    tReq.CurrentQueryText = string.Format("Bulk table insert: {0}", importFullTableName);
                    sqlBlk.DestinationTableName = importFullTableName;
                    sqlBlk.BulkCopyTimeout = 120; // Timeout in seconds for bulk insert
                    sqlBlk.BatchSize = 10000;

                    foreach (var column in tReq.ResultTable.Columns)
                        sqlBlk.ColumnMappings.Add(column.ToString(),
                            column.ToString());
                    sqlBlk.WriteToServer(tReq.ResultTable);
                    tReq.CurrentQueryText = "";
                }

                //
                //  Prepare system value parameters
                //
                BuildMergeDataSqlBulk(tReq.ResultSignature, importFullTableName);

                SqlParameter prm = null;
                using (SqlCommand cmdSql = new SqlCommand(MergeDataSqlBulk, (SqlConnection) connRep.DbConn))
                {
                    //  Now add the system columns
                    //
                    foreach (ResultSignatureCol tabCol in TableSig.Columns.Where(p => p.Ordinal < 0))
                    {
                        switch (tabCol.Label.ToLower())
                        {
                            case "#timenow":
                                prm = new SqlParameter(tabCol.TSqlParameterName,
                                    SqlDbType.DateTime); // The current time in UTC
                                prm.Value = DateTime.UtcNow;
                                break;

                            case "#capturedatetime":
                                prm = new SqlParameter(tabCol.TSqlParameterName,
                                    SqlDbType.DateTime); // The supplied date and time
                                prm.Value = tReq.CaptureTime;
                                break;

                            case "#targetcode":
                                prm = new SqlParameter(tabCol.TSqlParameterName,
                                    SqlDbType.Int); // The current target code
                                prm.Value = tReq.Target.Code;
                                break;

                            case "#targetname":
                                prm = new SqlParameter(tabCol.TSqlParameterName, SqlDbType.VarChar,
                                    128); // The current target name
                                prm.Value = tReq.Target.Name;
                                break;
                        }

                        cmdSql.Parameters.Add(prm);
                    }

                    //TODO: cmdSql.CommandTimeout = tReq.RequestingTU.MC.MConfig.RepoCommandTimeout;

                    tReq.CurrentQueryText = MergeDataSqlBulk;

                    connRep.ExecuteNonQuery(cmdSql, true);
                    cmdSql.Parameters.Clear();
                    connRep.CommitTransaction();
                }

                connRep.DropTable("Import", importTableName);

            }
            catch (Exception ex)
            {
                tReq.CaughtException = new ApplicationException(String.Format("TableDefPersist: SQL: {0}",
                        MergeDataSqlBulk),
                    ex);
                if (insTransaction != null)
                    insTransaction.Rollback();
                throw tReq.CaughtException; // Rethrow the exception
            }

            //TODO: Commit transaction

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

        public TableDef(ConfigQuery cnfQry, string schemaName, string tableName, TableDefPersistScope pType, TaskUnit tUnit = null)
        {
            //  Initialize the properties
            //
            SchemaName = schemaName;
            TableName = tableName;
            TableVerified = false;   // Table existence has been checked 
            TableExists = false;    // Table does exist
            PersistType = pType;
            CnfQuery = cnfQry;
        }

    }
}
