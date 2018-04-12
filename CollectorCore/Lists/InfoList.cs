using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace CollectorCore
{
    public class InfoList : IDisposable
    {
        protected MonitorControl _mc;

        public string Name { get; protected set; }
        public ConfigInfoList CnfInfoList { get; protected set; } // The effective ConfigInfoList for this InfoList

        public DataTable ValueCollection;

        //
        //
        //  InfoList factory
        //
        public static InfoList CreateInfoList(MonitorControl mc, string name, string iListName)
        {
            string infoListName = iListName;
            List<string> nestedLists = new List<string>();
            ConfigInfoList cnfInfLst = mc.DefinedInfoLists[infoListName];

            while (true)
            {
                nestedLists.Add(cnfInfLst.Name);
                switch (cnfInfLst.PathParts[0].ToLower())
                {
                    case "$infolist": // Reference another InfoList
                        string nestedName = cnfInfLst.PathParts[1];
                        if ((cnfInfLst.PathParts.Count >= 2))
                            if (mc.DefinedInfoLists.Keys.Any(k => String.Compare(k, nestedName, StringComparison.InvariantCultureIgnoreCase) == 0))
                                if (!nestedLists.Contains(nestedName, StringComparer.InvariantCultureIgnoreCase))
                                    cnfInfLst = mc.DefinedInfoLists[nestedName];
                                else
                                    throw new ApplicationException(string.Format("InfoList '{0}' recursive reference: {1}->{2}", infoListName, string.Join("->", nestedLists), nestedName));
                            else
                                throw new ApplicationException(string.Format("Referenced InfoList '{0}'- Not found", nestedName));
                        else
                            throw new ApplicationException(string.Format("InfoList '{0}': No infoList reference", infoListName));
                        continue;

                    case "$repository":
                        return new InfoListRepository(mc, name, cnfInfLst);

                    case "$cdata-query":
                        return new InfoListQuery(mc, name, cnfInfLst);

                    case "$query":
                        break;

                    default:
                        throw new ApplicationException(string.Format("Unknown InfoList directive '{0}'", cnfInfLst.PathParts[0]));
                }
            }
        }


        //
        //  Fill the InfoList with data from InfoList path
        //
        public virtual DataTable FillValueCollection(RepProviderBase connRep)
        {
            throw new ApplicationException("Base method FillValueCollection not implemented");
        }

        //
        //  Constructors
        //
        public InfoList(MonitorControl mc, string infoListName, ConfigInfoList cnfIList)
        {
            _mc = mc;
            Name = infoListName;
            CnfInfoList = cnfIList;
        }

        //public InfoList() {}

        public virtual void Dispose()
        {
            if (ValueCollection != null)
                ValueCollection.Dispose();
        }
    }


    /// <summary>
    /// InfoListRepository  --  Create a InfoList from a repository database table
    /// </summary>
    public class InfoListRepository : InfoList //, IDisposable
    {
        public TableDef RepositoryTable = null;

        public string SchemaName { get; protected set; }
        public string TableName { get; protected set; }
        public readonly List<string> ColumnNames;
        public string Where { get; protected set; }

        protected string repQueryText;

        public override DataTable FillValueCollection(RepProviderBase connRep)
        {
            repQueryText = string.Format("SELECT [{0}] \n  FROM {1} \n  {2}",
                string.Join("],[", ColumnNames),
                RepositoryTable.FullTableName,
                (string.IsNullOrEmpty(Where)) ? "" : string.Format(" WHERE {0}", Where));

            using (RepQuery repResults = connRep.SubmitSqlToRepository(repQueryText))
            {
                ValueCollection = repResults.DetachDataTable(); // Obtain the result table, detach from RepQuery
            }
            return ValueCollection;
        }

        //public string GetSchemaName(string proposedSchemaName)
        //{
        //    string returnedSchemaName;
        //    switch (proposedSchemaName.ToLower())
        //    {
        //        case "$global":
        //            returnedSchemaName = "Global";
        //            break;

        //        case "$site":
        //            returnedSchemaName = _mc.Site;
        //            break;

        //        default:
        //            returnedSchemaName = proposedSchemaName;
        //            break;
        //    }
        //    return returnedSchemaName;
        //}

        public InfoListRepository(MonitorControl mc, string name, ConfigInfoList cnfIList)
            : base(mc, name, cnfIList)
        {
            SchemaName = cnfIList.PathParts[1];
            TableName = cnfIList.PathParts[2];

            RepositoryTable = TableDef.GetTableDef(mc, SchemaName, TableName);

            Where = cnfIList.PathParts[4];
            ColumnNames = cnfIList.PathParts[3].Split(new char[]
            {
                ','
            }).ToList();
        }
    }


    /// <summary>
    /// InfoListQuery  --  Create an InfoList based on a custom query
    /// </summary>
    public class InfoListQuery : InfoList //, IDisposable
    {
        protected string repQueryText;

        public override DataTable FillValueCollection(RepProviderBase connRep)
        {
            List<PreLoadValueCollectionItem> valList = new List<PreLoadValueCollectionItem>{ new PreLoadValueCollectionItem(){ Name = "[MC]", RowList = _mc.VcMonitorControl } };

            using (TextSubstitution tsubQuery = new TextSubstitution(_mc, repQueryText, valList))
            {
                tsubQuery.Generate(qryStr =>
                                       {
                                       using (RepQuery results = connRep.SubmitSqlToRepository(qryStr))
                                           ValueCollection = results.DetachDataTable();
                                       });
            }

            return ValueCollection;
        }

        public InfoListQuery(MonitorControl mc, string name, ConfigInfoList cnfIList)
            : base(mc, name, cnfIList)
        {
            repQueryText = cnfIList.QueryText;
        }
    }

}
