using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Data.SqlClient;
using System.Linq;

using CollectorCore.Repository;

namespace CollectorCore
{
    public class DbQueryResults
    {
        public DataTable QueryTable = null;
        public ResultSignature QuerySignature = null;

        public DbQueryResults(DataTable qTable, ResultSignature qSig)
        {
            QueryTable = qTable;
            QuerySignature = qSig;
        }
    }

    public class RepDbTable
    {
        public string SchemaName { get; private set; }
        public string TableName { get; private set; }

        public RepDbTable(string schemaName, string tableName)
        {

            SchemaName = schemaName;
            TableName = tableName;
        }
    }


    public class RepDbTableList : IEnumerable<RepDbTable>
    {
        private List<RepDbTable> _tableList = new List<RepDbTable>(); 

        //  Indexers
        //
        public RepDbTable this[string schemaName, string tableName]
        {
            get
            {
                return _tableList.FirstOrDefault(rt => ((string.Compare(schemaName, rt.SchemaName, StringComparison.InvariantCultureIgnoreCase) == 0)
                                                        && (string.Compare(tableName, rt.TableName, StringComparison.InvariantCultureIgnoreCase) == 0)));
            }
        }

        public List<RepDbTable> this[string schemaName]
        {
            get { return _tableList.Where(rt => (string.Compare(schemaName, rt.SchemaName, StringComparison.InvariantCultureIgnoreCase) == 0)).Select(rt => rt).ToList(); }
        }


        //  Enumerable methods
        //
        public IEnumerator<RepDbTable> GetEnumerator()
        {
            return _tableList.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return _tableList.GetEnumerator();
        }

        //  Constructors
        //
        public RepDbTableList(List<RepDbTable> initList)
        {
            _tableList = initList;
        }
    }


    public class RepDbControlBase : IDisposable
    {
        public string ConnectionString { get; protected set; }
        public virtual DbConnection DbConn { get; protected set; }
        public virtual DbTransaction TrnContext { get; protected set; }

        public object RepDbLock = new object();


        // ================================================================================================================
        //
        //  Static Methods
        //
        // ================================================================================================================
        //
        public static RepDbControlBase CreateRepDbControl(MonitorControl mc, string providerName)
        {
            //
            //  Determine the query type provider
            //
            Type derivedType = mc.ModMgr.GetDerivedClassType("RepDbControlBase", providerName);
            if (derivedType == null)
                throw new ApplicationException(string.Format("Unknown RepDbControlBase type -> {0}", providerName));

            //
            //  Now create the RepDbControlBase object
            //
            RepDbControlBase newDbCntrl = (RepDbControlBase)Activator.CreateInstance(derivedType, new object[]{
                mc
            }); // Instantiate the QueryBase derived object

            return newDbCntrl;
        }


        //  DDL Statements
        //
        public virtual bool SchemaExists(string schemaName)
        {
            throw new ApplicationException("Method not implemented");
        }

        public virtual void CreateSchema(string schemaName)
        {
            throw new ApplicationException("Method not implemented");
        }

        public virtual bool TableExists(string schemaName, string tableName)
        {
            throw new ApplicationException("Method not implemented");
        }

        public virtual void DropTable(string schemaName, string tableName)
        {
            throw new ApplicationException("Method not implemented");
        }

        public virtual RepDbTableList GetTableList()
        {
            throw new ApplicationException("Method not implemented");
        }


        //  Query Submission Methods
        //
        public virtual void ExecuteNonQuery(string strSqlQuery, bool inTransaction = false)
        {
            throw new ApplicationException("Method not implemented");
        }

        //public virtual void ExecuteNonQuery(DbCommand cmdQuery, bool inTransaction = false)
        //{
        //    throw new ApplicationException("Method not implemented");
        //}

        public virtual object ExecuteScalar(string tSqlCommand, bool inTransaction = false)
        {
            throw new ApplicationException("Method not implemented");
        }

        //public virtual object ExecuteScalar(DbCommand tSqlCommand, bool inTransaction = false)
        //{
        //    throw new ApplicationException("Method not implemented");
        //}

        public virtual List<DbQueryResults> SubmitTableQuery(string strSqlQuery, bool inTransaction = false)
        {
            throw new ApplicationException("Method not implemented");
        }

        //public virtual List<DbQueryResults> SubmitTableQuery(DbCommand tSqlCommand, bool inTransaction = false)
        //{
        //    throw new ApplicationException("Method not implemented");
        //}

        public virtual void ExecuteTargetRequest(TargetRequest tReq)
        {
            throw new ApplicationException("Method not implemented");
        }

        public virtual void ExecuteTargetRequest(TargetRequest tReq, SqlCommand cmdDB)
        {
            throw new ApplicationException("Method not implemented");
        }


        //  Meta-data access
        //
        public virtual ResultSignature GenerateResultSignature(DbDataReader drDB, DataTable schDt)
        {
            throw new ApplicationException("Method not implemented");
        }


        //  Database connection Control
        //
        public virtual bool Open(string connString = null)
        {
            throw new ApplicationException("Open method not implemented");
        }

        public virtual void Close()
        {
            throw new ApplicationException("Close method not implemented");
        }

        public virtual string BuildConnectionString(MonitorControl mc)
        {
            throw new ApplicationException("Close method not implemented");
        }


        //  Transaction Control
        //
        public virtual void BeginTransaction(string tranName)
        {
            throw new ApplicationException("Close method not implemented");
        }

        public virtual void CommitTransaction()
        {
            throw new ApplicationException("Close method not implemented");
        }

        public virtual void RollbackTransaction()
        {
            throw new ApplicationException("Close method not implemented");
        }


        //  Constructors
        //
        public RepDbControlBase(MonitorControl mc) {  }

        public RepDbControlBase() {}

        public void Dispose()
        {
            ; // throw new NotImplementedException();
        }
    }
}
