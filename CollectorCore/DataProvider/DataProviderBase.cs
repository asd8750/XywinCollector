using System;
using System.Collections.Generic;
using System.Data;


namespace CollectorCore
{
    /// <summary>
    /// The generic results class from a dataprovider
    /// </summary>
    public class DBQueryResult
    {
        public DataTable QueryTable = null;
        public ResultSignature QuerySignature = null;
        public Int64 RowCount => (QueryTable != null) ? QueryTable.Rows.Count : 0;

        public DBQueryResult(DataTable qTable, ResultSignature qSig = null)
        {
            QueryTable = qTable;
            QuerySignature = qSig;
        }
    }


    public class DBQueryResultList
    {
        private List<DBQueryResult> resultList = new List<DBQueryResult>();
        public List<DBQueryResult> ResultList => resultList;  // Returned results
        public Exception LastException { get; set; }

        public void Add(DataTable dt, ResultSignature rs)
        {
            resultList.Add(new DBQueryResult(dt, rs)); // Add a new result
        }

        public DBQueryResultList() { }
    }


    /// <summary>
    /// This is the base class for a data provider.  The DataProviderBase outlines the basic methods and properties 
    /// required to open a data source and provider minimal access to its contents.
    /// </summary>
    public class DataProviderBase : IDisposable
    {
        public string Name = "DataProviderBase";  // Official Data Provider Name

        bool IsOpen => false;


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



        // ===============================================================================================
        //
        //  Query Execution
        //
        // ===============================================================================================
        public virtual DBQueryResultList SubmitQuery(string queryString)
        { throw new NotImplementedException(); }

        public virtual ResultSignature GenerateResultSignature(IDataReader dtr, DataTable sch)
        { throw new NotImplementedException(); }

        // ===============================================================================================
        //
        //  Constructors and IDisposible
        //
        // ===============================================================================================

        public DataProviderBase() { }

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

        public void Dispose()
        {
            Dispose(true);  // Dispose the resource
        }

        #endregion

    }
}
