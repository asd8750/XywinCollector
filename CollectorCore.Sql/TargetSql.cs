using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using AlgerSoftwareDesigns.AlgerLib;


namespace CollectorCore.Sql
{
    public sealed class TargetSql : TargetBase
    {
        //
        //  List of pre-defined system columns that can appear in a table
        //
        public static Dictionary<string, ResultSignatureCol> StdSysCols => new Dictionary
            <string, ResultSignatureCol>(StringComparer.CurrentCultureIgnoreCase){
                {
                    "#CaptureDateTime", new ResultSignatureCol(name: "z_CaptureDateTime", label: "#CaptureDateTime",
                        srcDataSpec: "datetime", persistDataSpec: "datetime", srcDataType: "datetime", clrTypeName: "System.DateTime",
                        ordinal: (int) SysColumns.CaptureDateTime, maxLength: 0)
                },
                {
                    "#timeNow", new ResultSignatureCol(name: "z_timeNow", label: "#timeNow",
                        srcDataSpec: "datetime", persistDataSpec: "datetime", srcDataType: "datetime", clrTypeName: "System.DateTime",
                        ordinal: (int) SysColumns.TimeNow, maxLength: 0)
                },
                {
                    "#TargetCode", new ResultSignatureCol("z_TargetCode", "#TargetCode",
                        "int", "int", "int", "System.Int32",
                        ordinal: (int) SysColumns.TargetCode, maxLength: 0)
                },
                {
                    "#TargetName", new ResultSignatureCol("z_TargetName", "#TargetName",
                        "varchar(256)", "varchar(256)", "varchar", "System.String",
                        ordinal: (int) SysColumns.TargetName, maxLength: 256)
                }
            };

        //
        //  Properties
        //

        //  Values from PersistedProperties in the Inventory_Target
        //
        public int PortNumber = 0;
        public int ConnectionTimeout = 30; // Connection attempt timeout in seconds
        public string InitialDB = ""; // Initial database to be opened (standard)


        /// <summary>
        /// Create a thread specific connection to the current target
        /// </summary>
        /// <returns>Reference to the thread specific TargetConnectionBase derived object</returns>
        public override TargetConnectionBase CreateTargetConnection()
        {
            return new TargetConnectionSQL(this);  // Instantiate the proper TargetConnectionBase derived object
        }


        public override ResultSignature GenerateResultSignature(List<object> customArgs)
        {
            //  Validate and prepare the customized arguments
            //
            if (customArgs.Count != 2)
                throw new ArgumentException("Wrong number of arguments submitted to TargetSql:GenerateResultSignature");

            SqlDataReader qrySig = customArgs[0] as SqlDataReader;
            DataTable schTab = customArgs[1] as DataTable;

            if ((qrySig == null) || (schTab == null))
                throw new ArgumentException("Arguments cannot be null");

            //  Now start creating the ResultSignature object
            //
            ResultSignature newSig = null;

            if (schTab == null) return null; // Schema table is null if no table was fetched

            newSig = new ResultSignature();
            for (int iCol = 0; iCol < schTab.Rows.Count; ++iCol)
            {
                // Build the SQL definition
                //
                ResultSignatureCol sCol = new ResultSignatureCol(
                    name: qrySig.GetName(iCol),
                    label: qrySig.GetName(iCol),
                    srcDataSpec: qrySig.GetDataTypeName(iCol),
                    persistDataSpec: qrySig.GetDataTypeName(iCol),
                    srcDataType: qrySig.GetDataTypeName(iCol),
                    clrTypeName: qrySig.GetFieldType(iCol).Name,
                    maxLength: (schTab != null) ? (int) schTab.Rows[iCol]["ColumnSize"] : 0,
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
                        sCol.Precision = (schTab != null) ? (Int16) schTab.Rows[iCol]["NumericPrecision"] : 0;
                        sCol.Scale = (schTab != null) ? (Int16) schTab.Rows[iCol]["NumericScale"] : 0;
                        sCol.SrcDataSpec = string.Format(
                            "{0}({1},{2})",
                            "decimal",
                            sCol.Precision,
                            sCol.Scale);

                        sCol.PersistDataSpec = sCol.SrcDataSpec;
                        break;

                    case "numeric":
                        sCol.Precision = (schTab != null) ? (Int16) schTab.Rows[iCol]["NumericPrecision"] : 0;
                        sCol.Scale = (schTab != null) ? (Int16) schTab.Rows[iCol]["NumericScale"] : 0;
                        sCol.SrcDataSpec = string.Format(
                            "{0}({1},{2})",
                            "decimal",
                            sCol.Precision,
                            sCol.Scale);

                        sCol.PersistDataSpec = sCol.SrcDataSpec;
                        break;
                }

                List<ResultSignatureCol> newSCCol = StdSysCols.Values.Where(sc => sCol.Name == sc.Name).ToList();
                if (newSCCol.Count > 0)
                {
                    sCol.IsSystemCol = true;
                    sCol.Label = newSCCol[0].Label;
                    sCol.ClrDataType = newSCCol[0].ClrDataType;
                }

                newSig.AddColumn(sCol);
            }

            return newSig; // Return the unpersisted ResultSignature
        }


        //  Constructors
        //
        public TargetSql(MonitorControl mc, string targetName, int targetTypeCode, Dictionary<string, string> extraProps, object invObj)
            : base(mc, targetName, targetTypeCode, extraProps, invObj)
        {
            if (extraProps == null) extraProps = new Dictionary<string, string>();

            //  Check for Persisted Properties
            //
            ConnectionTimeout = (PersistedProperties.ContainsKey("ConnectionTimeout"))
                ? int.Parse(PersistedProperties["ConnectionTimeout"])
                : (extraProps.ContainsKey("ConnectionTimeout")
                    ? int.Parse(extraProps["ConnectionTimeout"])
                    : mc.MConfig.SqlCommandTimeout);

            PortNumber = (PersistedProperties.ContainsKey("Port"))
                ? int.Parse(PersistedProperties["Port"])
                : (extraProps.ContainsKey("Port")
                    ? int.Parse(extraProps["Port"])
                    : 0); // Surface any persisted port number

            InitialDB = (PersistedProperties.ContainsKey("DB")) 
                ? PersistedProperties["DB"]
                : (extraProps.ContainsKey("DB")
                    ? extraProps["DB"]
                    : "master");
        }
    }



    // =====================================================================================================
    /// <summary>
    /// TargetConnectionSQL handles interaction with the data source.  
    /// </summary>
    public class TargetConnectionSQL : TargetConnectionBase
    {
        private TargetSql myTarget; // Reference to our proper TargetBase derived object

        //private ALCredential Credential { get; set; } // Target credentials

        public SqlConnection DbConn { get; private set; }
        private string _connString = null;

        //
        //  Methods
        //

        /// <summary>
        /// Status of the SQL repository connection 
        /// False if _dbCOnn is null or the SqlConnectio object status is not Open
        /// </summary>
        public override bool IsOpen => (DbConn != null) && DbConn.State == ConnectionState.Open;


        /// <summary>
        /// Establish a working connection to the SQL repository
        /// </summary>
        /// <returns>True is connection established</returns>
        protected override bool OpenImplSpecific()
        {
            int timeOut = (Target.OpenFailures + 1) * 5;   // Calculate the length of the connection timeout limit

            int portNumber = myTarget.PortNumber;

            _connString = string.Format("server={0}{1}; database={2}; Trusted_Connection=True; Integrated Security=SSPI; Connection Timeout={3}",
                Target.Name,
                (myTarget.PortNumber > 0) ? ("," + myTarget.PortNumber.ToString()) : "",
                myTarget.InitialDB,
                myTarget.ConnectionTimeout
            );

            SqlConnection newConn = new SqlConnection(_connString);
            newConn.Open();
            DbConn = newConn;  // Save the reference to the connection object

            return IsOpen;  // Return the actual connection status
        }


        /// <summary>
        /// Close the connection and free up any resources used
        /// </summary>
        public override void Close()
        {
            if (IsOpen)
            {
                DbConn.Close();
                DbConn.Dispose();
            }
            DbConn = null; 
        }


        /// <summary>
        /// Submit the TargetRequest to the TargetSql - Used by the TQueueWorker
        /// </summary>
        /// <param name="tReq">Reference to the TargetRequest object</param>
        /// <returns>Return a TReqReturnStatus result</returns>
        public override TReqReturnStatus ExecuteTargetRequest(TargetRequest tReq)
        {
            tReq.WasSuccessful = true;
            tReq.RowsReturned = 0;
            using (SqlCommand cmdDB = new SqlCommand(tReq.QSrcText, DbConn))
            {
                try
                {
                    cmdDB.CommandTimeout = Target.MC.MConfig.SqlCommandTimeout;  // Set the query timeout period
                    cmdDB.CommandText = tReq.CurrentQueryText;
                    using (SqlDataReader drDB = cmdDB.ExecuteReader())
                    {
                        var dt = new DataTable("Table");
                        using (DataTable schDt = drDB.GetSchemaTable())
                        {
                            if (schDt != null) // if the schema table is not null, then we have a data table
                            {
                                tReq.ResultSignature = myTarget.GenerateResultSignature(new List<object>(){drDB, schDt});
                                dt.Load(drDB);
                                tReq.ResultTable = dt;
                                tReq.RowsReturned = dt.Rows.Count;  // Record the number of data rows returned
                            }
                            while (!drDB.IsClosed && drDB.NextResult())
                                ; // Ignore any remaining result sets
                        }
                    }

                    return TReqReturnStatus.Success; // Return a good status
                }
                 catch (Exception ex)
                {
                    tReq.WasSuccessful = false;
                    tReq.CaughtException = new ApplicationException(string.Format("TargetSql: {0} - {1}", myTarget.Name, tReq.QSrcText), ex);
                    return TReqReturnStatus.Failure;
                }
            }
        }

        //
        //  Constructor
        //
        public TargetConnectionSQL(TargetSql target) : base(target)
        {
            myTarget = target;  // Save reference to properly typed TargetBase derived object
            DbConn = null; 
        }
    }
}
