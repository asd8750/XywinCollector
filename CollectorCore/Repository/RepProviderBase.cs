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
