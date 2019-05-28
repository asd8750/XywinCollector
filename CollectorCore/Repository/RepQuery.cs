using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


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

    }
}
