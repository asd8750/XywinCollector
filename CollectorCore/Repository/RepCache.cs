using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Runtime.InteropServices;
using System.Xml.Linq;

using CollectorCore.Repository;

namespace CollectorCore
{
    //
    //  R E P C A C H E 
    //
    //   
    public static class RepCache
    {
        //  Private data
        //
        private static readonly object ccLock = new object();  // Single thread lock for RepCache
        private static RepositoryDataContext _rdCtx; // Reference to RDC control 
        private static MonitorControl _mc; // Reference to the MonitorControl instance

        //  Public Fields
        //
        public static RepDbControlBase RepDbConn = null;

        public static List<Inventory_CodeList> CacheCodeList = new List<Inventory_CodeList>();  // Hold all class type codes
        public static List<Inventory_Target> CacheInventoryTargets = null;  // List of all Inventory Targets

        //  Public Methods
        //
        public static void Setup(MonitorControl mc)
        {
            _mc = mc;
            RepDbConn = RepDbControlBase.CreateRepDbControl(_mc, _mc.MConfig.RepoProviderName);
            RepDbConn.Open(_mc.RepoConnectionString); // SQLConnection for RepCache usage
            // Open(_mc.RepoConnectionString); // Open the SQL-LINQ object
            _rdCtx = new RepositoryDataContext(_mc.RepoConnectionString); // Open the Repository Context class

            //  Pre-cache some tables
            //
            LoadAllInventoryCodelists();
            LoadAllInventoryTargets();  // Load all Inventory_Targets
        }


        //public static void Open(string connString)
        //{
        //    _rdCtx = new RepositoryDataContext(connString); // Open the Repository Context class
        //}

        #region Status Recording Methods

        //
        //  Data Context Methods
        //
        public static List<vw_CurrentTaskStatus> LoadCurrentStatus(string container, string taskName)
        {
            List<vw_CurrentTaskStatus> statusList = new List<vw_CurrentTaskStatus>();
            lock (ccLock)
            {
                statusList = (from tst in _rdCtx.vw_CurrentTaskStatus
                    where
                        ((tst.Container == container) && (tst.TaskName == taskName) &&
                         /* (tst.WorkName == workName) && */
                         ((tst.StartTime <= tst.EndTime) /*|| (tst.EndTime == new DateTime(1900, 1, 1)) */))
                    select tst).ToList();
            }
            return statusList;
        }


        public static void StorePhaseCompletion(TaskRunner tuCtrl, string phaseName, int status, DateTime phaseStart,
            DateTime startTime,
            DateTime endTime, XElement serializedExceptionXml = null)
        {
            PhaseCompletion newStat = new PhaseCompletion
            {
                TaskStatusID = 0, //TODO: tuCtrl.TRStatus.ID,
                ClassName = "N/A",
                Phase = phaseName,
                Status = status,
                PhaseStart = phaseStart,
                StartTime = startTime,
                EndTime = endTime,
                DateCreated = DateTime.Now,
                Exception = serializedExceptionXml
            };
            // Save information on the calling plug-in
            InsertOnSubmit(newStat,
                true);
        }


        public static Logging_TargetOpen StoreTargetOpenStatus(TargetBase trgt, DateTime openStart, DateTime endOpen,
            int status, int openFailures,
            Exception ex = null)
        {
            Logging_TargetOpen trgtOpen = new Logging_TargetOpen
            {
                TargetTypeID = TargetBase.TargetTypeCodes[trgt.GetType().Name],
                TargetCode = trgt.Code,
                Status = status,
                Failures = (short) ((openFailures > short.MaxValue) ? short.MaxValue : openFailures),
                OpenStart = openStart,
                OpenEnd = endOpen
            };
            if (ex != null)
            {
                SerializableException srlEx = new SerializableException(ex);
                trgtOpen.Exception = srlEx.SerializedXML;
            }
            else
                trgtOpen.Exception = null;

            InsertOnSubmitNoLock(trgtOpen, true);
            return trgtOpen;
        }


        public static Logging_TargetOpen LogTargetOpenStatus(TargetBase trgt, DateTime openStart, DateTime endOpen,
            int status, int openFailures,
            Exception ex = null)
        {
            // Store a TargetOpen Status record
            lock (ccLock)
            {
                Logging_TargetOpen trgtOpen = StoreTargetOpenStatus(trgt,
                    openStart,
                    endOpen,
                    status,
                    openFailures,
                    ex);

                Inventory_Target iTrgt = GetInventoryTarget(trgt.Code);
                if (iTrgt == null)
                    throw new ApplicationException("Cannot find Inventory.Targets");

                //List<Inventory_Target> tList = LoadInventoryTargets(trgt.Name,
                //    trgt.TypeCode);
                //if (tList.Count == 1)
                //{
                //    Inventory_Target iTrgt = tList[0];

                if (openFailures == 0)
                {
                    iTrgt.DateLastConnected = DateTime.Now;
                    iTrgt.FailCount = 0;
                    if ((iTrgt.DateLastFailure != null) && ((DateTime.Now - iTrgt.DateLastFailure).TotalDays > 15))
                    {
                        //iTrgt.LastException = null;
                    }
                }
                else
                {
                    iTrgt.DateLastFailure = DateTime.Now;
                    iTrgt.FailCount += 1;
                    if (ex != null)
                    {
                        //TODO: SerializableException srlEx = new SerializableException(ex);
                        //TODO: iTrgt.LastException = srlEx.SerializedXML;
                    }
                }
                // }

                return trgtOpen;
            }
        }


        public static void StoreLoggingRequestException(TargetRequest tReq)
        {
            if (tReq.CaughtException == null) return;

            Logging_RequestException lException = new Logging_RequestException();
            SerializableException srlEx = new SerializableException(tReq.CaughtException);
            lException.Exception = srlEx.SerializedXML;
            lException.TargetTypeID = tReq.Target.TypeCode;
            lException.TargetCode = tReq.Target.Code;
            lException.DateInserted = DateTime.Now;
            InsertOnSubmit(lException, true);
        }


        /// <summary>
        /// Serialize the input exception object into XML for easier handling and storage
        /// </summary>
        /// <param name="exceptionToSerialize">Exception object</param>
        /// <returns>XElement object with all pertinent exeception information</returns>
        public static XElement SerializeException(Exception exceptionToSerialize)
        {
            SerializableException srlEx = (exceptionToSerialize != null)
                ? new SerializableException(exceptionToSerialize)
                : null;
            return srlEx != null ? srlEx.SerializedXML : null;
        }


        public static TaskStatus CreateTaskStatus(string container,
            TaskDefinition tDef,
            TaskRunner tRun,
            DateTime startTime,
            DateTime? endTime)
        {
            TaskStatus tStatus = new TaskStatus
            {
                Container = container,
                PluginName = "N/A",
                TaskName = tDef.Name,
                WorkName = tRun.Name,
                StartTime = startTime,
                EndTime = endTime ?? new DateTime(1900, 1, 1)
            };

            InsertOnSubmit(tStatus,
                true);
            return tStatus;
        }

        #endregion Status Recording Methods


        #region Data Context Methods

        //
        //  Data Context Methods
        //
        public static void SubmitChanges()
        {
            lock (ccLock)
            {
                SubmitChangesNoLock();
            }
        }

        public static void SubmitChangesNoLock()
        {
            _rdCtx.SubmitChanges();
        }

        public static void DeleteOnSubmit<T>(T newEntity, bool flgSubmitChanges = false)
        {
            lock (ccLock)
            {
                _rdCtx.GetTable(typeof (T)).DeleteOnSubmit(newEntity);
                if (flgSubmitChanges)
                    SubmitChangesNoLock();
            }
        }


        public static void InsertOnSubmit<T>(T newEntity, bool flgSubmitChanges = false)
        {
            lock (ccLock)
            {
                InsertOnSubmitNoLock(newEntity,
                    flgSubmitChanges);
            }
        }


        public static void InsertOnSubmitNoLock<T>(T newEntity, bool flgSubmitChanges = false)
        {
            _rdCtx.GetTable(typeof (T)).InsertOnSubmit(newEntity);
            if (flgSubmitChanges)
                SubmitChangesNoLock();
        }


        public static void InsertAllOnSubmit<T>(IEnumerable<T> entity, bool flgSubmitChanges = false)
        {
            lock (ccLock)
            {
                _rdCtx.GetTable(typeof (T)).InsertAllOnSubmit(entity);
                if (flgSubmitChanges)
                    SubmitChangesNoLock();
            }
        }

        #endregion Data Context Methods


        //
        //  Data Entity Specific Methods
        //

        // ----- Hierarchy ------
        //public static List<HierNode> LoadHierNodes()
        //{
        //    List<HierNode> hNodes;
        //    lock (ccLock)
        //    {
        //        hNodes = (from nd in RepDbControlSql.RDC.HierNodes
        //            select nd).ToList();
        //    }
        //    return hNodes;
        //}

        ///// <summary>
        ///// Return a collection of HierAttribute associated with a Hierarchy node
        ///// </summary>
        ///// <param name="parentId">Hierarchy node ID</param>
        ///// <returns>Return a List of HierAttribute </returns>
        //public static List<HierAttribute> LoadHierAttributes(int parentId)
        //{
        //    List<HierAttribute> lstHAttr;
        //    lock (ccLock)
        //    {
        //        lstHAttr = (from attr in RepDbControlSql.RDC.HierAttributes
        //            where attr.Owner == parentId
        //            select attr).ToList();
        //    }
        //    return lstHAttr;
        //}

        // ----- Query -------
        //public static List<Query> LoadQuerys(int qryId)
        //{
        //    List<Query> dbQrys;
        //    lock (ccLock)
        //    {
        //        dbQrys = (from qry in RepDbControlSql.RDC.Queries
        //            // Try fetching the specific query version
        //            where qry.RepoPathID == qryId
        //            select qry).ToList();
        //    }
        //    return dbQrys;
        //}


        // ----- QueryText -------
        //public static List<QueryText> LoadQueryText(string qrySrc)
        //{
        //    List<QueryText> dbQryTexts;
        //    lock (ccLock)
        //    {
        //        dbQryTexts = (from qTxt in RepDbControlSql.RDC.QueryTexts
        //            // Try fetching the specific query version
        //            where qTxt.QueryHash == ALCrypto.CalculateMD5Hash(qrySrc)
        //            select qTxt).ToList();
        //    }
        //    return dbQryTexts;
        //}

        //public static List<QueryText> LoadQueryText(int qryTextId)
        //{
        //    List<QueryText> dbQryTexts;
        //    lock (ccLock)
        //    {
        //        dbQryTexts = (from qTxt in RepDbControlSql.RDC.QueryTexts
        //            // Try fetching the specific query version
        //            where qTxt.ID == qryTextId
        //            select qTxt).ToList();
        //    }
        //    return dbQryTexts;
        //}


        // ----- QueryResult -------
        public static List<QueryResult> LoadQueryResults(int resultID)
        {
            List<QueryResult> qryResults;
            lock (ccLock)
            {
                qryResults = (from rslt in _rdCtx.QueryResults
                    where rslt.ID == resultID
                    select rslt).ToList();
            }
            return qryResults;
        }


        // ----- QueryResultCol -------
        public static List<QueryResultCol> LoadQueryResultCols(int resultID)
        {
            List<QueryResultCol> qryRCols;
            lock (ccLock)
            {
                qryRCols = (from rCol in _rdCtx.QueryResultCols
                    where (resultID == -1) || (rCol.QueryResultID == resultID)
                    select rCol).OrderBy(rc => rc.Ordinal).ToList();
            }
            return qryRCols;
        }

        // ----- TableDefinition -------
        public static List<TableDefinition> LoadTableDefinitions(string schemaName, string tableName)
        {
            List<TableDefinition> tabList;
            lock (ccLock)
            {
                {
                    tabList = (from tbl in _rdCtx.TableDefinitions
                        where (tbl.SchemaName == schemaName) && (tbl.TableName == tableName)
                        select tbl).ToList();
                }
            }
            return tabList;
        }


        //  Construct the proper schema name for a data persist table
        //
        //public static string GetSchemaName(string schemaName, string monitorSite, TargetQueryBase trgtQuery,
        //    TaskPhase phase)
        //{
        //    string schName;
        //    switch (schemaName.ToLower())
        //    {
        //        case "global":
        //            schName = "Global";
        //            break;

        //        case "site":
        //            schName = monitorSite;
        //            break;

        //        case "plugin":
        //            schName = string.Format("{0}-PI-{1}",
        //                monitorSite,
        //                "-plugin-" /*trgtQuery.Plugin.Name*/);
        //            break;

        //        case "pluginphase":
        //            schName = string.Format("{0}-PI-{1}-{2}",
        //                monitorSite,
        //                "-plugin-" /*trgtQuery.Plugin.Name*/, phase.ToString());
        //            break;

        //        default:
        //            schName = schemaName;
        //            break;
        //    }
        //    return schName;
        //}

        #region Inventory_CodeList Methods

        // ----- Inventory_CodeList -------
        public static void LoadAllInventoryCodelists()
        {
            lock (ccLock)
            {     
                CacheCodeList = (_rdCtx.Inventory_CodeLists.Where(icl => (icl.GroupName == "Module"))).ToList();
            }
        }

        public static List<Inventory_CodeList> GetInventoryCodelists(string baseTypeName, string derivedTypeName = "")
        {
            List<Inventory_CodeList> codeList = null;
            codeList = (CacheCodeList.Where(icl => ((icl.BaseClassName == baseTypeName) && ((derivedTypeName == "") || (icl.DerivedClassName == derivedTypeName))))).ToList();
            return codeList;
        }

        public static Inventory_CodeList CreateInventoryCodeList(string baseClassName, string derivedClassName)
        {
            int lastCode = CacheCodeList.Where(cl => cl.BaseClassName == baseClassName).Select(cl => cl.ItemCode).DefaultIfEmpty().Max();

            Inventory_CodeList newCodeList = new Inventory_CodeList {
                GroupName = "Module",
                BaseClassName = baseClassName,
                DerivedClassName = derivedClassName,
                ItemCode = (lastCode + 1)
            };

            RepCache.InsertOnSubmit(newCodeList, true);
            return newCodeList;
        }

        #endregion Inventory_Target Methods


        #region Inventory_Target Methods

        // ----- Inventory_Targets -------
        public static void LoadAllInventoryTargets()
        {
            List<Inventory_Target> trgtList = null;
            lock (ccLock)
            {
                CacheInventoryTargets = _rdCtx.Inventory_Targets.Select(it => it).ToList();
            }
        }

        public static Inventory_Target GetInventoryTarget(string targetName, string derivedTypeName)
        {
            Inventory_Target trgtList = null;

            lock (ccLock)
            {
                //var iCode = CacheCodeList.FirstOrDefault(icl => (icl.TypeName == "TargetBase") && (icl.ItemName == derivedTypeName));
                var iCode = GetInventoryCodelists("TargetBase", derivedTypeName ).FirstOrDefault();
                if (iCode != null)
                    trgtList = CacheInventoryTargets.FirstOrDefault(iv => (iv.Name == targetName) && (iv.Type == iCode.ItemCode));
                else
                {
                    throw new ApplicationException(String.Format("GetInventoryTarget: Unknown derived type '{0}'", derivedTypeName));
                }
            }
            return trgtList;
        }

        public static Inventory_Target GetInventoryTarget(string targetName, int targetTypeCode)
        {
            Inventory_Target trgtList;
            lock (ccLock)
            {
                trgtList = CacheInventoryTargets.FirstOrDefault(iv => (iv.Name == targetName) && (iv.Type == targetTypeCode));
            }
            return trgtList;
        }

        public static Inventory_Target GetInventoryTarget(int targetCode)
        {
            Inventory_Target trgtList;
            lock (ccLock)
            {
                trgtList = CacheInventoryTargets.FirstOrDefault(iv => (iv.ID == targetCode));
            }
            return trgtList;
        }

        public static Inventory_Target CreateInventoryTarget(string name, int typeCode)
        {
            Inventory_Target iTrgt = new Inventory_Target{
                Name = name,
                Type = typeCode,
                DateLastConnected = DateTime.Parse("1900-01-01"),
                DateLastFailure = DateTime.Parse("1900-01-01"),
                DateInserted = DateTime.Now,
                FailCount = 0,
                ExtendedProperties = ""
            };
            RepCache.InsertOnSubmit(iTrgt, true); // Insert it at this time
            CacheInventoryTargets.Add(iTrgt);
            return iTrgt;
        }



        #endregion Inventory_Target Methods


        //#region SQL Server Information

        //public static bool RepositoryTableExists(string schemaName, string tableName)
        //{
        //    string tableTestSql = string.Format(
        //                                        @"SELECT CONVERT(INT, COUNT(*)) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = '{0}' AND  TABLE_NAME = '{1}' ",
        //                                        schemaName,
        //                                        tableName);
        //    int exCnt = (int) RepCache.ExecuteScalar(tableTestSql);
        //    return (exCnt > 0); // Set the existence flag   
        //}

        //#endregion SQL Server Information


        //#region SQL Server DDL

        ////
        ////  Schema DDL commands
        ////
        //public static bool SchemaExists(string schemaName)
        //{
        //    string tSqlCommand = string.Format("SELECT COUNT(*) FROM sys.schemas WHERE name = '{0}'",
        //                                       schemaName);
        //    //int schCnt = (int)RepDbControlSql.RDCdb.ExecuteScalar(tSqlCommand); // Submit a query to the repository that returns no data
        //    int schCnt = (int)RepCache.ExecuteScalar(tSqlCommand);
        //    return (schCnt != 0);
        //}        

        //public static void CreateSchema(string schemaName)
        //{
        //    string tSqlCommand = string.Format("CREATE SCHEMA [{0}] AUTHORIZATION [dbo]",
        //                                       schemaName);
        //    RepDbConn.ExecuteNonQuery(tSqlCommand); // Submit a query to the repository that returns no data
        //} 

        //public static bool TableExists(string schemaName, string tableName)
        //{
        //    string strExists = string.Format(@"SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = '{0}' AND  TABLE_NAME = '{1}' ",
        //                  schemaName,
        //                  tableName);
        //    int exCnt = (int)RepCache.ExecuteScalar(strExists);
        //    return (exCnt > 0); // Set the existence flag                
        //}

        //#endregion SQL Server DDL


        #region SQL Server Query Submission

        //
        //  Query submission 
        //
        //public static void ExecuteNonQuery(string tSqlCommand, SqlTransaction trnContext = null)
        //{
        //    lock (ccLock)
        //    {
        //        using (SqlCommand sqlCmd = new SqlCommand(tSqlCommand, RepDbConn.DbConn))
        //        {
        //            sqlCmd.Transaction = trnContext;
        //            sqlCmd.ExecuteNonQuery();
        //        }
        //    }
        //}

        //static public object ExecuteScalar(string tSqlCommand, SqlTransaction trnContext = null)
        //{
        //    lock (ccLock)
        //    {
        //        object retval;
        //        using (SqlCommand sqlCmd = new SqlCommand(tSqlCommand,
        //                                                  RepDbConn.DbConn))
        //        {
        //            sqlCmd.Transaction = trnContext;
        //            sqlCmd.CommandType = CommandType.Text;
        //            retval = sqlCmd.ExecuteScalar();
        //        }
        //        return retval;
        //    }
        //}

        //static public DataTable SubmitSqlTableQuery(string tSqlCommand)
        //{
        //    lock (ccLock)
        //    {
        //        return _rdCtx.SubmitSqlTableQuery(tSqlCommand);
        //    }
        //}



        //public static void ExecuteTargetRequest(TargetRequest tReq)
        //{
        //    lock (ccLock)
        //    {
        //        using (SqlCommand cmdDB = new SqlCommand(tReq.QSrcText,
        //                                                 _rdCtx.DbConn))
        //        {
        //            ExecuteTargetRequestNoLock(tReq,
        //                                       cmdDB);
        //        }
        //    }
        //}


        //public static void ExecuteTargetRequestNoLock(TargetRequest tReq, SqlCommand cmdDB)
        //{
        //    //  Execute Query      
        //    //try
        //    //{
        //    tReq.CurrentQueryText = cmdDB.CommandText;
        //    using (SqlDataReader drDB = cmdDB.ExecuteReader())
        //    {
        //        var dt = new DataTable("Table");
        //        using (DataTable schDt = drDB.GetSchemaTable())
        //        {
        //            if (schDt != null) // if the schema table is not null, then we have a data table
        //            {
        //                tReq.ResultSignature = GenerateResultSignature(drDB,
        //                    schDt);
        //                dt.Load(drDB);
        //                tReq.ResultTable = dt;
        //            }
        //            while (!drDB.IsClosed && drDB.NextResult())
        //                ; // Make sure we ignore any remaining result sets
        //        }
        //    }
        //    //    }
        //    //catch (SqlException ex)
        //    //{
        //    //    tReq.CaughtException =
        //    //        new ApplicationException(string.Format("TargetSql Exception: {0}", cmdDB.CommandText), ex);
        //    //    cmdDB.Cancel();
        //    //}
        //    //catch (Exception ex)
        //    //{
        //    //    tReq.CaughtException =
        //    //        new ApplicationException(string.Format("ExecuteTargetRequestNoLock Exception: {0}", cmdDB.CommandText), ex);
        //    //    cmdDB.Cancel();
        //    //}
        //    //finally
        //    //{
        //    //    //if (!drDB.IsClosed) drDB.Close();
        //    //    cmdDB.Dispose();
        //    //}
        //}

        #endregion SQL Server Query Submission


        #region SQL Server Signature Generation

        static public int SaveSignature(this ResultSignature currentSig)
        {
            lock (ccLock)
            {
                int newOrdinal = 0;

                //  Create and save the QueryResult record
                //
                QueryResult newResult = new QueryResult
                {
                    ColumnCount = currentSig.Columns.Count,
                    DateUpdated = DateTime.Now
                };
                InsertOnSubmitNoLock(newResult,
                    true);

                //  Now store the associated QueryResultCol records
                //
                foreach (ResultSignatureCol sCol in currentSig.Columns)
                {
                    QueryResultCol newCol = new QueryResultCol
                    {
                        ColumnName = sCol.Name,
                        ColumnLabel = sCol.Label,
                        SrcDataType = sCol.SrcDataType,
                        SrcDataSpec = sCol.SrcDataSpec,
                        PersistDataSpec = sCol.PersistDataSpec,
                        CLRDataType = sCol.ClrDataType,
                        MaxLength = sCol.MaxLength,
                        Scale = (short) sCol.Scale,
                        Ordinal = (sCol.Ordinal < 0) ? sCol.Ordinal : newOrdinal++,
                        QueryResultID = newResult.ID,
                        QueryResult = newResult
                    };
                    try
                    {
                        InsertOnSubmitNoLock(newCol, true);
                    }
                    catch (Exception ex)
                    {
                        Exception tex = ex;
                        List<QueryResultCol> allColls = LoadQueryResultCols(-1);
                    }
                }

                //currentSig.ID = newResult.ID; // Set the ID to declare this signature persisted
                //SubmitChanges();

                return newResult.ID; // Return the new ResultID     
            }
        }




        static public ResultSignature GenerateResultSignature(SqlDataReader rdrSig, DataTable schTab)
        {
            ResultSignature newSig = null;

            if (schTab == null) return null; // Schema table is null if no table was fetched

            newSig = new ResultSignature();
            for (int iCol = 0; iCol < schTab.Rows.Count; ++iCol)
            {
                // Build the SQL definition
                //

                ResultSignatureCol sCol = new ResultSignatureCol(
                    name: rdrSig.GetName(iCol),
                    label: rdrSig.GetName(iCol),
                    srcDataSpec: rdrSig.GetDataTypeName(iCol),
                    persistDataSpec: rdrSig.GetDataTypeName(iCol),
                    srcDataType: rdrSig.GetDataTypeName(iCol),
                    clrTypeName: rdrSig.GetFieldType(iCol).Name,
                    maxLength: (schTab != null) ? (int) schTab.Rows[iCol]["ColumnSize"] : 0,
                    precision: 0,
                    scale: 0,
                    ordinal: 0);

                //  Now handle the exceptions to the rule
                //
                switch (sCol.SrcDataType.ToLower())
                {
                    case "timestamp":
                        continue;

                    case "char":
                        sCol.SrcDataSpec = string.Format(
                            "{0}({1})",
                            sCol.SrcDataType,
                            sCol.MaxLength);
                        sCol.PersistDataSpec = string.Format("{0}({1})",
                            "varchar",
                            sCol.MaxLength);
                        break;

                    case "nchar":
                        sCol.SrcDataSpec = string.Format(
                            "{0}({1})",
                            sCol.SrcDataType,
                            sCol.MaxLength);
                        sCol.PersistDataSpec = string.Format("{0}({1})",
                            "varchar",
                            sCol.MaxLength);
                        break;

                    case "varchar":
                        sCol.SrcDataSpec = string.Format(
                            "{0}({1})",
                            sCol.SrcDataType,
                            sCol.MaxLength);
                        sCol.PersistDataSpec = string.Format("{0}({1})",
                            "varchar",
                            sCol.MaxLength);
                        break;

                    case "nvarchar":
                        sCol.SrcDataSpec = string.Format(
                            "{0}({1})",
                            sCol.SrcDataType,
                            sCol.MaxLength);
                        sCol.PersistDataSpec = string.Format("{0}({1})",
                            "varchar",
                            sCol.MaxLength);
                        break;

                    case "binary":
                        sCol.SrcDataSpec = string.Format(
                            "{0}({1})",
                            sCol.SrcDataType,
                            sCol.MaxLength);
                        sCol.PersistDataSpec = string.Format("{0}({1})",
                            "binary",
                            sCol.MaxLength);
                        break;

                    case "varbinary":
                        sCol.SrcDataSpec = string.Format(
                            "{0}({1})",
                            sCol.SrcDataType,
                            sCol.MaxLength);
                        sCol.PersistDataSpec = string.Format("{0}({1})",
                            "varbinary",
                            sCol.MaxLength);
                        break;

                    // Numeric
                    case "decimal":
                        sCol.Precision = (schTab != null) ? (Int16) schTab.Rows[iCol]["NumericPrecision"] : 0;
                        sCol.Scale = (schTab != null) ? (Int16) schTab.Rows[iCol]["NumericScale"] : 0;
                        sCol.SrcDataSpec = string.Format(
                            "{0}({1},{2})",
                            "decimal",
                            sCol.Precision,
                            sCol.Scale);

                        sCol.PersistDataSpec = sCol.SrcDataSpec;
                        break;

                    case "numeric":
                        sCol.Precision = (schTab != null) ? (Int16) schTab.Rows[iCol]["NumericPrecision"] : 0;
                        sCol.Scale = (schTab != null) ? (Int16) schTab.Rows[iCol]["NumericScale"] : 0;
                        sCol.SrcDataSpec = string.Format(
                            "{0}({1},{2})",
                            "decimal",
                            sCol.Precision,
                            sCol.Scale);

                        sCol.PersistDataSpec = sCol.SrcDataSpec;
                        break;
                }
                newSig.AddColumn(sCol);
            }

            return newSig; // Return the unpersisted ResultSignature
        }

        #endregion SQL Server Signature Generation

    }
}
