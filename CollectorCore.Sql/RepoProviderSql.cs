using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Data.SqlClient;

using AlgerSoftwareDesigns.AlgerLib;

namespace CollectorCore.Sql
{
    public class RepoProviderSql : RepoProviderBase
    {

        public new SqlTransaction TrnContext { get; protected set; }

        private ALSqlDB dbCtx = null;

        public override DbConnection DbConn
        {
            get { return dbCtx.DbConn; }
            protected set {  }
        }


        //  DDL Statements
        //

        //public override bool SchemaExists(string schemaName)
        //{
        //    string tSqlCommand = string.Format("SELECT COUNT(*) FROM sys.schemas WHERE name = '{0}'",
        //                                       schemaName);
        //    //int schCnt = (int)RepDbControlSql.RDCdb.ExecuteScalar(tSqlCommand); // Submit a query to the repository that returns no data
        //    int schCnt = (int)ExecuteScalar(tSqlCommand);
        //    return (schCnt != 0);
        //}

        //public override void CreateSchema(string schemaName)
        //{
        //    string tSqlCommand = string.Format("CREATE SCHEMA [{0}] AUTHORIZATION [dbo]",
        //                                       schemaName);
        //    ExecuteNonQuery(tSqlCommand); // Submit a query to the repository that returns no data
        //}

        //public override bool TableExists(string schemaName, string tableName)
        //{
        //    string strExists = string.Format(@"SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = '{0}' AND  TABLE_NAME = '{1}' ",
        //                  schemaName,
        //                  tableName);
        //    int exCnt = (int)ExecuteScalar(strExists);
        //    return (exCnt > 0); // Set the existence flag                
        //}

        //public override void DropTable(string schemaName, string tableName)
        //{
        //    string sqlTableDrop = string.Format("DROP TABLE [{0}].[{1}]; ",
        //        schemaName,
        //        tableName);

        //    if (TableExists(schemaName, tableName))
        //        ExecuteNonQuery(sqlTableDrop);
        //}

        //public override RepDbTableList GetTableList()
        //{
        //    return null;
        //}


        //
        //  Query Submission Methods
        //
        //public DataTable SubmitSqlTableQuery(string queryString)
        //{
        //    return dbCtx.SubmitSqlTableQuery(queryString);
        //}


        //  Execute Non Query 
        //
        //public override void ExecuteNonQuery(string strSqlQuery, bool inTransaction = false)
        //{
        //    using (SqlCommand sqlCmd = new SqlCommand(strSqlQuery, dbCtx.DbConn))
        //    {
        //        sqlCmd.CommandType = CommandType.Text;
        //        ExecuteNonQuery(sqlCmd, inTransaction);
        //    }
        //}

        //public override void ExecuteNonQuery(DbCommand cmdQuery, bool inTransaction = false)
        //{
        //    SqlCommand cmdQuerySql =  cmdQuery as SqlCommand;
        //    if (inTransaction)
        //        cmdQuerySql.Transaction = TrnContext;
        //    cmdQuerySql.ExecuteNonQuery();
        //}

        ////  Execute Scalar
        ////
        //public override object ExecuteScalar(string strSqlQuery, bool inTransaction = false)
        //{
        //    object retval;
        //    using (SqlCommand sqlCmd = new SqlCommand(strSqlQuery, dbCtx.DbConn))
        //    {
        //        sqlCmd.CommandType = CommandType.Text;
        //        retval = ExecuteScalar(sqlCmd, inTransaction);
        //    }
        //    return retval;
        //}

        //public override object ExecuteScalar(DbCommand cmdQuery, bool inTransaction = false)
        //{
        //    SqlCommand cmdQuerySql = cmdQuery as SqlCommand;
        //    object retval;

        //    if (inTransaction)
        //        cmdQuerySql.Transaction = TrnContext;
        //    retval = cmdQuerySql.ExecuteScalar();
        //    return retval;
        //}

        //public override List<DbQueryResults> SubmitTableQuery(string strSqlQuery, bool inTransaction = false)
        //{
        //    using (SqlCommand cmdDB = new SqlCommand(strSqlQuery, (SqlConnection)DbConn))
        //    {
        //        return SubmitTableQuery(cmdDB, inTransaction);
        //    }
        //}

        //public override List<DbQueryResults> SubmitTableQuery(DbCommand tSqlCommand, bool inTransaction = false)
        //{
        //    SqlCommand cmdDB = tSqlCommand as SqlCommand;
        //    List<DbQueryResults> retResults = new List<DbQueryResults>();

        //    using (SqlDataReader drDB = cmdDB.ExecuteReader())
        //    {
        //        while (!drDB.IsClosed)
        //        {
        //            using (DataTable schDt = drDB.GetSchemaTable())
        //            {
        //                if (schDt != null) // if the schema table is not null, then we have a data table
        //                {
        //                    var dt = new DataTable(string.Format("Table-{0}", retResults.Count));
        //                    ResultSignature rsltSig = GenerateResultSignature(drDB, schDt);
        //                    dt.Load(drDB);
        //                    retResults.Add(new DbQueryResults(dt, rsltSig));
        //                }
        //                if ((drDB.IsClosed) || (!drDB.NextResult())) break;
        //            }
        //        }
        //        if (!drDB.IsClosed) drDB.Close();
        //    }
        //    return retResults;
        //}

        //public override void ExecuteTargetRequest(TargetRequest tReq)
        //{
        //    List<DbQueryResults> tReqResults = SubmitTableQuery(tReq.QSrcText);
        //    if (tReqResults.Count > 0)
        //    {
        //        tReq.ResultSignature = tReqResults[0].QuerySignature;
        //        tReq.ResultTable = tReqResults[0].QueryTable;
        //        if (tReqResults.Count > 1)
        //            throw new ApplicationException("TargetRequest returned more than one resultset");
        //    }
        //}


        //public static void ExecuteTargetRequestNoLock(TargetRequest tReq, SqlCommand cmdDB)
        //{
        //    //  Execute Query      
        //    //try
        //    //{
        //    tReq.CurrentQueryText = cmdDB.CommandText;
        //    using (SqlDataReader drDB = cmdDB.ExecuteReader())
        //    {
        //        var dt = new DataTable("Table");
        //        using (DataTable schDt = drDB.GetSchemaTable())
        //        {
        //            if (schDt != null) // if the schema table is not null, then we have a data table
        //            {
        //                tReq.ResultSignature = GenerateResultSignature(drDB,
        //                    schDt);
        //                dt.Load(drDB);
        //                tReq.ResultTable = dt;
        //            }
        //            while (!drDB.IsClosed && drDB.NextResult())
        //                ; // Make sure we ignore any remaining result sets
        //        }
        //    }
        //    //    }
        //    //catch (SqlException ex)
        //    //{
        //    //    tReq.CaughtException =
        //    //        new ApplicationException(string.Format("TargetSql Exception: {0}", cmdDB.CommandText), ex);
        //    //    cmdDB.Cancel();
        //    //}
        //    //catch (Exception ex)
        //    //{
        //    //    tReq.CaughtException =
        //    //        new ApplicationException(string.Format("ExecuteTargetRequestNoLock Exception: {0}", cmdDB.CommandText), ex);
        //    //    cmdDB.Cancel();
        //    //}
        //    //finally
        //    //{
        //    //    //if (!drDB.IsClosed) drDB.Close();
        //    //    cmdDB.Dispose();
        //    //}
        //}


        //  Meta-data Access
        //
        //public override ResultSignature GenerateResultSignature(DbDataReader rdrSig, DataTable schTab)
        //{
        //    ResultSignature newSig = null;

        //    if (schTab == null) return null;            // Schema table is null if no table was fetched

        //    newSig = new ResultSignature();
        //    for (int iCol = 0; iCol < schTab.Rows.Count; ++iCol)
        //    {
        //        // Build the SQL definition
        //        //

        //        ResultSignatureCol sCol = new ResultSignatureCol(
        //            name: rdrSig.GetName(iCol),
        //            label: rdrSig.GetName(iCol),
        //            srcDataSpec: rdrSig.GetDataTypeName(iCol),
        //            persistDataSpec: rdrSig.GetDataTypeName(iCol),
        //            srcDataType: rdrSig.GetDataTypeName(iCol),
        //            clrTypeName: rdrSig.GetFieldType(iCol).Name,
        //            maxLength: (schTab != null) ? (int)schTab.Rows[iCol]["ColumnSize"] : 0,
        //            precision: 0,
        //            scale: 0,
        //            ordinal: 0);

        //        //  Now handle the exceptions to the rule
        //        //
        //        switch (sCol.SrcDataType.ToLower())
        //        {
        //            case "timestamp":
        //                continue;

        //            case "char":
        //                sCol.SrcDataSpec = string.Format(
        //                                                 "{0}({1})",
        //                                                 sCol.SrcDataType,
        //                                                 sCol.MaxLength);
        //                sCol.PersistDataSpec = string.Format("{0}({1})",
        //                                                     "varchar",
        //                                                     sCol.MaxLength);
        //                break;

        //            case "nchar":
        //                sCol.SrcDataSpec = string.Format(
        //                                                 "{0}({1})",
        //                                                 sCol.SrcDataType,
        //                                                 sCol.MaxLength);
        //                sCol.PersistDataSpec = string.Format("{0}({1})",
        //                                                     "varchar",
        //                                                     sCol.MaxLength);
        //                break;

        //            case "varchar":
        //                sCol.SrcDataSpec = string.Format(
        //                                                 "{0}({1})",
        //                                                 sCol.SrcDataType,
        //                                                 sCol.MaxLength);
        //                sCol.PersistDataSpec = string.Format("{0}({1})",
        //                                                     "varchar",
        //                                                     sCol.MaxLength);
        //                break;

        //            case "nvarchar":
        //                sCol.SrcDataSpec = string.Format(
        //                                                 "{0}({1})",
        //                                                 sCol.SrcDataType,
        //                                                 sCol.MaxLength);
        //                sCol.PersistDataSpec = string.Format("{0}({1})",
        //                                                     "varchar",
        //                                                     sCol.MaxLength);
        //                break;

        //            case "binary":
        //                sCol.SrcDataSpec = string.Format(
        //                                                 "{0}({1})",
        //                                                 sCol.SrcDataType,
        //                                                 sCol.MaxLength);
        //                sCol.PersistDataSpec = string.Format("{0}({1})",
        //                                                     "binary",
        //                                                     sCol.MaxLength);
        //                break;

        //            case "varbinary":
        //                sCol.SrcDataSpec = string.Format(
        //                                                 "{0}({1})",
        //                                                 sCol.SrcDataType,
        //                                                 sCol.MaxLength);
        //                sCol.PersistDataSpec = string.Format("{0}({1})",
        //                                                     "varbinary",
        //                                                     sCol.MaxLength);
        //                break;

        //            // Numeric
        //            case "decimal":
        //                sCol.Precision = (schTab != null) ? (Int16)schTab.Rows[iCol]["NumericPrecision"] : 0;
        //                sCol.Scale = (schTab != null) ? (Int16)schTab.Rows[iCol]["NumericScale"] : 0;
        //                sCol.SrcDataSpec = string.Format(
        //                                                 "{0}({1},{2})",
        //                                                 "decimal",
        //                                                 sCol.Precision,
        //                                                 sCol.Scale);

        //                sCol.PersistDataSpec = sCol.SrcDataSpec;
        //                break;

        //            case "numeric":
        //                sCol.Precision = (schTab != null) ? (Int16)schTab.Rows[iCol]["NumericPrecision"] : 0;
        //                sCol.Scale = (schTab != null) ? (Int16)schTab.Rows[iCol]["NumericScale"] : 0;
        //                sCol.SrcDataSpec = string.Format(
        //                                                 "{0}({1},{2})",
        //                                                 "decimal",
        //                                                 sCol.Precision,
        //                                                 sCol.Scale);

        //                sCol.PersistDataSpec = sCol.SrcDataSpec;
        //                break;
        //        }
        //        newSig.AddColumn(sCol);
        //    }

        //    return newSig; // Return the unpersisted ResultSignature
        //}


        //  Transaction Control
        //
        public override void BeginTransaction(string tranName)
        {
            TrnContext = ((SqlConnection) DbConn).BeginTransaction(tranName);
        }

        public override void CommitTransaction()
        {
            if (TrnContext != null)
                TrnContext.Commit();
        }

        public override void RollbackTransaction()
        {
            if (TrnContext != null)
                TrnContext.Rollback();
        }


        //  Connection Management Methods
        //
        public override string BuildConnectionString(MonitorControl mc)
        {
            string _connString = string.Format(
                "server={0}{1}; database={2}; Trusted_Connection=True; Integrated Security=SSPI; Connection Timeout={3}",
                mc.MConfig.RepoSettings.InstanceName,
                (mc.MConfig.RepoSettings.PortNumber > 0) ? ("," + mc.MConfig.RepoSettings.PortNumber.ToString()) : "",
                mc.MConfig.RepoSettings.DatabaseName,
                mc.MConfig.RepoSettings.ConnectTimeout
            );

            // mc.MConfig.RepoSettings.ConnectionString = _connString; // Save the connection string we built

            return _connString;
        }


        public override bool Open(string connString = null)
        {
            dbCtx = new ALSqlDB(new SqlConnection(ConnectionString));
            dbCtx.DbConn.Open();
            DbConn = dbCtx.DbConn;
            return dbCtx.DbConn.State == ConnectionState.Open;
        }

        public override void Close()
        {
            if ((TrnContext != null) && (TrnContext.Connection != null)) // Complete any in-flight transaction
            { 
                TrnContext.Commit();
                TrnContext.Dispose();
            }
            TrnContext = null;

            dbCtx.Close();
        }


        //  Constructors
        //
        public RepoProviderSql(MonitorControl mc)
        {
            ConnectionString = BuildConnectionString(mc);
        }
    }
}
