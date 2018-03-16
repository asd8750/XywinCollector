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
        public override bool SchemaExists(string schemaName)
        {
            int schCnt = 0; // Number of matching schemas
            string tSqlCommand = string.Format("SELECT COUNT(*) FROM sys.schemas WHERE name = '{0}'", schemaName);

            schCnt = ExecuteScalarQuery(tSqlCommand); // Get the schema count
            return (schCnt != 0); // Return the schema count
        }

        public override void CreateSchema(string schemaName)
        {
            string tSqlCommand = string.Format("CREATE SCHEMA [{0}] AUTHORIZATION [dbo]",
                schemaName);
            SubmitSqlToTarget(tSqlCommand); // Submit a query to the repository that returns no data
        }

        public override bool TableExists(string schemaName, string tableName)
        {
            string strExists = string.Format(@"SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = '{0}' AND  TABLE_NAME = '{1}' ",
                schemaName,
                tableName);

            int tabCnt = 0; // Number of matching tables

            tabCnt = ExecuteScalarQuery(strExists); // Get the schema count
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


        //  Provider Data Methods
        //
        private int ExecuteScalarQuery(string sqlCntCmd)
        {
            int sCnt = -1; // Failed query if -1 returned
            Dictionary<string, object> results = SubmitSqlToTarget(sqlCntCmd);
            if ((bool) results["WasSuccessful"])
            {
                if ((int) results["Count"] > 0) // 
                    sCnt = (int) ((DataTable) results["DataTable"]).Rows[0][0]; // Get the returned schema count
                ((DataTable)results["DataTable"]).Clear();  // Clear the datatable
            }

            return sCnt; // Return the count value from the query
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
