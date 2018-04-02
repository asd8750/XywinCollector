using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;

namespace CollectorCore
{

    public class TableDef2
    {
        //  Public Properties
        //
        public string MergeDataSqlBulk { get; private set; }

        // ====================================================================================================
        //
        //  Methods - Table persist methods
        //
        // ====================================================================================================
        //public void PersistTableBulk(RepDbControlBase connRep, TargetRequest tReq)
        //{
        //    //
        //    //  Build a temp table matching the datatables
        //    //
        //    string importTableName = string.Format("{0}_{1}",
        //        SchemaName,
        //        TableName);
        //    string importFullTableName = string.Format("[{0}].[{1}]",
        //        "Import",
        //        importTableName);
        //    SqlTransaction insTransaction = null;
        //    try
        //    {
        //        if (connRep.TableExists("Import", importTableName))
        //            connRep.DropTable("Import", importTableName);

        //        //
        //        //  Drop any existing temp import table and create the table we need.
        //        //
        //        //insTransaction = connRep.BeginTransaction("Persist");
        //        string importTableSql = CreateImportTable(connRep,
        //            tReq,
        //            importFullTableName
        //            //,insTransaction
        //            );

        //        //
        //        //  Setup to perform the SqlBulkInsert into a temp table
        //        //
        //        using (SqlBulkCopy sqlBlk = new SqlBulkCopy((SqlConnection)connRep.DbConn,
        //            SqlBulkCopyOptions.TableLock,
        //            (SqlTransaction)(connRep.TrnContext)))
        //        {
        //            tReq.CurrentQueryText = string.Format("Bulk table insert: {0}", importFullTableName);
        //            sqlBlk.DestinationTableName = importFullTableName;
        //            sqlBlk.BulkCopyTimeout = 120; // Timeout in seconds for bulk insert
        //            sqlBlk.BatchSize = 10000;

        //            foreach (var column in tReq.ResultTable.Columns)
        //                sqlBlk.ColumnMappings.Add(column.ToString(),
        //                    column.ToString());
        //            sqlBlk.WriteToServer(tReq.ResultTable);
        //            tReq.CurrentQueryText = "";
        //        }

        //        //
        //        //  Prepare system value parameters
        //        //
        //        BuildMergeDataSqlBulk(tReq.ResultSignature, importFullTableName);

        //        SqlParameter prm = null;
        //        using (SqlCommand cmdSql = new SqlCommand(MergeDataSqlBulk,(SqlConnection)connRep.DbConn))
        //        {
        //            //  Now add the system columns
        //            //
        //            foreach (ResultSignatureCol tabCol in TableSig.Columns.Where(p => p.Ordinal < 0))
        //            {
        //                switch (tabCol.Label.ToLower())
        //                {
        //                    case "#timenow":
        //                        prm = new SqlParameter(tabCol.TSqlParameterName, SqlDbType.DateTime); // The current time in UTC
        //                        prm.Value = DateTime.UtcNow;
        //                        break;

        //                    case "#capturedatetime":
        //                        prm = new SqlParameter(tabCol.TSqlParameterName, SqlDbType.DateTime); // The supplied date and time
        //                        prm.Value = tReq.CaptureTime;
        //                        break;

        //                    case "#targetcode":
        //                        prm = new SqlParameter(tabCol.TSqlParameterName, SqlDbType.Int); // The current target code
        //                        prm.Value = tReq.Target.Code;
        //                        break;

        //                    case "#targetname":
        //                        prm = new SqlParameter(tabCol.TSqlParameterName, SqlDbType.VarChar, 128); // The current target name
        //                        prm.Value = tReq.Target.Name;
        //                        break;
        //                }
        //                cmdSql.Parameters.Add(prm);
        //            }

        //            //TODO: cmdSql.CommandTimeout = tReq.RequestingTU.MC.MConfig.RepoCommandTimeout;

        //            tReq.CurrentQueryText = MergeDataSqlBulk;

        //            connRep.ExecuteNonQuery(cmdSql,true);
        //            cmdSql.Parameters.Clear();
        //            connRep.CommitTransaction();
        //        }
        //        connRep.DropTable("Import", importTableName);

        //    }
        //    catch (Exception ex)
        //    {
        //        tReq.CaughtException = new ApplicationException(String.Format("TableDefPersist: SQL: {0}",
        //            MergeDataSqlBulk),
        //            ex);
        //        if (insTransaction != null)
        //            insTransaction.Rollback();
        //        throw tReq.CaughtException; // Rethrow the exception
        //    }
        //}


        private void BuildMergeDataSqlBulk(ResultSignature rsltSig, string tempTableName)
        {
            StringBuilder sbCmd = new StringBuilder();
            bool needComma = false;
            ConfigQuery cfq = BaseCnfQuery;

            //  Populate column name lists
            //
            List<string> colSrc = new List<string>();
            string iName = (cfq.PrimaryIndexOrdinal >= 0) ? cfq.Indexes[cfq.PrimaryIndexOrdinal].Name : "Unknown"; // Get the primary index name

            //  Start the build of the MERGE statement
            //
            sbCmd.AppendLine("WITH SRC AS ");

            //  Output the CTE select columns
            //
            sbCmd.AppendFormat("      ( SELECT \n", tempTableName);
            needComma = false;
            foreach (ResultSignatureCol sCol in TableSig.Columns)
            {
                if (rsltSig.Columns.Any(p => p.Name == sCol.Name) || (sCol.Ordinal < 0))
                {
                    sbCmd.AppendFormat("                    {0}",
                        (needComma ? "," : " "));

                    if (sCol.Ordinal >= 0)
                        sbCmd.AppendFormat("[{0}] \n",
                            sCol.Name);
                    else
                        sbCmd.AppendFormat("{0} AS [{1}] \n",
                            sCol.TSqlParameterName,
                            sCol.Name);
                    needComma = true;
                }
            }
            sbCmd.AppendFormat("           FROM {0} ) \n", tempTableName);


            sbCmd.AppendFormat("    MERGE INTO {0} DST \n", FullTableName);
            sbCmd.AppendLine("          USING SRC ON ");
            needComma = false;

            foreach (ConfigIndexColumn iCol in TableIndex(iName).Columns.Values) // TODO: 
            {
                if (iCol.Name == null)
                    throw new ApplicationException("Test point 1");

                sbCmd.AppendFormat("                {0}(SRC.[{1}] = DST.[{1}]) \n", (needComma ? " AND " : ""),
                    iCol.Name);
                needComma = true;
            }

            sbCmd.AppendLine("          WHEN MATCHED THEN");
            sbCmd.AppendLine("              UPDATE SET ");
            needComma = false;

            foreach (ResultSignatureCol sCol in TableSig.Columns)
            {
                if (TableIndex(iName).Columns.ContainsKey(sCol.Label)) continue;
                if (rsltSig.Columns.All(p => p.Name != sCol.Name) && (sCol.Ordinal >= 0))
                    continue;
                sbCmd.AppendFormat("                    {0}[{1}] = SRC.[{1}] \n",
                    (needComma ? "," : ""),
                    sCol.Name);
                needComma = true;
            }

            sbCmd.AppendLine("          WHEN NOT MATCHED BY TARGET THEN ");
            sbCmd.AppendLine("              INSERT (");
            needComma = false;
            foreach (ResultSignatureCol sCol in TableSig.Columns)
            {
                if (sCol.Ordinal >= 0)
                {
                    if (rsltSig.Columns.Any(p => p.Name == sCol.Name))
                        sbCmd.AppendFormat("                    {0}[{1}] \n", (needComma ? "," : ""), sCol.Name);
                    else
                        continue;
                }
                else
                    sbCmd.AppendFormat("                    {0}[{1}] \n", (needComma ? "," : ""), sCol.Name);
                needComma = true;
            }
            sbCmd.AppendLine("                  ) ");

            sbCmd.AppendLine("                  VALUES (");
            needComma = false;
            foreach (ResultSignatureCol sCol in TableSig.Columns)
            {
                if (sCol.Ordinal >= 0)
                {
                    if (rsltSig.Columns.Any(p => p.Name == sCol.Name))
                        sbCmd.AppendFormat("                            {0}SRC.[{1}] \n",
                            (needComma ? "," : ""),
                            sCol.Name);
                    else
                        continue;
                }
                else
                    sbCmd.AppendFormat("                            {0}SRC.[{1}] \n", (needComma ? "," : ""), sCol.Name);

                needComma = true;
            }
            sbCmd.AppendLine("                           ); ");

            MergeDataSqlBulk = sbCmd.ToString();
            sbCmd.Clear();
        }


        //
        //  Table / Index Manipulation Methods
        //
        private string CreateImportTable(RepDbControlBase connRep, TargetRequest tReq, string tmpFullTableName, bool useTransaction = false)
        {
            StringBuilder sbCmd = new StringBuilder();

            //  Build the CREATE TABLE command
            //
            sbCmd.AppendFormat("CREATE TABLE {0}  ( \n",
                tmpFullTableName);

            bool needComma = false;
            foreach (ResultSignatureCol tabCol in tReq.ResultSignature.Columns)
            {
                sbCmd.AppendFormat(
                    "  {0}[{1}] {2} NULL \n",
                    (needComma) ? "," : " ",
                    tabCol.Name,
                    tabCol.PersistDataSpec);
                needComma = true;
            }
            sbCmd.AppendLine(") ON [PRIMARY] \n");
            sbCmd.AppendLine("");

            string createTempTable = sbCmd.ToString();

            connRep.ExecuteNonQuery(createTempTable, useTransaction); // Alter the table to add the new column

            TableExists = true; // We now have a table
            return createTempTable;
        }

    }
}
