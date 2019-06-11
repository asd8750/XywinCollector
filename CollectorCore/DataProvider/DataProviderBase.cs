using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;



namespace CollectorCore
{


    /// <summary>
    /// This is the base class for a data provider.  The DataProviderBase outlines the basic methods and properties 
    /// required to open a data source and provider minimal access to its contents.
    /// </summary>
    public class DataProviderBase : IDisposable
    {
        public MonitorControl MC { get; protected set; }  //  Reference to the collector control object

        public Dictionary<string,object> ProviderParams { get; protected set; }

        public virtual string ProviderName => "DataProviderBase";  // Official Data Provider Name

        public bool IsOpen => false;


        // ===============================================================================================
        //
        //  Connection control
        //
        // ===============================================================================================

        /// <summary>
        /// Prepare the provider class for accessing content from the data provider.
        /// </summary>
        /// <returns></returns>
        public virtual bool Open()
        { throw new NotImplementedException(); }

        /// <summary>
        /// Close the connection to the data provider and clean/release all resources used 
        /// </summary>
        public virtual void Close()
        { throw new NotImplementedException(); }

        /// <summary>
        /// Build a provider based connection string
        /// </summary>
        /// <returns></returns>
        public virtual string BuildConnectionString(object[] args)
        { throw new NotImplementedException(); }

        /// <summary>
        /// Create and return a connection object to the data provider
        /// </summary>
        /// <returns>IDbConnection object</returns>
        public virtual IDbConnection GetNewConnection()
        { throw new NotImplementedException(); }


        // ===============================================================================================
        //
        //  Query Submission
        //
        // ===============================================================================================
        public virtual DBQueryResultList SubmitQuery(string queryString, int maxRows = Int32.MaxValue, bool useStreaming = false)
        { throw new NotImplementedException(); }


        public virtual void ForwardDBQueryResult(DBQueryResult dbResult)
        {
            throw new NotImplementedException("DataProviderSql:ForwardDBQueryResult");
        }
 

        public virtual ResultSignature GenerateResultSignature(IDataReader qryRdr, DataTable schTab)
        {
            throw new NotImplementedException();
        }


        // ===============================================================================================
        //
        //  Datatable Creation and Manipulation
        //
        // ===============================================================================================
        public DataTable CreateDataTable(ResultSignature rsig, string dataTableName = "")
        {
            DataTable newDT = new DataTable(dataTableName);   // Create the new empty DataTable

            foreach (ResultSignatureCol rcol in rsig.Columns)
            {
                DataColumn workCol = newDT.Columns.Add(rcol.Name, Type.GetType($"System.{rcol.ClrDataType}"));
                workCol.AllowDBNull = rcol.IsNullable;
                workCol.Unique = false;
            }
            return newDT;  // Return the new DataTabe to the caller
        }


        // ===============================================================================================
        //
        //  Dispose Implementation
        //
        // ===============================================================================================

        #region IDisposable Support
        private bool disposedValue = false; // To detect redundant calls

        protected virtual void Dispose(bool disposing)
        {
            if (!disposedValue)
            {
                if (disposing)
                {
                    // TODO: dispose managed state (managed objects).
                }

                // TODO: free unmanaged resources (unmanaged objects) and override a finalizer below.
                // TODO: set large fields to null.

                disposedValue = true;
            }
        }

        // TODO: override a finalizer only if Dispose(bool disposing) above has code to free unmanaged resources.
        // ~DataProviderBase() {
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


        // ===============================================================================================
        //
        //  Constructor
        //
        // ===============================================================================================
        public DataProviderBase(MonitorControl mc, Dictionary<string, object> dpParams ) {
            MC = mc;
            ProviderParams = new Dictionary<string, object>(dpParams, StringComparer.OrdinalIgnoreCase);
        }

    }

}
