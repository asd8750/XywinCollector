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

        // ===============================================================================================
        //
        //  Private Properties
        //
        // ===============================================================================================
        private SqlConnection sqlDataConnection = null;

        protected Exception lastException = null;

        // ===============================================================================================
        //
        //  Properties
        //
        // ===============================================================================================

        public override string ProviderName => "SqlServer"; // Provider name 

        bool IsOpen { get { return (sqlDataConnection != null) && (sqlDataConnection.State == ConnectionState.Closed); } }

        public Exception OpenException => lastException;  // Return the last exception received

        private string _sqlConnectionString = string.Empty;

        // ===============================================================================================
        //
        //  Connection Methods
        //
        // ===========================================

        public bool Open()
        {
            //bool openResult = false;

            if (IsOpen)
                throw new ApplicationException("Sql Connection already is use");
            sqlDataConnection = new SqlConnection();
            sqlDataConnection.ConnectionString = _sqlConnectionString;

            try
            {
                sqlDataConnection.Open();   // Open the connection to the SQL Server
                //openResult = true;          // Success!
            }
            catch (Exception ex)
            {
                lastException = ex;
            }
            return sqlDataConnection.State != ConnectionState.Closed;
        }


        //
        //  Close 
        //
        public override void Close()
        {
            sqlDataConnection.Close();
            sqlDataConnection = null;
        }


        public string BuildConnectionString(string instanceName, string portNumber, string databaseName, int connectTimeout = 0)
        {
            string _connString = string.Format(
                "server={0}{1}; database={2}; Trusted_Connection=True; Integrated Security=SSPI",
                instanceName,
                (!string.IsNullOrEmpty(portNumber)) ? ("," + portNumber) : "",
                (!string.IsNullOrEmpty(databaseName)) ? databaseName : "master",
                (connectTimeout > 0) ? $"; Connection Timeout={connectTimeout}" : ""
            );
            return _connString;
        }


        // ===============================================================================================
        //
        //  Data Access Methods
        //
        // ===============================================================================================
        public override DBQueryResultList SubmitQuery(string queryString, int maxRows = Int32.MaxValue, bool useStreaming = false)
        {
            DBQueryResultList qryResultList = new DBQueryResultList();  // Arraay for assembling returned queries
            int SeqQuery = 0;  //  Sequence # of returned query resultset
            int Seq = 0;  // Sequence number of datatables returned within a resultset

            using (SqlCommand cmdDB = new SqlCommand(queryString, sqlDataConnection))
            {
                try
                {
                    cmdDB.CommandTimeout = MC.MConfig.SqlCommandTimeout;  // Set the query timeout period
                    cmdDB.CommandText = queryString;
                    using (SqlDataReader drDB = cmdDB.ExecuteReader())
                    {
                        while (!drDB.IsClosed && drDB.NextResult())
                        {
                            Seq = 0;        // Reset the datatable seq #
                            using (DataTable schDt = drDB.GetSchemaTable())
                            {
                                if (schDt != null) // if the schema table is not null, then we have a data table
                                {
                                    ResultSignature resultSignature = GenerateResultSignature(drDB, schDt);
                                    while (drDB.HasRows)
                                    {
                                        var dt = new DataTable($"Table-{SeqQuery}-{Seq}");
                                        dt = LoadDataTableFromReader(drDB, resultSignature, maxRows);
                                        DBQueryResult newResult = new DBQueryResult(dt, resultSignature, SeqQuery, Seq++);
                                        if (useStreaming)
                                            ForwardDBQueryResult(newResult); // Send the query result forward to the next message handler
                                        else
                                            qryResultList.Add(newResult);  // Add to the returnedList
                                    }
                                }
                                else
                                    throw new ApplicationException("No schema info returned from the query");
                            }
                            SeqQuery++;
                        }
                    }
                }
                catch (Exception ex)
                {
                    lastException = ex;
                    qryResultList.LastException = ex;
                }
            }
            return qryResultList;
        }


        public override void ForwardDBQueryResult(DBQueryResult dbResult)
        {
            throw new NotImplementedException("DataProviderSql:ForwardDBQueryResult");
        }



        // ===============================================================================================
        //
        //  Data Access Methods
        //
        // ===============================================================================================
        //
        public override ResultSignature GenerateResultSignature(IDataReader qryRdr, DataTable schTab)
        {
            SqlDataReader sqlReader = qryRdr as SqlDataReader;  // Type the IDataReader as a full SqlDataReader
            if (sqlReader == null)
                throw new ApplicationException("IDataReader is not type 'SqlDataReader'");

            //
            ResultSignature newSig = null;

            if (schTab == null) return null; // Schema table is null if no table was fetched

            newSig = new ResultSignature();
            for (int iCol = 0; iCol < schTab.Rows.Count; ++iCol)
            {
                // Build the SQL definition
                //
                ResultSignatureCol sCol = new ResultSignatureCol(
                    name: sqlReader.GetName(iCol),
                    label: sqlReader.GetName(iCol),
                    srcDataSpec: sqlReader.GetDataTypeName(iCol),
                    persistDataSpec: sqlReader.GetDataTypeName(iCol),
                    srcDataType: sqlReader.GetDataTypeName(iCol),
                    clrTypeName: sqlReader.GetFieldType(iCol).Name,
                    maxLength: (schTab != null) ? (int)schTab.Rows[iCol]["ColumnSize"] : 0,
                    precision: 0,
                    scale: 0,
                    ordinal: 0);

                //  Now handle the exceptions where extra information is needed or existing information needs modification
                //
                switch (sCol.SrcDataType.ToLower())
                {
                    case "timestamp":
                        continue;

                    case "char":
                        sCol.SrcDataSpec = string.Format(
                            "{0}({1})",
                            sCol.SrcDataType,
                            sCol.MaxLength);
                        sCol.PersistDataSpec = string.Format("{0}({1})",
                            "varchar",
                            sCol.MaxLength);
                        break;

                    case "nchar":
                        sCol.SrcDataSpec = string.Format(
                            "{0}({1})",
                            sCol.SrcDataType,
                            sCol.MaxLength);
                        sCol.PersistDataSpec = string.Format("{0}({1})",
                            "varchar",
                            sCol.MaxLength);
                        break;

                    case "varchar":
                        sCol.SrcDataSpec = string.Format(
                            "{0}({1})",
                            sCol.SrcDataType,
                            sCol.MaxLength);
                        sCol.PersistDataSpec = string.Format("{0}({1})",
                            "varchar",
                            sCol.MaxLength);
                        break;

                    case "nvarchar":
                        sCol.SrcDataSpec = string.Format(
                            "{0}({1})",
                            sCol.SrcDataType,
                            sCol.MaxLength);
                        sCol.PersistDataSpec = string.Format("{0}({1})",
                            "varchar",
                            sCol.MaxLength);
                        break;

                    case "binary":
                        sCol.SrcDataSpec = string.Format(
                            "{0}({1})",
                            sCol.SrcDataType,
                            sCol.MaxLength);
                        sCol.PersistDataSpec = string.Format("{0}({1})",
                            "binary",
                            sCol.MaxLength);
                        break;

                    case "varbinary":
                        sCol.SrcDataSpec = string.Format(
                            "{0}({1})",
                            sCol.SrcDataType,
                            sCol.MaxLength);
                        sCol.PersistDataSpec = string.Format("{0}({1})",
                            "varbinary",
                            sCol.MaxLength);
                        break;

                    // Numeric
                    case "decimal":
                        sCol.Precision = (schTab != null) ? (Int16)schTab.Rows[iCol]["NumericPrecision"] : 0;
                        sCol.Scale = (schTab != null) ? (Int16)schTab.Rows[iCol]["NumericScale"] : 0;
                        sCol.SrcDataSpec = string.Format(
                            "{0}({1},{2})",
                            "decimal",
                            sCol.Precision,
                            sCol.Scale);

                        sCol.PersistDataSpec = sCol.SrcDataSpec;
                        break;

                    case "numeric":
                        sCol.Precision = (schTab != null) ? (Int16)schTab.Rows[iCol]["NumericPrecision"] : 0;
                        sCol.Scale = (schTab != null) ? (Int16)schTab.Rows[iCol]["NumericScale"] : 0;
                        sCol.SrcDataSpec = string.Format(
                            "{0}({1},{2})",
                            "decimal",
                            sCol.Precision,
                            sCol.Scale);

                        sCol.PersistDataSpec = sCol.SrcDataSpec;
                        break;

                    default:
                        throw new ApplicationException($"Unhandled SQL signature datatype: '{sCol.SrcDataType}'");
                }

                //List<ResultSignatureCol> newSCCol = StdSysCols.Values.Where(sc => sCol.Name == sc.Name).ToList();
                //if (newSCCol.Count > 0)
                //{
                //    sCol.IsSystemCol = true;
                //    sCol.Label = newSCCol[0].Label;
                //    sCol.ClrDataType = newSCCol[0].ClrDataType;
                //}

                newSig.AddColumn(sCol);
            }

            return newSig; // Return the unpersisted ResultSignature
        }


        public DataTable LoadDataTableFromReader(SqlDataReader dtr, ResultSignature rsig, int maxRows = 0)
        {
            if (maxRows == 0) { maxRows = Int32.MaxValue; } // Set the max row per datatable counter

            DataTable resultDT = CreateDataTable(rsig);  // Create a DataTable based on our query signature
            if (dtr.HasRows)
            {
                while (dtr.Read())  // Loop for each available row
                {
                    DataRow dr = resultDT.NewRow();  // Get the next row
                    for (int cidx=0; cidx < dtr.FieldCount; cidx++)  // loop for each column in the returned row
                    {
                        dr[dtr.GetName(cidx)] = dtr[cidx];
                    }
                    resultDT.Rows.Add(dr);  // Add the completed row to the DataRow collction
                    if (--maxRows <= 0) break; // Once we reach max rows per datatab;e, exit the loop
                }
            }

            return resultDT;
        }




        // ===============================================================================================
        //
        //  Constructors and IDisposible
        //
        // ===============================================================================================
        public DataProviderSql (MonitorControl mc, Dictionary<string, object> dpParams)
            : base(mc, dpParams)
        {
            string instanceName = (string)ProviderParams["Instance"];  // Obtain the SQL Server information so we may connect
            string databaseName = (ProviderParams.ContainsKey("Database")) ? (string)ProviderParams["Database"] : string.Empty;
            string portNumber = (ProviderParams.ContainsKey("Port")) ? (string)ProviderParams["Port"] : string.Empty;
            int timeout = (ProviderParams.ContainsKey("Timeout")) ? Int32.Parse((string)ProviderParams["Port"]) : 0;

            string _sqlConnectionString = BuildConnectionString(instanceName, portNumber, databaseName, timeout);
        }


        #region IDisposable Support
        private bool disposedValue = false; // To detect redundant calls

        protected void Dispose(bool disposing)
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
