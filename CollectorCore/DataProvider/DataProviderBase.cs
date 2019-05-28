using System;
using System.Collections.Generic;
using System.Data;


namespace CollectorCore
{
    /// <summary>
    /// The generic results class from a dataprovider
    /// </summary>
    public class DBQueryResults
    {
        public DataTable QueryTable = null;
        public ResultSignature QuerySignature = null;

        public DBQueryResults(DataTable qTable, ResultSignature qSig)
        {
            QueryTable = qTable;
            QuerySignature = qSig;
        }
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
        public virtual DBQueryResults SubmitQuery(string queryString)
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
        }
    }
}
