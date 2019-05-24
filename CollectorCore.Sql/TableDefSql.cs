using System;
using System.Collections.Generic;
using System.Text;

namespace CollectorCore.Sql
{

    public class TableDefSql : TableDef
    {
        public override string FullTableName => string.Format("[{0}].[{1}]", SchemaName, TableName);


        //protected override ResultSignature GetTableResultSignature(RepDbControlBase connRep)
        //{
        //    string srcText = string.Format("SELECT * FROM {0} WHERE 1=0", FullTableName);
        //    List<DbQueryResults> qryRSets = connRep.SubmitTableQuery(srcText);
        //    if (qryRSets.Count == 0) return null;
        //    return qryRSets[0].QuerySignature;
        //}


        //public override void CreateRepositoryTable(RepDbControlBase connRep, TargetRequest tReq)
        //public override void CreateRepositoryTable(RepDbControlBase connRep, ConfigQuery cnfQry, ResultSignature tabSig)
        //{
        //    try
        //    {
        //        StringBuilder sbCmd = new StringBuilder();
        //        StringBuilder sbTrn = new StringBuilder();

        //        sbTrn.AppendLine("BEGIN TRANSACTION; ");

        //        string sqlCreateTable = "";
        //        string sqlCreateIndex = "";

        //        bool needComma = false;

        //        //  Build the CREATE TABLE command
        //        //
        //        sbCmd.AppendFormat("CREATE TABLE {0} ( \n",
        //            FullTableName);

        //        needComma = false;
        //        foreach (ResultSignatureCol tabCol in TableSig.Columns)
        //        {
        //            //bool isKeyCol = (pkIndex != null) && (pkIndex.Columns.ContainsKey(tabCol.Label));
        //            sbCmd.AppendFormat(
        //                "  {0}[{1}] {2} {3} NULL \n",
        //                (needComma) ? "," : " ",
        //                tabCol.Name,
        //                tabCol.PersistDataSpec,
        //                (tabCol.IsNullable) ? " " : "NOT");
        //            needComma = true;
        //        }

        //        // Add the primary key/index constraint
        //        //
        //        sbCmd.AppendLine(") ON [PRIMARY] \n");
        //        sbCmd.AppendLine("");

        //        sqlCreateTable = sbCmd.ToString();

        //        //  Build the CREATE INDEX command
        //        //
        //        //string pkIndexName = "";
        //        //ConfigQueryIndex pkIndex = null;
        //        //if (TableIndexes.Count > 0)
        //        //{
        //        //    pkIndexName = TableIndexes[0].Name; // First entry is our primary index
        //        //    pkIndex = TableIndex(pkIndexName); // And its constituent columns
        //        //}

        //        foreach (ConfigQueryIndex cfi in CnfQuery.Indexes)
        //        {
        //            sbCmd.Clear();
        //            if (cfi.IsPrimaryKey)
        //                sbCmd.AppendFormat("CREATE UNIQUE CLUSTERED INDEX [CI_");
        //            else if (cfi.IsUnique)
        //                sbCmd.AppendFormat("CREATE UNIQUE NONCLUSTERED INDEX [UNCI_");
        //            else
        //                sbCmd.AppendFormat("CREATE NONCLUSTERED INDEX [NCI_");

        //            sbCmd.AppendFormat(
        //                "{0}_{2}] ON {1} ( \n",
        //                TableName.Replace(
        //                    ".",
        //                    ""),
        //                FullTableName,
        //                cfi.Name);

        //            needComma = false;
        //            foreach (ConfigIndexColumn iCol in cfi.Columns.Values)
        //            {
        //                if (TableSig[iCol.Label] == null)
        //                    throw new ApplicationException(
        //                        string.Format(
        //                            "Cannot find Index column: {0}",
        //                            iCol.Name));
        //                sbCmd.AppendFormat(
        //                    "    {0}[{1}] {2} \n",
        //                    ((needComma) ? "," : " "),
        //                    TableSig[iCol.Label].Name,
        //                    iCol.OrderAsc ? "ASC" : "DESC");
        //                needComma = true;
        //            }
        //            sbCmd.AppendLine(
        //                ") WITH (PAD_INDEX = OFF" +
        //                ", STATISTICS_NORECOMPUTE = OFF" +
        //                ", SORT_IN_TEMPDB = OFF" +
        //                ", DATA_COMPRESSION = PAGE" +
        //                ", DROP_EXISTING = OFF" +
        //                ", ONLINE = OFF" +
        //                ", ALLOW_ROW_LOCKS = ON" +
        //                ", ALLOW_PAGE_LOCKS = ON) ON [PRIMARY] \n");

        //            if (cfi.IsPrimaryKey)
        //                sqlCreateIndex = sbCmd.ToString() + sqlCreateIndex;
        //            else
        //                sqlCreateIndex = sqlCreateIndex + sbCmd.ToString();
        //        }

        //        sbTrn.Append(sqlCreateTable);
        //        sbTrn.Append(sqlCreateIndex);
        //        sbTrn.AppendLine("COMMIT TRANSACTION; ");
        //        string CreateTableIndexSql = sbTrn.ToString();

        //        if (!connRep.SchemaExists(SchemaName))
        //            connRep.CreateSchema(SchemaName);


        //        tReq.CurrentQueryText = CreateTableIndexSql; // Save the currently executed text
        //        connRep.ExecuteNonQuery(CreateTableIndexSql); // Submit the table creation script
        //        tReq.CurrentQueryText = "";
        //    }

        //    catch (Exception ex)
        //    {
        //        int a = 1;
        //    }

        //    TableExists = true; // We now have a table
        //}


        //  Constructor 
        //
        public TableDefSql(string schemaName, string tableName, ConfigQuery cnfQry)
            : base(schemaName, tableName, cnfQry)
        { }
    }
}
