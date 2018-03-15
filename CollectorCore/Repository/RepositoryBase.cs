using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace CollectorCore
{
    public class RepositoryBase
    {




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


        public RepositoryBase() { }
    }
}
