using System;
using System.Collections.Generic;
using System.Data;

namespace CollectorCore
{
    /// <summary>
    /// Class to define a basic query to and from the repository
    /// </summary>
    public class RepQuery
    {
        public string QueryText = String.Empty;  // Query text
        public DataTable ResultTable = null;
        public ResultSignature Signature = null;
        public int RowCount = 0;
        public bool WasSuccessful = false;
        public Exception CapturedException = null;

        public RepQuery(string sqlCmd)
        {
            QueryText = sqlCmd;
        }
    }


    /// <summary>
    /// Base class RepProviderBase defines the interface between the application and th data repository
    /// </summary>
    public class RepProviderBase
    {
        protected TargetBase RepTarget = null;  // Reference to the repository Target
        protected TargetConnectionBase RepConn = null;  // Reference to the repository database connection

        //
        //  DDL Statements
        //
        //  Schema Methods
        //
        public virtual bool SchemaExists(string schemaName)
        {
            throw new ApplicationException("Method not implemented");
        }

        public virtual void CreateSchema(string schemaName)
        {
            throw new ApplicationException("Method not implemented");
        }

        //
        //  Table Methods
        //
        public virtual ResultSignature TableExists(string schemaName, string tableName)
        {
            throw new ApplicationException("Method not implemented");
        }

        public virtual void CreateTable(string schemaName, string tableName, ResultSignature tSig, ConfigQuery cnfQry)
        {
            throw new ApplicationException("Method not implemented");
        }


        public virtual void DropTable(string schemaName, string tableName)
        {
            throw new ApplicationException("Method not implemented");
        }

        public virtual ResultSignature GetTableSignature(string schemaName, string tableName)
        {
            throw new ApplicationException("Method not implemented");
        }

        public virtual void AddTableColumn(TableDef tDef, ResultSignatureCol rsCol)
        {
            throw new ApplicationException("Method not implemented");
        }

        public virtual void AlterTableColumn(TableDef tDef, ResultSignatureCol rsCol)
        {
            throw new ApplicationException("Method not implemented");
        }


        //  Index operations
        //
        public virtual void CreateIndex(string schemaName, string tableName, ResultSignature tSig, ConfigQuery cnfQry, ConfigQueryIndex cqi)
        {
            throw new ApplicationException("Method not implemented");
        }

        public virtual void DropIndex(TableDef tDef, string indexName)
        {
            throw new ApplicationException("Method not implemented");
        }

        //public virtual RepDbTableList GetTableList()
        //{
        //    throw new ApplicationException("Method not implemented");
        //}


        // =============================================================================================================
        //
        //  Method for Submitting Queries to the Repository
        //
        // =============================================================================================================
        protected object ExecuteScalarQuery(string sqlCntCmd)
        {
            object scObj = null; // resultant object
            RepQuery results = SubmitSqlToRepository(sqlCntCmd);
            if ((bool)results.WasSuccessful)
            {
                if (results.RowCount > 0) // 
                    scObj = results.ResultTable.Rows[0][0]; // Get the returned schema count
                results.ResultTable.Clear();  // Clear the datatable
            }

            return scObj; // Return the count value from the query
        }


        protected RepQuery SubmitSqlToRepository(string sqlCmd)
        {
            RepQuery results = new RepQuery(sqlCmd);
            if (!RepConn.IsOpen) RepConn.Open();  // Make sure the repository connection is open

            using (TargetRequest tReq = new TargetRequest(null, RepTarget, sqlCmd))
            {
                TReqReturnStatus status = RepConn.ExecuteTargetRequest(tReq);  // Submit the SQL command to the repository
                results.WasSuccessful = tReq.WasSuccessful;
                if (tReq.WasSuccessful)
                {
                    results.ResultTable = tReq.ResultTable;  // Any returned DataTable
                    results.Signature = tReq.ResultSignature; // Data signature
                    results.RowCount = tReq.ResultTable?.Rows.Count ?? 0;  // Number of rows
                }
                else
                {
                    results.CapturedException = tReq.CaughtException;  // Any captured error
                }
            }
            return results;  // Return the query results
        }


        // =============================================================================================================
        //
        //  Constructors
        //
        // =============================================================================================================
        public RepProviderBase(TargetBase repTarget)
        {
            RepTarget = repTarget;
            RepConn = RepTarget.CreateTargetConnection();  // Get a connection to the rpository
        }
    }
}
