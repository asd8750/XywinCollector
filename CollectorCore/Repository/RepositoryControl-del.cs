using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using AlgerSoftwareDesigns.AlgerLib;
using MonitorLib.Repository;

namespace MonitorLib
{
    public static class RepositoryControl
    {
        public static ALSqlDB DB = null;
        public static ALSqlDB RDCdb = null;
        public static RepositoryDataContext RDC = null;

        public static void ConnectRepositoryDB(string FullInstanceName, string DBName, ALCredential DBCredentials)
        {
            DB = new ALSqlDB();
            DB.Open(FullInstanceName, DBName, DBCredentials);

            RDCdb = new ALSqlDB();
            RDCdb.Open(FullInstanceName, DBName, DBCredentials);
            RDC = new RepositoryDataContext(RDCdb.DbConn);             // Open the LINQ classes to the repository
        }
    }
}
