using System;
using System.Collections.Generic;
using System.Data.Linq;
using System.Linq;
using System.Text;
using MonitorLib.Repository;

namespace MonitorLib
{
    public class QueryFactory
    {
        internal class ValidQueryType
        {
            public string ClassName;
            public int ProviderType;
            public Type LoadedQueryType;
        }

        //
        //  Private information
        //
        private static Dictionary<string, Type> _availableQueries = null;

        private static Dictionary<string, int> _qryCodes = null;

        private static RepositoryDataContext _RDC = null;

        private static IQueryable<ValidQueryType> _validQueryTypes = null;

        //  
        //  Methods
        //
        public static TargetQueryBase GetQuery(MonitorPlugin plugin, string queryName, string version = "0")
        {
            return null;
        }

        static public TargetQueryBase FindQuery(MonitorPlugin plugin, string queryName, string version = "0")
        {
            if (plugin.PluginQueriesNode[queryName] == null) return null;                         // Does the query name node exist?
            if (plugin.PluginQueriesNode[queryName].Attributes[version] == -1) return null;       // Does the specific SQL version of the query exist?

            var dbQrys = from qry in plugin.RDC.Queries                                    // Try fetching the specific query version
                         where qry.ID == plugin.PluginQueriesNode[queryName].Attributes[version]
                         select qry;

            if (dbQrys != null)
                foreach (Query nxtQry in dbQrys)
                {
                    return CreateQuery(plugin, queryName, version, nxtQry);
                }
            return null;
        }


        static public TargetQueryBase RegisterQuery(MonitorPlugin plugin, string queryName, string version, TargetQuerySource qrySourceType = TargetQuerySource.SqlInstance, string sourceText = null)
        {
            //  Test for change in text
            //  - change?
            //      - yes - Create the new text
            //              Get new signature   
            //              Compare the Sigs
            //              Same - no
            //                  

            TargetQueryBase qryDefault = FindQuery(plugin, queryName, "0");                       // Look for the default query
            if (qryDefault == null)
                qryDefault = CreateQuery(plugin, queryName, "0", (int) qrySourceType, sourceText);      // Query does not already exist
            else
            {

            }

            TargetQueryBase qryVers = FindQuery(plugin, queryName, version);                      // Look for the default query
            if (qryVers == null)
                if ((sourceText == null) || (sourceText == ""))
                    qryVers = CreateQuery(plugin, queryName, version, (int) qryDefault.TargetType, qryDefault.SourceText); // Create the specified query version with default text
                else
                    qryVers = CreateQuery(plugin, queryName, version, (int) qryDefault.TargetType, sourceText);            // Create the specified query version with supplied text

            if (qryDefault.QueryResultID == 0)
                if (qryVers.QueryResultID != 0)
                {
                    qryDefault.QueryResultID = qryVers.QueryResultID;
                    plugin.RDC.SubmitChanges();
                }
            return qryVers;
        }


        static public TargetQueryBase CreateQuery(MonitorPlugin plugin, string queryName, string version, int queryProviderType, string sourceText)
        {
            return null;
        }


        static public TargetQueryBase CreateQuery(MonitorPlugin plugin, string queryName, string version, Query templateQuery)
        {
                     ValidQueryType vqType = (from qt in _validQueryTypes                    // Look for a loaded assembly for this Query provider type
                                     where nxtQry.QueryType == qt.ProviderType
                                     select qt).Single();
           TargetQueryBase newQuery = (TargetQueryBase)Activator.CreateInstance(vqType.LoadedQueryType, new object[] { plugin, nxtQry });  // Instantiate the QueryBase derived object
            return null;
        }


        //  
        //  Constructors
        //
        public QueryFactory(ModuleControl mc, RepositoryDataContext RDC)
        {
            _RDC = RDC;                                                             // Save the reference to the repository DataContext for LINQ
            _availableQueries = mc.GetDerivedTypeList("QueryBase");                 // Get the list of loaded clases that inherit QueryBase
            _validQueryTypes = from qc in _RDC.CodeLists                            // Get the list of Query type codes
                               join lq in _availableQueries
                               on qc.ItemName equals lq.Key
                               where qc.GroupName == "Query" && qc.TypeName == "QueryBase"
                               select new ValidQueryType() { ClassName = qc.ItemName, ProviderType = qc.ItemCode, LoadedQueryType = lq.Value };
        }

        public QueryFactory() { }
    }
}
