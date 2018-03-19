using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;

namespace CollectorCore
{
    public class RepProviderSQL : RepProviderBase
    {

        //  DDL Statements
        //
        //  Schema Methods
        //
        public override bool SchemaExists(string schemaName)
        {
            int schCnt = 0; // Number of matching schemas
            string tSqlCommand = string.Format("SELECT COUNT(*) FROM sys.schemas WHERE name = '{0}'", schemaName);

            schCnt = (int?)ExecuteScalarQuery(tSqlCommand) ?? 0; // Get the schema count
            return (schCnt != 0); // Return the schema count
        }

        public override void CreateSchema(string schemaName)
        {
            string tSqlCommand = string.Format("CREATE SCHEMA [{0}] AUTHORIZATION [dbo]",
                schemaName);
            SubmitSqlToTarget(tSqlCommand); // Submit a query to the repository that returns no data
        }


        // Table Methods
        //
        public override bool TableExists(string schemaName, string tableName)
        {
            string strExists = string.Format(@"SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = '{0}' AND  TABLE_NAME = '{1}' ",
                schemaName,
                tableName);

            int tabCnt = 0; // Number of matching tables
            tabCnt = (int) ExecuteScalarQuery(strExists); // Get the schema count
            return (tabCnt != 0); // Return the schema count
        }


        public override void DropTable(string schemaName, string tableName)
        {
            string sqlTableDrop = string.Format("DROP TABLE [{0}].[{1}]; ",
                schemaName,
                tableName);

            if (TableExists(schemaName, tableName))
                SubmitSqlToTarget(sqlTableDrop);
        }


        public override ResultSignature GetTableSignature(string schemaName, string tableName)
        {
            string sqlGetSig = string.Format(@"SELECT FROM [{0}].[{1}] WHERE 1=0 ",
                schemaName,
                tableName);

            Dictionary<string, object> results = SubmitSqlToTarget(sqlGetSig); // Submit the table informational query

            return (ResultSignature) results["Signature"];
        }


        public override void AddTableColumn(TableDef tDef, ResultSignatureCol rsCol)
        {
            string sqlAddCol = 
            string.Format("ALTER TABLE {0} ADD [{1}] {2} NULL;\n",
                tDef.FullTableName,
                rsCol.Name,
                rsCol.PersistDataSpec);
        }


        public override void AlterTableColumn(TableDef tDef, ResultSignatureCol rsCol)
        {
            string sqlAlterCol =
            string.Format("ALTER TABLE {0} ALTER COLUMN [{1}] VARCHAR({2});\n",
                tDef.FullTableName,
                rsCol.Name,
                rsCol.MaxLength);
        }


        // =============================================================================================================
        //
        //  Table Methods - Large 
        //
        // =============================================================================================================

        public override void CreateTable(string schemaName, string tableName, ResultSignature tSig, ConfigQuery cnfQry)
        {
            string sqlCreateTable = ""; // Hold the completed strings here

            StringBuilder sbTrans = new StringBuilder(); // hold the full transaction text
            StringBuilder sbStmt = new StringBuilder(); // Hold the current statement

            try
            {
                bool needComma = false;
                sbTrans.AppendLine("BEGIN TRANSACTION; "); // Begin the transaction;

                //  Build the CREATE TABLE command
                //
                sbStmt.AppendFormat("CREATE TABLE [{0}].[{1}] ( \n", schemaName, tableName);

                needComma = false;
                foreach (ResultSignatureCol tabCol in tSig.Columns)
                {
                    //TODO: Add primary key info
                    sbStmt.AppendFormat(
                        "  {0}[{1}] {2} {3}  \n",
                        (needComma) ? "," : " ",
                        tabCol.Name,
                        tabCol.PersistDataSpec,
                        (tabCol.IsNullable) ? "NULL " : "NOT NULL");
                    needComma = true;
                }

                // Add the primary key/index constraint
                //
                sbStmt.AppendLine(") ON [PRIMARY] \n");
                sbStmt.AppendLine("");

                sqlCreateTable = sbStmt.ToString(); // capture the completed CREATE TABLE statement

                sbTrans.Append(sbStmt); // Append the full statement to the transaction TSQL
                sbStmt.Clear();

                //  Build the CREATE INDEX command
                //
                //string pkIndexName = "";
                //ConfigQueryIndex pkIndex = null;
                //if (TableIndexes.Count > 0)
                //{
                //    pkIndexName = TableIndexes[0].Name; // First entry is our primary index
                //    pkIndex = TableIndex(pkIndexName); // And its constituent columns
                //}

                foreach (ConfigQueryIndex cfi in (cnfQry.Indexes.OrderByDescending(ci =>
                    ((ci.IsPrimaryKey) ? 100 : 0) + ((ci.IsUnique) ? 10 : 0))))
                {
                    if (cfi.IsPrimaryKey)
                        sbStmt.AppendFormat("CREATE UNIQUE CLUSTERED INDEX [CI_");
                    else if (cfi.IsUnique)
                        sbStmt.AppendFormat("CREATE UNIQUE NONCLUSTERED INDEX [UNCI_");
                    else
                        sbStmt.AppendFormat("CREATE NONCLUSTERED INDEX [NCI_");

                    sbStmt.AppendFormat(
                        "{0}_{3}] ON [{1}].[{2}] ( \n",
                        tableName.Replace(".", ""),
                        schemaName,
                        tableName,
                        cfi.Name);

                    needComma = false;
                    foreach (ConfigIndexColumn iCol in cfi.Columns.Values)
                    {
                        if (tSig[iCol.Label] == null)
                            throw new ApplicationException(
                                string.Format(
                                    "Cannot find Index column: {0}",
                                    iCol.Name));
                        sbStmt.AppendFormat(
                            "    {0}[{1}] {2} \n",
                            ((needComma) ? "," : " "),
                            tSig[iCol.Label].Name,
                            iCol.OrderAsc ? "ASC" : "DESC");
                        needComma = true;
                    }

                    sbStmt.AppendLine(
                        ") WITH (PAD_INDEX = OFF" +
                        ", STATISTICS_NORECOMPUTE = OFF" +
                        ", SORT_IN_TEMPDB = ON" +
                        ", DATA_COMPRESSION = PAGE" +
                        ", DROP_EXISTING = OFF" +
                        ", ONLINE = OFF" +
                        ", ALLOW_ROW_LOCKS = ON" +
                        ", ALLOW_PAGE_LOCKS = ON) ON [PRIMARY] \n");

                    sbTrans.Append(sbStmt); // Append this statement with the mIN TRANSACION STREAM
                    sbStmt.Clear();
                }

                sbTrans.AppendLine("COMMIT TRANSACTION; ");
                string CreateTableIndexSql = sbTrans.ToString();

                SubmitSqlToTarget(CreateTableIndexSql);
            }

            catch (Exception ex)
            {
                throw new ApplicationException("CreateTableSQL error", ex);
            }
        }


        public override void CreateIndex(string schemaName, string tableName, ResultSignature tSig, ConfigQuery cnfQry, ConfigQueryIndex cqi)
        {
            StringBuilder sbTrans = new StringBuilder(); // hold the full transaction text
            StringBuilder sbStmt = new StringBuilder(); // Hold the current statement

            try
            {
                sbTrans.AppendLine("BEGIN TRANSACTION; "); // Begin the transaction;
                foreach (ConfigQueryIndex cfi in (cnfQry.Indexes.OrderByDescending(ci => ((ci.IsPrimaryKey) ? 100 : 0) + ((ci.IsUnique) ? 10 : 0))))
                {
                    if (cfi.IsPrimaryKey)
                        sbStmt.AppendFormat("CREATE UNIQUE CLUSTERED INDEX [CI_");
                    else if (cfi.IsUnique)
                        sbStmt.AppendFormat("CREATE UNIQUE NONCLUSTERED INDEX [UNCI_");
                    else
                        sbStmt.AppendFormat("CREATE NONCLUSTERED INDEX [NCI_");

                    sbStmt.AppendFormat(
                        "{0}_{3}] ON [{1}].[{2}] ( \n",
                        tableName.Replace(".", ""),
                        schemaName,
                        tableName,
                        cfi.Name);

                    bool needComma = false;
                    foreach (ConfigIndexColumn iCol in cfi.Columns.Values)
                    {
                        if (tSig[iCol.Label] == null)
                            throw new ApplicationException(
                                string.Format(
                                    "Cannot find Index column: {0}",
                                    iCol.Name));
                        sbStmt.AppendFormat(
                            "    {0}[{1}] {2} \n",
                            ((needComma) ? "," : " "),
                            tSig[iCol.Label].Name,
                            iCol.OrderAsc ? "ASC" : "DESC");
                        needComma = true;
                    }

                    sbStmt.AppendLine(
                        ") WITH (PAD_INDEX = OFF" +
                        ", STATISTICS_NORECOMPUTE = OFF" +
                        ", SORT_IN_TEMPDB = ON" +
                        ", DATA_COMPRESSION = PAGE" +
                        ", DROP_EXISTING = OFF" +
                        ", ONLINE = OFF" +
                        ", ALLOW_ROW_LOCKS = ON" +
                        ", ALLOW_PAGE_LOCKS = ON) ON [PRIMARY] \n");

                    sbTrans.Append(sbStmt);  // Append this statement with the mIN TRANSACION STREAM
                    sbStmt.Clear();
                }
                sbTrans.AppendLine("COMMIT TRANSACTION; ");
                string CreateTableIndexSql = sbTrans.ToString();

                SubmitSqlToTarget(CreateTableIndexSql);
            }
            catch (Exception ex)
            {
                throw new ApplicationException("CreateTableSQL error", ex);
            }
        }


        // =============================================================================================================
        //
        //  Provider Data Methods
        //
        // =============================================================================================================
        private object ExecuteScalarQuery(string sqlCntCmd)
        {
            object scObj = null; // resultant object
            Dictionary<string, object> results = SubmitSqlToTarget(sqlCntCmd);
            if ((bool) results["WasSuccessful"])
            {
                if ((int) results["Count"] > 0) // 
                    scObj = ((DataTable) results["DataTable"]).Rows[0][0]; // Get the returned schema count
                ((DataTable)results["DataTable"]).Clear();  // Clear the datatable
            }

            return scObj; // Return the count value from the query
        }


        private Dictionary<string, object> SubmitSqlToTarget(string sqlCmd)
        {
            Dictionary<string, object> results = new Dictionary<string, object>();
            if (!RepConn.IsOpen) RepConn.Open();  // Make sure the repository connection is open

            using (TargetRequest tReq = new TargetRequest(null, RepTarget, sqlCmd))
            {
                TReqReturnStatus status = RepConn.ExecuteTargetRequest(tReq);  // Submit the SQL command to the repository
                results.Add("WasSuccessful", tReq.WasSuccessful);
                if (tReq.WasSuccessful)
                {
                    results.Add("DataTable", tReq.ResultTable);  // Any returned DataTable
                    results.Add("Signature", tReq.ResultSignature); // Data signature
                    results.Add("Count", tReq.ResultTable?.Rows.Count ?? 0);  // Number of rows
                }
                else
                {
                    results.Add("DataTable", null);  // Any returned DataTable
                    results.Add("Signature", null); // Data signature
                    results.Add("Count", 0);  // Number of rows
                    results.Add("Exception", tReq.CaughtException);  // Any captured error
                }
            }
            return results;  // Return the query results
        }

        //
        //  Constructor
        //
        public RepProviderSQL(TargetBase repTarget)
            : base(repTarget) { }
    }
}
