using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;


namespace CollectorCore
{
    /// <summary>
    /// The generic results class from a dataprovider
    /// </summary>
    public class DBQueryResult
    {
        public int SeqQuery = 0;
        public int Seq = 0;
        public DataTable QueryTable = null;
        public ResultSignature QuerySignature = null;
        public Int64 RowCount => (QueryTable != null) ? QueryTable.Rows.Count : 0;

        public DBQueryResult(DataTable qTable, ResultSignature qSig = null, int seqQuery = 0, int seq = 0)
        {
            QueryTable = qTable;
            QuerySignature = qSig;
            SeqQuery = seqQuery;
            Seq = seq;
        }
    }


    public class DBQueryResultList : IEnumerable<DBQueryResult>
    {
        private List<DBQueryResult> resultList = new List<DBQueryResult>();
        public List<DBQueryResult> ResultList => resultList;  // Returned results
        public Exception LastException { get; set; }

        public void Add(DataTable dt, ResultSignature rs, int seqQuery = 0, int seq = 0)
        {
            resultList.Add(new DBQueryResult(dt, rs, seqQuery, seq)); // Add a new result
        }

        public void Add(DBQueryResult dbResult)
        {
            resultList.Add(dbResult); // Add a new result
        }

        public IEnumerator<DBQueryResult> GetEnumerator()
        {
            throw new NotImplementedException();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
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

        // ===============================================================================================
        //
        //  Query Result Streaming
        //
        // ===============================================================================================
        public virtual void ForwardDBQueryResult(DBQueryResult dbResult)
        { throw new NotImplementedException(); }


        // ===============================================================================================
        //
        //  Result Signature Generator
        //
        // ===============================================================================================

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
