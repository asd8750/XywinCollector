using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;

using CollectorCore.Sql;

namespace CollectorCore
{
    /// <inheritdoc />
    /// <summary>
    /// SQL Server -- Repository def for Sql Server
    /// 
    /// </summary>
    public class RepProviderSQL : RepProviderBase
    {
      
        //  Constants
        //
        // SQL Server variable length datatypes
        //
        protected List<string> VarLenDataTypes = new List<string> {"varchar", "nvarchar", "char", "nchar", "String"};

        public override List<string> VariableLengthDataTypes => VarLenDataTypes; // Return reference to the list

        public override Dictionary<string, ResultSignatureCol> StdSysCols => TargetSql.StdSysCols; // Reference the SQL specific standard col info

        //  Schema Methods
        //
        public override bool SchemaExists(string schemaName)
        {
            int schCnt = 0; // Number of matching schemas
            string tSqlCommand = string.Format("SELECT COUNT(*) FROM sys.schemas WHERE name = '{0}'", schemaName);

            schCnt = (int?) ExecuteScalarQuery(tSqlCommand) ?? 0; // Get the schema count
            return (schCnt != 0); // Return the schema count
        }

        public override void CreateSchema(string schemaName)
        {
            string tSqlCommand = string.Format("CREATE SCHEMA [{0}] AUTHORIZATION [dbo]",
                schemaName);
            ExecuteSqlCommand(tSqlCommand); // Submit a query to the repository that returns no data
        }



        // =============================================================================================================
        //
        //  Table Methods - Small 
        //
        // =============================================================================================================
        public override ResultSignature TableExists(string schemaName, string tableName)
        {
            string strExists = string.Format(
                @"SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = '{0}' AND  TABLE_NAME = '{1}' ",
                schemaName,
                tableName);

            //  First, test for table existance
            //
            int tabCnt = 0; // Number of matching tables
            tabCnt = (int) ExecuteScalarQuery(strExists); // Get the schema count
            if (tabCnt == 0)
                return null; // No table found

            //  Next, determine the table column signature
            //
            string strSig = string.Format(@"SELECT * FROM [{0}].[{1}] WHERE (1=0); ",
                schemaName,
                tableName);

            using (RepQuery rSig = SubmitSqlToRepository(strSig)) // Send a query to return the table schema only
                return (rSig.Signature); // Return the schema count
        }


        public override void DropTable(string schemaName, string tableName)
        {
            string sqlTableDrop = string.Format("DROP TABLE [{0}].[{1}]; ",
                schemaName,
                tableName);

            if (TableExists(schemaName, tableName) != null)
                ExecuteSqlCommand(sqlTableDrop);
        }



        // =============================================================================================================
        //
        //  Table Methods - Signature
        //
        // ============================================================================================================
        public override ResultSignature GetTableSignature(string schemaName, string tableName)
        {
            string sqlGetSig = string.Format(@"SELECT FROM [{0}].[{1}] WHERE 1=0 ",
                schemaName,
                tableName);

            using (RepQuery results = SubmitSqlToRepository(sqlGetSig)) // Submit the table informational query
                return results.Signature;
        }


        public override void AddTableColumn(TableDef tDef, ResultSignatureCol rsCol)
        {
            string sqlAddCol =
                string.Format("ALTER TABLE {0} ADD [{1}] {2} NULL;\n",
                    tDef.FullTableName,
                    rsCol.Name,
                    rsCol.PersistDataSpec);
            ExecuteSqlCommand(sqlAddCol); // Submit the table change command
        }


        public override void AlterTableColumn(TableDef tDef, ResultSignatureCol rsCol)
        {
            string sqlAlterCol =
                string.Format("ALTER TABLE {0} ALTER COLUMN [{1}] VARCHAR({2});\n",
                    tDef.FullTableName,
                    rsCol.Name,
                    rsCol.MaxLength);
            ExecuteSqlCommand(sqlAlterCol); // Submit the table informational query
        }


        // =============================================================================================================
        //
        //  Table Methods - Large 
        //
        // =============================================================================================================

        public override void DataTableInsert(TableDef tDef, TargetRequest tReq)
        {
            //
            //  Build a temp table matching the datatables
            //

            //TODO: Start transaction

            //TODO: Add any system columns plus content to each input row

            //TODO: Bulk insert into a temp/staging table

            //  
            //  Add any system columns and the associated initial value
            //
            foreach (ResultSignatureCol tabCol in tDef.TableSig.Columns.Where(p => p.IsSystemCol))
            {
                if (!tReq.ResultTable.Columns.Contains(tabCol.Name)
                ) // Does the TargetRequest result table contain this column?
                {
                    DataColumn newCol = null;
                    switch (tabCol.Label.ToLower()) // The TargetResult datatable lacks this column, add it
                    {
                        case "#timenow":
                            newCol = new DataColumn(){
                                DataType = System.Type.GetType(tabCol.ClrDataType),
                                ColumnName = tabCol.Name,
                                DefaultValue = DateTime.UtcNow
                            };
                            break;

                        case "#capturedatetime":
                            newCol = new DataColumn(){
                                DataType = System.Type.GetType(tabCol.ClrDataType),
                                ColumnName = tabCol.Name,
                                DefaultValue = tReq.CaptureTime
                            };
                            break;

                        case "#targetcode":
                            newCol = new DataColumn(){
                                DataType = System.Type.GetType(tabCol.ClrDataType),
                                ColumnName = tabCol.Name,
                                DefaultValue = tReq.Target.Code
                            };
                            break;

                        case "#targetname":
                            newCol = new DataColumn(){
                                DataType = System.Type.GetType(tabCol.ClrDataType),
                                ColumnName = tabCol.Name,
                                DefaultValue = tReq.Target.Name
                            };
                            break;
                    }

                    if (newCol != null)
                        tReq.ResultTable.Columns
                            .Add(newCol); // Add any required system column to the initial TargetRequest results datatable
                }
            }

            //
            //  Bulk insert the datatable to the repository table
            //
            TargetConnectionSQL RepConnSql = (TargetConnectionSQL) RepConn; // Cast the RepConn as reference to the SQL derived version

            if (!RepConnSql.IsOpen)
                RepConnSql.Open();
            SqlTransaction insTransaction = RepConnSql.DbConn.BeginTransaction(); // Start a transaction
            try
            {
                //
                //  Setup to perform the SqlBulkInsert into a temp table
                //
                using (SqlBulkCopy sqlBlk = new SqlBulkCopy(RepConnSql.DbConn,
                    SqlBulkCopyOptions.TableLock,
                    insTransaction))
                {
                    tReq.CurrentQueryText = string.Format("Bulk table insert: {0}", tDef.FullTableName);
                    sqlBlk.DestinationTableName = tDef.FullTableName;
                    sqlBlk.BulkCopyTimeout = 120; // Timeout in seconds for bulk insert
                    sqlBlk.BatchSize = 10000;

                    foreach (var column in tReq.ResultTable.Columns)
                        sqlBlk.ColumnMappings.Add(column.ToString(),
                            column.ToString());
                    sqlBlk.WriteToServer(tReq.ResultTable);
                    tReq.CurrentQueryText = "";
                }

                if (insTransaction != null) // Success -- Commit
                    insTransaction.Commit();
            }
            catch (Exception ex)
            {
                tReq.CaughtException = new ApplicationException("RepProviderSql: BulkInsert failed", ex);
                if (insTransaction != null)
                    insTransaction.Rollback(); // Failure -- Rollback
                throw tReq.CaughtException; // Rethrow the exception
            }
        }



        public override void CreateTable(string schemaName, string tableName, ResultSignature tSig, ConfigQuery cnfQry)
        {
            string sqlCreateTable = ""; // Hold the completed strings here

            StringBuilder sbTrans = new StringBuilder(); // hold the full transaction text
            StringBuilder sbStmt = new StringBuilder(); // Hold the current statement

            //  Make sure the schema exists
            //
            if (!SchemaExists(schemaName))
                CreateSchema(schemaName);

            //  Start constructing the Table TSQL
            //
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

                ExecuteSqlCommand(CreateTableIndexSql);
            }

            catch (Exception ex)
            {
                throw new ApplicationException("CreateTableSQL error", ex);
            }
        }


        public override void CreateIndex(string schemaName, string tableName, ResultSignature tSig, ConfigQuery cnfQry,
            ConfigQueryIndex cqi)
        {
            StringBuilder sbTrans = new StringBuilder(); // hold the full transaction text
            StringBuilder sbStmt = new StringBuilder(); // Hold the current statement

            try
            {
                sbTrans.AppendLine("BEGIN TRANSACTION; "); // Begin the transaction;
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

                    sbTrans.Append(sbStmt); // Append this statement with the mIN TRANSACION STREAM
                    sbStmt.Clear();
                }

                sbTrans.AppendLine("COMMIT TRANSACTION; ");
                string CreateTableIndexSql = sbTrans.ToString();

                ExecuteSqlCommand(CreateTableIndexSql);
            }
            catch (Exception ex)
            {
                throw new ApplicationException("CreateTableSQL error", ex);
            }
        }



        public void MergeTables(TableDef srcTable, TableDef dstTable, bool keepDupRows = true)
        {

            //  
            string sqlDelDups = @"
DELETE DST
    FROM {0} DST
        INNER JOIN {1} SRC
            ON (
                (DST.ColA = SRC.ColA) {2}
                );

INSERT INTO {0} (ColA,...)
    SELECT ColA,...
        FROM {1};
";


        //    StringBuilder sbCmd = new StringBuilder();
        //    bool needComma = false;

        //    //  Populate column name lists
        //    //
        //    List<string> colSrc = new List<string>();
        //    string iName = (cfq.PrimaryIndexOrdinal >= 0)
        //        ? cfq.Indexes[cfq.PrimaryIndexOrdinal].Name
        //        : "Unknown"; // Get the primary index name

        //    //  Start the build of the MERGE statement
        //    //
        //    sbCmd.AppendLine("WITH SRC AS ");

        //    //  Output the CTE select columns
        //    //
        //    sbCmd.AppendFormat("      ( SELECT \n", tempTableName);
        //    needComma = false;
        //    foreach (ResultSignatureCol sCol in TableSig.Columns)
        //    {
        //        if (rsltSig.Columns.Any(p => p.Name == sCol.Name) || (sCol.Ordinal < 0))
        //        {
        //            sbCmd.AppendFormat("                    {0}",
        //                (needComma ? "," : " "));

        //            if (sCol.Ordinal >= 0)
        //                sbCmd.AppendFormat("[{0}] \n",
        //                    sCol.Name);
        //            else
        //                sbCmd.AppendFormat("{0} AS [{1}] \n",
        //                    sCol.TSqlParameterName,
        //                    sCol.Name);
        //            needComma = true;
        //        }
        //    }

        //    sbCmd.AppendFormat("           FROM {0} ) \n", tempTableName);


        //    sbCmd.AppendFormat("    MERGE INTO {0} DST \n", FullTableName);
        //    sbCmd.AppendLine("          USING SRC ON ");
        //    needComma = false;

        //    foreach (ConfigIndexColumn iCol in TableIndex(iName).Columns.Values) // TODO: 
        //    {
        //        if (iCol.Name == null)
        //            throw new ApplicationException("Test point 1");

        //        sbCmd.AppendFormat("                {0}(SRC.[{1}] = DST.[{1}]) \n", (needComma ? " AND " : ""),
        //            iCol.Name);
        //        needComma = true;
        //    }

        //    sbCmd.AppendLine("          WHEN MATCHED THEN");
        //    sbCmd.AppendLine("              UPDATE SET ");
        //    needComma = false;

        //    foreach (ResultSignatureCol sCol in TableSig.Columns)
        //    {
        //        if (TableIndex(iName).Columns.ContainsKey(sCol.Label)) continue;
        //        if (rsltSig.Columns.All(p => p.Name != sCol.Name) && (sCol.Ordinal >= 0))
        //            continue;
        //        sbCmd.AppendFormat("                    {0}[{1}] = SRC.[{1}] \n",
        //            (needComma ? "," : ""),
        //            sCol.Name);
        //        needComma = true;
        //    }

        //    sbCmd.AppendLine("          WHEN NOT MATCHED BY TARGET THEN ");
        //    sbCmd.AppendLine("              INSERT (");
        //    needComma = false;
        //    foreach (ResultSignatureCol sCol in TableSig.Columns)
        //    {
        //        if (sCol.Ordinal >= 0)
        //        {
        //            if (rsltSig.Columns.Any(p => p.Name == sCol.Name))
        //                sbCmd.AppendFormat("                    {0}[{1}] \n", (needComma ? "," : ""), sCol.Name);
        //            else
        //                continue;
        //        }
        //        else
        //            sbCmd.AppendFormat("                    {0}[{1}] \n", (needComma ? "," : ""), sCol.Name);

        //        needComma = true;
        //    }

        //    sbCmd.AppendLine("                  ) ");

        //    sbCmd.AppendLine("                  VALUES (");
        //    needComma = false;
        //    foreach (ResultSignatureCol sCol in TableSig.Columns)
        //    {
        //        if (sCol.Ordinal >= 0)
        //        {
        //            if (rsltSig.Columns.Any(p => p.Name == sCol.Name))
        //                sbCmd.AppendFormat("                            {0}SRC.[{1}] \n",
        //                    (needComma ? "," : ""),
        //                    sCol.Name);
        //            else
        //                continue;
        //        }
        //        else
        //            sbCmd.AppendFormat("                            {0}SRC.[{1}] \n", (needComma ? "," : ""),
        //                sCol.Name);

        //        needComma = true;
        //    }

        //    sbCmd.AppendLine("                           ); ");

        //    MergeDataSqlBulk = sbCmd.ToString();
        //    sbCmd.Clear();
        }




        //
        //  Constructor
        //
        public RepProviderSQL(TargetBase repTarget)
            : base(repTarget) { }
    }
}
