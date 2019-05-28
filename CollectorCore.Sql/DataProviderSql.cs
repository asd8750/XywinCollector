using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Data.SqlTypes;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CollectorCore.Sql
{
    public class DataProviderSql : DataProviderBase, IDisposable
    {
        private SqlConnection sqlDataConnection = null;
        protected MonitorControl MC = null;  //  Reference to the collector control object

        protected Exception lastException = null;

        // ===============================================================================================
        //
        //  Properties
        //
        // ===============================================================================================

        bool IsOpen { get { return (sqlDataConnection != null) && (sqlDataConnection.State == ConnectionState.Closed); } }

        public Exception OpenException => lastException;  // Return the last exception received

        // ===============================================================================================
        //
        //  Methods
        //
        // ===========================================
        public bool Open(string instanceName, int portNumber, string databaseName, int connectTimeout)
        {
            string connString = BuildConnectionString(instanceName, portNumber, databaseName, connectTimeout);
            return Open(connString);
        }

        public bool Open(string connectionString)
        {
            bool openResult = false;

            if (IsOpen)
                throw new ApplicationException("Sql Connection already is use");
            sqlDataConnection = new SqlConnection();
            sqlDataConnection.ConnectionString = connectionString;

            try
            {
                sqlDataConnection.Open();   // Open the connection to the SQL Server
                openResult = true;          // Success!
            }
            catch (Exception ex)
            {
                lastException = ex;
            }
            return openResult;
        }

        public override void Close()
        {
            sqlDataConnection.Close();
            sqlDataConnection = null;
        }

        public override DBQueryResults SubmitQuery(string queryString)
        {
            return base.SubmitQuery(queryString);
        }


        //  Connection Management Methods
        //
        public string BuildConnectionString(string instanceName, int portNumber, string databaseName, int connectTimeout)
        {
            string _connString = string.Format(
                "server={0}{1}; database={2}; Trusted_Connection=True; Integrated Security=SSPI; Connection Timeout={3}",
                instanceName,
                (portNumber > 0) ? ("," + portNumber.ToString()) : "",
                databaseName,
                connectTimeout
            );
            return _connString;
        }


        // ===============================================================================================
        //
        //  Constructors and IDisposible
        //
        // ===============================================================================================
        public DataProviderSql (MonitorControl mc, string fullInstanceName, string databaseName, bool integratedAuthentication = true, string userID = "", string password = "")
            : base()
        {
            MC = mc;  // Save reference to the Monitor Control object
        }

        #region IDisposable Support
        private bool disposedValue = false; // To detect redundant calls

        protected override void Dispose(bool disposing)
        {
            if (!disposedValue)
            {
                if (disposing)
                {
                    if (IsOpen)
                    {
                        Close();
                    }
                }

                disposedValue = true;
            }
        }
        #endregion
    }
}
