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

        //public TaskUnit TUnit;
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
            while (true)  // Loop until the first caller thread finishes opening the table
            {
                lock (TableLock)
                {
                    if (Status == TableDefStatus.Initialized) //This should only be called the initial time the method is invoked
                    {
                        Status = TableDefStatus.Opening;
                        break;
                    }

                    if (Status == TableDefStatus.Opening) // Stay in this state until the initial thread completes the open
                    {
                        Monitor.Wait(TableLock, new TimeSpan(0, 0, 0, 0, 250)); // Wait a quarter second
                        Monitor.PulseAll(TableLock);
                    }
                    else
                    {
                        return true; // Table is open for business
                    }
                }
            } 

            //  First check for an existing persisted table in the repository.  Return a reference to the table ResultSignature
            //  object if the table exists.  No table, return null and we will use the skeleton signature from the ConfigQuery.
            //
            ResultSignature curSig = repository.TableExists(SchemaName, TableName);

            if (curSig == null)
            {
                curSig = TableSig;
                repository.CreateTable(SchemaName, TableName, TableSig, CnfQuery); // Create the minimal table
            }
            else
            {
                ;
            }

            //  Compare the current table signature with the skeleton signature and update the current table to reflect any additions
            //
            repository.CompareSignatures(this, TableSig, curSig); // Compare the existing table signature with the new signature 

            Status = (curSig != null) ? TableDefStatus.NotPersisted : TableDefStatus.Persisted;  // Set the proper status
            Monitor.PulseAll(TableLock);

            //TODO: Check for persisted table in repository
            //TODO: Generate signature from repository table
            //TODO: Mark status accordingly

            //  Check for table existance in the repository
            //

            return true;
        }


        /// <summary>
        /// Write the datatable within the TargetRequest 
        /// </summary>
        /// <param name="tReq"></param>
        /// <returns></returns>
        public bool WriteData(TargetRequest tReq)
        {
            //TODO: Test for data
            //TODO: Sync signatures
            //TODO: Update repository signature
            //TODO: Write data

            return true;
        }


        /// <summary>
        /// Close the table for additional data insertions.  If staging is active, merge staging data with main table
        /// </summary>
        /// <returns></returns>
        public bool Close()
        {
            return true;
        }



        /// <summary>
        /// PreparePersistTable is invoked prior to the first persiste request.  The repository is checked for an existing table.
        /// If found, its signature is derived.
        /// If not found, the current target request resultset signature is used as the basis for the new table.  The table 
        /// is created in the repository.
        /// </summary>
        public void PreparePersistTable(RepDbControlBase connRep, TargetRequest tReq)
        {
            //  Perform the only table existence check
            //
            if (!TableVerified) 
                TableExists = connRep.TableExists(SchemaName, TableName); // Test if the repository table exist?
            TableVerified = true;

            //  If the table exists, then determine the table signature
            //
            if (TableExists)
            {
                TableSig = GenerateExistingTableSignature(connRep);
            }

            //  If the table doesn't exist, create a base signature and then cerate the repository table
            //
            else
            {
                TableSig = new ResultSignature();
                if ((CnfQuery.SysColumns != null) && (CnfQuery.SysColumns.Count > 0))
                {
                    List<ResultSignatureCol> tsCols = (from sCol in ResultSignature.StdSysCols.Values
                                                       join qCol in CnfQuery.SysColumns on sCol.Label equals qCol.SysCol.Label
                                                       select sCol).ToList();
                    foreach (ResultSignatureCol tsCol in tsCols)
                    {
                        TableSig.AddColumn(tsCol);
                        TableSig[tsCol.Label].IsNullable = false;
                    }
                }
                ReviewQuerySignature(connRep, tReq);

                //  Process all indexes.  1) Locate the primary index
                //
                foreach (ConfigQueryIndex cfi in CnfQuery.Indexes)
                {
                    foreach (ConfigIndexColumn cic in cfi.Columns.Values)
                    {
                        ResultSignatureCol rCol = TableSig.Columns.Find(p => string.Compare(cic.Name, p.Label, StringComparison.CurrentCultureIgnoreCase) == 0);
                        if (rCol != null)
                        {
                            if (cfi.IsPrimaryKey)
                                {
                                    rCol.IsNullable = false;
                                    rCol.IsKey = true;
                                }
                            cic.Name = rCol.Name;
                        }
                    }
                    //if (cfi.IsPrimaryKey)
                    //{
                    //    foreach (string cName in cfi.Columns.Keys)
                    //    {
                    //        foreach (ResultSignatureCol rCol in TableSig.Columns)
                    //        {
                    //            if (string.Compare(rCol.Label, cName, StringComparison.InvariantCultureIgnoreCase) == 0)
                    //        }
                    //    }
                    //    break;
                    //}
                }

                CreateRepositoryTable(connRep, tReq);
                TableExists = true;
            }

            //  Process all indexes.  1) Locate the primary index
            //
            foreach (ConfigQueryIndex cfi in CnfQuery.Indexes)
            {
                foreach (ConfigIndexColumn cic in cfi.Columns.Values)
                {
                    ResultSignatureCol rCol = TableSig.Columns.Find(p => string.Compare(cic.Name, p.Label, StringComparison.CurrentCultureIgnoreCase) == 0);
                    if (rCol != null)
                    {
                        if (cfi.IsPrimaryKey)
                        {
                            rCol.IsNullable = false;
                            rCol.IsKey = true;
                        }
                        cic.Name = rCol.Name;
                    }
                }
                //if (cfi.IsPrimaryKey)
                //{
                //    foreach (string cName in cfi.Columns.Keys)
                //    {
                //        foreach (ResultSignatureCol rCol in TableSig.Columns)
                //        {
                //            if (string.Compare(rCol.Label, cName, StringComparison.InvariantCultureIgnoreCase) == 0)
                //        }
                //    }
                //    break;
                //}
            }
        }


        //public void PersistQueryResult(RepDbControlBase connRep, TargetRequest tReq)
        //{
        //    if (!TableVerified)
        //        PreparePersistTable(connRep, tReq); // Prepare the repository table for data, if not already done

        //    ReviewQuerySignature(connRep, tReq); // Check new result signature for new or updated columes and adjust the repository table
        //    PersistTableBulk(connRep, tReq); // Save the new results into the repository table
        //}


        //
        //  Prepare the table column signature
        //
        //public void ReviewQuerySignature(RepDbControlBase connRep, TargetRequest tReq)
        //{
        //    List<string> charTypes = new List<string>() { "varchar", "nvarchar", "char", "nchar", "String" };

        //    //  Load query signature and compare it to the existing table signature
        //    //
        //    List<ResultSignatureCol> newCols = new List<ResultSignatureCol>();

        //    // Add the query's columns to the table column signature
        //    //
        //    StringBuilder alterTableSql = new StringBuilder();
        //    bool flgColumnsAdded = false;
        //    foreach (ResultSignatureCol tCol in tReq.ResultSignature.Columns)
        //    {
        //        int cIdx = TableSig.Columns.FindIndex(p => p.Name == tCol.Name);
        //        if (cIdx < 0)
        //        {
        //            ResultSignatureCol newCol = tCol.Copy();
        //            if (string.IsNullOrEmpty(newCol.Label)) newCol.Label = newCol.Name;
        //            TableSig.AddColumn(newCol);
        //            newCols.Add(newCol);
        //            alterTableSql.AppendFormat("ALTER TABLE {0} ADD [{1}] {2} NULL;\n",
        //                FullTableName,
        //                newCol.Name,
        //                newCol.PersistDataSpec);
        //            flgColumnsAdded = true;
        //        }

        //        else if (charTypes.Any(p => tCol.PersistDataSpec.StartsWith(p, StringComparison.InvariantCultureIgnoreCase)))
        //        {
        //            if (tCol.MaxLength > TableSig.Columns[cIdx].MaxLength)
        //            {
        //                TableSig.Columns[cIdx].MaxLength = tCol.MaxLength;
        //                alterTableSql.AppendFormat("ALTER TABLE {0} ALTER COLUMN [{1}] VARCHAR({2});\n",
        //                    FullTableName,
        //                    tCol.Name,
        //                    tCol.MaxLength);
        //                flgColumnsAdded = true;
        //            }
        //        }
        //    }

        //    if (TableExists && flgColumnsAdded)
        //    {
        //        connRep.ExecuteNonQuery(alterTableSql.ToString()); // Alter the table to add the new column
        //    }
        //}


        //public ResultSignature GenerateExistingTableSignature(RepDbControlBase connRep)
        //{
        //    //TargetRequest tReq = new TargetRequest();
        //    //tReq.QSrcText = string.Format("SELECT * FROM {0} WHERE 1=0",
        //    //    FullTableName);
        //    //RepCache.ExecuteTargetRequest(tReq);
        //    //ResultSignature newSig = tReq.ResultSignature;
        //    ResultSignature newSig = GetTableResultSignature(connRep);
        //    foreach (ResultSignatureCol rCol in newSig.Columns)
        //    {
        //        ResultSignatureCol sysCol = ResultSignature.StdSysCols.Select(p => p.Value).SingleOrDefault(p => p.Name == rCol.Name);
        //        if (sysCol != null)
        //        {
        //            rCol.Label = sysCol.Label;
        //            rCol.Ordinal = sysCol.Ordinal;
        //        }
        //    }

        //    // Correct Ordinal to stay zero-based
        //    //
        //    int newOrdinal = 0;
        //    foreach (ResultSignatureCol rCol in newSig.Columns.Where(p => p.Ordinal >= 0).OrderBy(p => p.Ordinal))
        //    {
        //        rCol.Ordinal = newOrdinal++;
        //    }

        //    //tReq.CloseRequest(); // Close out this object
        //    return newSig;
        //}

        //protected virtual ResultSignature GetTableResultSignature(RepDbControlBase connRep)
        //{ throw new ApplicationException("Not Implemented");}


            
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
            //TUnit = tUnit;
            SchemaName = schemaName;
            TableName = tableName;
            TableVerified = false;   // Table existence has been checked 
            TableExists = false;    // Table does exist
            PersistType = pType;
            CnfQuery = cnfQry;

            //  Initialize the table signature
            //
            //TableSig = new ResultSignature();
            //PrepareNewTableDef(CnfQuery);
        }

       // public TableDef() {}

    }
}
