using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace CollectorCore
{
    /// <summary>
    /// Class to define a basic query to and from the repository
    /// </summary>
    public class RepQuery : IDisposable
    {
        public string QueryText = String.Empty;  // Query text
        public DataTable ResultTable = null;
        public ResultSignature Signature = null;
        public int RowCount = 0;
        public bool WasSuccessful = false;
        public Exception CapturedException = null;

        public DataTable DetachDataTable()
        {
            DataTable _dt = ResultTable;
            ResultTable = null;
            return _dt;
        }

        public RepQuery(string sqlCmd)
        {
            QueryText = sqlCmd; 
        }

        public void Dispose()
        {
            ResultTable?.Clear();  // Release all data rows and columns
            ResultTable?.Dispose();
        }
    }


    /// <summary>
    /// Base class RepProviderBase defines the interface between the application and th data repository
    /// </summary>

    public class RepProviderBase : IDisposable
    {
        // =========================================================================================
        //
        //  Static Methods
        //
        // =========================================================================================
        public static RepProviderBase LoadRepProvider(MonitorControl mc)
        {
            RepProviderBase repObj = LoadRepProvider(mc, mc.RepProviderType, mc.RepTarget);
            return repObj;
        }

        public static RepProviderBase LoadRepProvider(MonitorControl mc, Type providerType, TargetBase repTarget)
        {
            //  Now instantiate the repository object
            //
            RepProviderBase newRepProvider =
                (RepProviderBase) Activator.CreateInstance(providerType,
                    new object[] {repTarget}); // Instantiate the QueryBase derived object

            return newRepProvider;
        }


        // =========================================================================================
        //
        //  Instance Methods
        //
        // =========================================================================================

        protected TargetBase RepTarget = null; // Reference to the repository Target
        protected TargetConnectionBase RepConn = null; // Reference to the repository database connection


        //  Constants
        //
        public virtual List<string> VariableLengthDataTypes => throw new NotImplementedException();

        public virtual Dictionary<string, ResultSignatureCol> StdSysCols => throw new NotImplementedException();


        //
        //  Connection Methods
        //
        public TargetConnectionBase CreateConnection()
        {
            return RepTarget.CreateTargetConnection();
        }

        public void CloseConnection(TargetConnectionBase repConnection) { }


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


        // =============================================================================================================
        //
        //  Table Methods
        //
        // =============================================================================================================
        public virtual TableDef CreateTableDef(string schemaName, string tableName)
        {
            throw new ApplicationException("CreateTableDef Method not implemented");
        }

        public virtual bool TableExists(string fullTableName)
        {
            throw new ApplicationException("TableExists Method not implemented");
        }

        public virtual void CreateTable(string schemaName, string tableName, ResultSignature tSig, ConfigQuery cnfQry)
        {
            throw new ApplicationException("CreateTable Method not implemented");
        }

        public virtual ResultSignature GetTableSignature(TableDef tDef)
        {
            throw new ApplicationException("GetTableSignature(tdef) Method not implemented");
        }

        public virtual ResultSignature GetTableSignature(string schemaName, string tableName)
        {
            throw new ApplicationException("GetTableSignature(s,t) Method not implemented");
        }


        public virtual void DropTable(string fullTableName)
        {
            throw new ApplicationException("DropTable Method not implemented");
        }



        // =============================================================================================================
        //
        //  Index operations
        //
        // =============================================================================================================
        public virtual void CreateIndex(string schemaName, string tableName,
                                        ResultSignature tSig, ConfigQuery cnfQry,
                                        ConfigQueryIndex cqi)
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
        //  Data Write operations
        //
        // =============================================================================================================
        public virtual void DataTableInsert(TableDef tDef, TargetRequest tReq)
        {
            throw new ApplicationException("Method not implemented");
        }

        public virtual void MergeTables(TableDef srcTable, TableDef dstTable, bool replaceDupRows = true)
        {
            throw new ApplicationException("Method not implemented");
        }



        // =============================================================================================================
        //
        //  Method for Signature comparisons and alterations
        //
        // =============================================================================================================
        public virtual void AddTableColumn(TableDef tDef, ResultSignatureCol rsCol)
        {
            throw new ApplicationException("Method not implemented");
        }

        public virtual void AlterTableColumn(TableDef tDef, ResultSignatureCol rsCol)
        {
            throw new ApplicationException("Method not implemented");
        }


        public virtual ResultSignature CompareSignatures(TableDef tDef, ResultSignature curSig, ResultSignature newSig, 
                                                         bool persistChanges = false)
        {
            // Add the query's columns to the table column signature
            //
            foreach (ResultSignatureCol tCol in newSig.Columns)
            {
                int cIdx = curSig.Columns.FindIndex(cs => (cs.Name == tCol.Name));
                if (cIdx < 0) // -1 means the new column does not exist in the table
                {
                    ResultSignatureCol newCol = tCol.Copy(); // Make a copy of the ResultSignatureCol
                    if (string.IsNullOrEmpty(newCol.Label)) newCol.Label = newCol.Name;
                    curSig.AddColumn(newCol);
                    if (persistChanges)
                    {
                        AddTableColumn(tDef, newCol); // Have the repository add the column to the persisted table                        
                    }

                }

                else if (VariableLengthDataTypes.Any(p => tCol.PersistDataSpec
                                                              .StartsWith(p, StringComparison.InvariantCultureIgnoreCase)))
                {
                    if (tCol.MaxLength > curSig.Columns[cIdx].MaxLength)
                    {
                        curSig.Columns[cIdx].MaxLength = tCol.MaxLength;
                        if (persistChanges)
                            AlterTableColumn(tDef, tCol);
                    }
                }

            }

            return curSig; // Return the new table signature
        }

        // =============================================================================================================
        //
        //  Method for Submitting Queries to the Repository
        //
        // =============================================================================================================
        public virtual void ExecuteSqlCommand(string sqlCmd)
        {
            using (RepQuery results = SubmitSqlToRepository(sqlCmd))  // Execute the command, no result needed
            {
                if (results.CapturedException != null)
                    throw new ApplicationException("ExecuteSqlCommand: ", results.CapturedException);
            }
        }


        public virtual object ExecuteScalarQuery(string sqlCntCmd)
        {
            object scObj = null; // resultant object
            using (RepQuery results = SubmitSqlToRepository(sqlCntCmd))
                if ((bool)results.WasSuccessful)
                {
                    if (results.RowCount > 0) // 
                        scObj = results.ResultTable.Rows[0][0]; // Get the returned schema count
                    results.ResultTable.Clear(); // Clear the datatable
                }

            return scObj; // Return the count value from the query
        }


        public virtual RepQuery SubmitSqlToRepository(string sqlCmd)
        {
            RepQuery results = new RepQuery(sqlCmd);
            if (!RepConn.IsOpen) RepConn.Open(); // Make sure the repository connection is open

            using (TargetRequest tReq = new TargetRequest(null, RepTarget, sqlCmd))
            {
                TReqReturnStatus
                    status = RepConn.ExecuteTargetRequest(tReq); // Submit the SQL command to the repository
                results.WasSuccessful = tReq.WasSuccessful;
                if (tReq.WasSuccessful)
                {
                    results.ResultTable = tReq.ResultTable; // Any returned DataTable
                    results.Signature = tReq.ResultSignature; // Data signature
                    results.RowCount = tReq.ResultTable?.Rows.Count ?? 0; // Number of rows
                    tReq.ResultTable = null;
                }
                else
                {
                    results.CapturedException = tReq.CaughtException; // Any captured error
                }
            }

            return results; // Return the query results
        }


        // =============================================================================================================
        //
        //  Constructors
        //
        // =============================================================================================================
        public RepProviderBase(TargetBase repTarget)
        {
            RepTarget = repTarget;
            RepConn = RepTarget.CreateTargetConnection(); // Get a connection to the repository
        }

        #region IDisposable Support
        private bool disposedValue = false; // To detect redundant calls

        protected virtual void Dispose(bool disposing)
        {
            if (!disposedValue)
            {
                if (disposing)
                {
                    if (RepConn != null)
                    {
                        if (RepConn.IsOpen)
                            RepConn.Close();
                        RepConn.Dispose();
                        RepConn = null;
                    }
                }

                // TODO: free unmanaged resources (unmanaged objects) and override a finalizer below.
                // TODO: set large fields to null.

                disposedValue = true;
            }
        }

        // TODO: override a finalizer only if Dispose(bool disposing) above has code to free unmanaged resources.
        // ~RepProviderBase() {
        //   // Do not change this code. Put cleanup code in Dispose(bool disposing) above.
        //   Dispose(false);
        // }

        // This code added to correctly implement the disposable pattern.
        public void Dispose()
        {
            // Do not change this code. Put cleanup code in Dispose(bool disposing) above.
            Dispose(true);
            // TODO: uncomment the following line if the finalizer is overridden above.
            // GC.SuppressFinalize(this);
        }
        #endregion
    }
}
