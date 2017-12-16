using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using AlgerSoftwareDesigns.AlgerLib;


namespace CollectorCore.Sql
{
    public sealed class TargetSql : TargetBase
    {
        private SqlConnection _dbConn = null;
        private string _connString = null;


        //
        //  Properties
        //
        public ALCredential Credential { get; protected set; } // Target credentials


        public override bool IsOpen
        {
            get
            {
                return _dbConn?.State == ConnectionState.Open;
            }
        }

        //
        //  Methods
        //
        protected override bool OpenImplSpecific()
        {
            if (Credential == null)
                Credential = new ALCredential(ALCredentialType.ADPassThrough);

            int timeOut = (OpenFailures + 1) * 5;
            _connString = ALSqlDB.BuildSqlConnectionString(Name,
                                                           "master",
                                                           Credential) + string.Format(";Connection Timeout={0}",
                                                                                       timeOut);
            _dbConn = new SqlConnection(_connString);
            _dbConn.Open();
            return true;
        }

        public override void Close()
        {     
            if (IsOpen)
            {
                _dbConn.Close();
                _dbConn.Dispose();
            }
            base.Close();
        }


        /// <summary>
        /// Submit the TargetRequest to the TargetSql - Used by the TQueueWorker
        /// </summary>
        /// <param name="tReq">Reference to the TargetRequest object</param>
        /// <returns>Return a TQueueTaskCompletionStatus result</returns>
        public override TQueueTaskCompletionStatus ExecuteTargetRequest(TargetRequest tReq)
        {
            using (SqlCommand cmdDB = new SqlCommand(tReq.QSrcText, _dbConn))
            {
                try
                {
                    //RepCache.ExecuteTargetRequestNoLock(tReq,
                    //    cmdDB);
                    //TODO: cmdDB.CommandTimeout = tReq.RequestingTU.MC.MConfig.SqlCommandTimeout;  // Set the query timeout period
                    tReq.CurrentQueryText = cmdDB.CommandText;
                    using (SqlDataReader drDB = cmdDB.ExecuteReader())
                    {
                        var dt = new DataTable("Table");
                        using (DataTable schDt = drDB.GetSchemaTable())
                        {
                            if (schDt != null) // if the schema table is not null, then we have a data table
                            {
                                tReq.ResultSignature = GenerateResultSignature(drDB,
                                    schDt);
                                dt.Load(drDB);
                                tReq.ResultTable = dt;
                            }
                            while (!drDB.IsClosed && drDB.NextResult())
                                ; // Make sure we ignore any remaining result sets
                        }
                    }

                    return TQueueTaskCompletionStatus.Success; // Return a good status
                }
                catch (Exception ex)
                {
                    tReq.CaughtException = new ApplicationException(string.Format("TargetSql: {0} - {1}", Name, tReq.QSrcText), ex);
                    return TQueueTaskCompletionStatus.Failure;
                }
            }
        }



        private ResultSignature GenerateResultSignature(SqlDataReader rdrSig, DataTable schTab)
        {
            ResultSignature newSig = null;

            if (schTab == null) return null;            // Schema table is null if no table was fetched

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
                    maxLength: (schTab != null) ? (int)schTab.Rows[iCol]["ColumnSize"] : 0,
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
                        sCol.Precision = (schTab != null) ? (Int16)schTab.Rows[iCol]["NumericPrecision"] : 0;
                        sCol.Scale = (schTab != null) ? (Int16)schTab.Rows[iCol]["NumericScale"] : 0;
                        sCol.SrcDataSpec = string.Format(
                                                         "{0}({1},{2})",
                                                         "decimal",
                                                         sCol.Precision,
                                                         sCol.Scale);

                        sCol.PersistDataSpec = sCol.SrcDataSpec;
                        break;

                    case "numeric":
                        sCol.Precision = (schTab != null) ? (Int16)schTab.Rows[iCol]["NumericPrecision"] : 0;
                        sCol.Scale = (schTab != null) ? (Int16)schTab.Rows[iCol]["NumericScale"] : 0;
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


        //  Constructors
        //
        public TargetSql(string targetName, List<DvrGroupRow> trgtGrpRows, string[] colNames = null)
            : base(targetName, trgtGrpRows, colNames)
        {
            //if (credential == null)
            //    Credential = new ALCredential(ALCredentialType.ADPassThrough);
            //Databases = RepCache.LoadSqlDatabases(Name);        // Load the target with latest list of databases
            //TypeCode = TargetTypeCodes[this.GetType().Name];    // Load the actual type code
        }

        public TargetSql()
        {
        }
    }
}
