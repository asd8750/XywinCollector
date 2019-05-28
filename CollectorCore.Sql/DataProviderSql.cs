using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CollectorCore.Sql
{
    public class DataProviderSql : DataProviderBase, IDisposable
    {
        public override void Close()
        {
            base.Close();
        }

        public override bool Open()
        {
            return base.Open();
        }

        public override DBQueryResults SubmitQuery(string queryString)
        {
            return base.SubmitQuery(queryString);
        }


        public DataProviderSql (string fullInstanceName, string databaseName, bool integratedAuthentication = true, string userID = "", string password = "")
            : base()
        {

        }


        protected override void Dispose(bool disposing)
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
    }
}
