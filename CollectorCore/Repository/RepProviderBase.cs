using System;

namespace CollectorCore
{
    public class RepProviderBase
    {
        protected TargetBase RepTarget = null;  // Reference to the repository Target
        protected TargetConnectionBase RepConn = null;  // Reference to the repository database connection

        //
        //  DDL Statements
        //
        //  Schema Methods
        //
        public virtual bool SchemaExists(string schemaName)
        {
            throw new ApplicationException("Method not implemented");
        }

        public virtual void CreateSchema(string schemaName)
        {
            throw new ApplicationException("Method not implemented");
        }

        //
        //  Table Methods
        //
        public virtual bool TableExists(string schemaName, string tableName)
        {
            throw new ApplicationException("Method not implemented");
        }

        public virtual void CreateTable(string schemaName, string tableName, ResultSignature tSig, ConfigQuery cnfQry)
        {
            throw new ApplicationException("Method not implemented");
        }


        public virtual void DropTable(string schemaName, string tableName)
        {
            throw new ApplicationException("Method not implemented");
        }

        public virtual ResultSignature GetTableSignature(string schemaName, string tableName)
        {
            throw new ApplicationException("Method not implemented");
        }

        public virtual void AddTableColumn(TableDef tDef, ResultSignatureCol rsCol)
        {
            throw new ApplicationException("Method not implemented");
        }

        public virtual void AlterTableColumn(TableDef tDef, ResultSignatureCol rsCol)
        {
            throw new ApplicationException("Method not implemented");
        }


        //  Index operations
        //
        public virtual void CreateIndex(string schemaName, string tableName, ResultSignature tSig, ConfigQuery cnfQry, ConfigQueryIndex cqi)
        {
            throw new ApplicationException("Method not implemented");
        }

        public virtual void DropIndex(TableDef tDef, string indexName)
        {
            throw new ApplicationException("Method not implemented");
        }

        //public virtual RepDbTableList GetTableList()
        //{
        //    throw new ApplicationException("Method not implemented");
        //}


        //
        //  Constructors
        //
        public RepProviderBase(TargetBase repTarget)
        {
            RepTarget = repTarget;
            RepConn = RepTarget.CreateTargetConnection();  // Get a connection to the rpository
        }
    }
}
