using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace CollectorCore
{
    public partial class ParseConfig
    {
        private static int _invokeCount = 0; // Number of times ParseQueriesXml was invoked

        /// <summary>
        /// Parse the <queries> </queries> structure in the plugin configuration XML document
        /// </summary>
        /// <param name="xQueries">Reference to the XElement holding the "queries" XML group element</param>
        /// <returns>List of ConfigQuery objects</returns>
        public ConfigQueryDefinition ParseQueryDefXml(string newName, string path, string defaultPath)
        {
            //
            //  Single statement macro functions
            //
            Func<XElement, string, string, string> AttrNullNotNull =
                (xEle, aName, defValue) =>
                    (xEle.Attribute(aName) != null ? xEle.Attribute(aName).Value : defValue);

            Func<XElement, string, string, string> GetXmlAttr =
                (xEle, aName, defVal) => AttrNullNotNull(xEle, aName, defVal);

            Func<XElement, XElement, string, string, string> GetDefValue =
                (xEleDef, xEle, aName, defVal) => GetXmlAttr(xEle, aName, GetXmlAttr(xEleDef, aName, defVal));


            ++_invokeCount; // Increment the count

            //  
            //  Prepare the skeleton QueryDefinition object with the loaded XML file
            //
            ConfigQueryDefinition cqDef = new ConfigQueryDefinition(newName, path, null); 

            try
            {
                cqDef.QDefXml = XmlHelpers.LoadXElementFromFile(path, defaultPath); //  Load the XML query definition file into memory
            }
            catch (Exception ex )
            {
                cqDef.AddErrorMsg(string.Format("Cannot load XML file: {0}\n {1}", path, ex.Message));
                return null;
            }

            cqDef.Name = 
                (!string.IsNullOrEmpty(newName))
                    ? newName
                    : GetXmlAttr(cqDef.QDefXml, "name", Path.GetFileNameWithoutExtension(path));


            //  
            //  Parse the header and setup the default values for the queries following
            //
            string defEnabled = GetXmlAttr(cqDef.QDefXml, "enabled", _mc.MConfig.DefQueryEnabled.ToString());

            //
            //  Parse the <queries> XML configuration stateent
            //
            XElement xQueries = cqDef.QDefXml.Element("queries");          // Get the XML collection of "query" elements
            if (xQueries == null) return cqDef;

            //  
            //  Parse the "queries" default values for the queries following
            //
            string defPhase = GetXmlAttr(xQueries, "phase", _mc.MConfig.DefQueryPhase.ToString());
            string defProviderName = GetXmlAttr(xQueries, "provider", _mc.MConfig.DefProviderName);
            string defScope = GetXmlAttr(xQueries, "scope", _mc.MConfig.DefQueryScope.ToString());

            //  Now parse the individual "query" statements
            //
            cqDef.CnfQrys = xQueries.Elements("query").Select((xqry, xqIdx) => new ConfigQuery(){
                //
                //  Attributes specific to this query -- Cannot be overridden
                //
                Name = GetXmlAttr(xqry, "name", ""),

                Description = GetXmlAttr(xqry,
                    "description",
                    ""),

                ProviderName = GetXmlAttr(xqry, "provider", GetXmlAttr(xQueries, "provider",defProviderName)),

                SysColumns =
                    (xqry.Element("columns") == null)
                        ? new List<ConfigQuerySysCol>()
                        : xqry.Element("columns")
                              .Elements("column")
                              .Select
                            (
                                (p, pIdx) =>
                                    new ConfigQuerySysCol(){
                                        Name = AttrNullNotNull(p, "name",
                                            string.Format("col-{0:000}", pIdx)),
                                        SysCol = TableDef.StdSysCols.Values.FirstOrDefault(sc => (String.Compare(AttrNullNotNull(p, "name",
                                            string.Format("col-{0:000}", pIdx)),
                                            sc.Label,
                                            StringComparison.OrdinalIgnoreCase) == 0))
                                    }).ToList(),

                Indexes =
                    (xqry.Element("indexes") == null)
                        ? new List<ConfigQueryIndex>()
                        : xqry.Element("indexes")
                              .Elements("index")
                              .Select
                            (
                                p =>
                                    new ConfigQueryIndex(){
                                        Name = string.Format
                                            (
                                                "IDX-{0:000}",
                                                p.NodesBeforeSelf().Count()),
                                        Columns = p.Elements("key").Select
                                            (
                                                k => new{
                                                    name = AttrNullNotNull(k, "name",
                                                        "NONAME"),
                                                    order = AttrNullNotNull(k, "order",
                                                        "asc")
                                                }).ToDictionary
                                            (k => k.name,
                                                k =>
                                                    new ConfigIndexColumn(){
                                                        Label = k.name,
                                                        OrderAsc =
                                                            string.Compare("asc",
                                                                k.order,
                                                                StringComparison
                                                                    .CurrentCultureIgnoreCase) == 0
                                                    },
                                                StringComparer.CurrentCultureIgnoreCase),
                                        IsPrimaryKey =
                                            (p.Attribute("primaryKey") != null) && (p.Attribute("primaryKey").Value.StartsWith("Y", StringComparison.InvariantCultureIgnoreCase) ? true : false),
                                        IsUnique = bool.Parse(AttrNullNotNull(p, "unique", "false"))
                                    })
                              .ToList(),

                QueryText = xqry.Value,

                Version = GetXmlAttr(xqry,
                    "version",
                    "0"),

                //  Attributes that can be overridden
                //
                Enabled =
                    bool.Parse(GetXmlAttr(xqry, "enabled", defEnabled)),

                Order = (xqry.Attribute("order") == null)
                    ? _mc.MConfig.DefQueryOrder
                    : ((int.Parse(xqry.Attribute("order").Value) > 0)
                        ? int.Parse(xqry.Attribute("order").Value)
                        : _mc.MConfig.DefQueryOrder),

                PersistScope =
                    (TargetQueryPersistScope)
                        Enum.Parse
                            (
                                typeof (TargetQueryPersistScope),
                                GetXmlAttr(xqry, "scope", defScope),
                                true),

                Phase =
                    (TaskPhase)
                        Enum.Parse
                            (
                                typeof (TaskPhase),
                                GetXmlAttr(xqry, "phase", defPhase),
                                true),

                InputList = GetXmlAttr(xqry, "inputList", null),

                TargetList = GetXmlAttr(xqry, "targetList", null),

                ParseOrder = xqIdx

            }).ToList();


            // =========================================================================================
            //
            //  Now complete some final configuration adjustment steps
            //
            cqDef.MaxOrder = cqDef.CnfQrys.Max(p => p.Order); // Get the highest directly specified query order

            //  Run a number of checks against each query
            //
            foreach (ConfigQuery pQ in cqDef.CnfQrys)
            {
                if (pQ.Order == _mc.MConfig.DefQueryOrder)
                    pQ.Order = cqDef.MaxOrder + 1; //  Change any query with a default order of 0 to one higher that any specified order

                //  Check and correct (where possible) the parsed query attributes
                //
                if (string.IsNullOrEmpty(pQ.Name))
                {
                    cqDef.AddErrorMsg(string.Format("<query> Q-{0}-{1:000}: Missing \"name\" attribute", cqDef.Name, pQ.ParseOrder)); // Error is no name given in the XML
                    pQ.Name = string.Format("Q-{0}-{1:000}", cqDef.Name, pQ.ParseOrder); // Build a "default" name
                }

                if (_mc.ModMgr.GetDerivedClassType("TargetQueryBase", pQ.ProviderName) == null)
                {
                    pQ.Enabled = false; // Disable any query without an associated provider loaded
                    cqDef.AddErrorMsg(string.Format("Query: [{0}] - Unknown provider - '{1}'", pQ.Name, pQ.ProviderName));
                }

                // Copy generic column label to the physical col name 
                //
                foreach (ConfigQueryIndex cfi in pQ.Indexes)
                    foreach (ConfigIndexColumn cfic in cfi.Columns.Values)
                    {
                        cfic.Name = cfic.Label;
                    }

                //  Construct the persistence table names
                //
                pQ.QryDefinition = cqDef; // Save a reference to the parent QueryDefinition
                pQ.SchemaName = GetSchemaName(pQ.PersistScope, pQ.Phase);
                pQ.TableName = ((string.IsNullOrEmpty(cqDef.Name)) ? pQ.Name : string.Format("{0}-{1}", cqDef.Name, pQ.Name)).Replace('.', '-');

                //  Instantiate the TableDef associated with this query
                //
                pQ.TDef = new TableDef(pQ);

                //  Parse any text substitution directives in the query text string
                //
                pQ.CompiledPattern = new TextSubstitution(_mc, pQ.QueryText, cqDef, new List<PreLoadValueCollectionItem>());

                //  Add to the list of defined queries in the Monitor Control
                //
                _mc.DefinedQueriesByQDefQName.AddOrUpdate(cqDef.Name,
                       new Dictionary<string, ConfigQuery>(StringComparer.CurrentCultureIgnoreCase),
                       (oldK, oldV) => oldV);
                _mc.DefinedQueriesByQDefQName[cqDef.Name].Add(pQ.Name, pQ);

                _mc.DefinedQueriesByQNameQDef.AddOrUpdate(pQ.Name,
                       new Dictionary<string, ConfigQuery>(StringComparer.CurrentCultureIgnoreCase),
                       (oldK, oldV) => oldV);
                _mc.DefinedQueriesByQNameQDef[pQ.Name].Add(cqDef.Name, pQ);

            }

            // =========================================================================================
            //
            //  Now check for ordering between queries based on each requirements
            //

            return cqDef;
        }


        private string GetSchemaName(TargetQueryPersistScope persistScope, TaskPhase taskPhase)
        {
            string returnedSchemaName = "Undefined";

            switch (persistScope)
            {
                case TargetQueryPersistScope.Global:
                    returnedSchemaName = "Global";
                    break;

                case TargetQueryPersistScope.Site:
                    returnedSchemaName = _mc.Site;
                    break;

                case TargetQueryPersistScope.Task:
                    returnedSchemaName = string.Format("{0}_Task", _mc.Site);
                    break;

                case TargetQueryPersistScope.Phase:
                    returnedSchemaName = string.Format("{0}_PH_{1}", _mc.Site, taskPhase.ToString());
                    break;

            }
            return (returnedSchemaName != null) ? returnedSchemaName.Replace('.', '-') : null;
        }

    }

}
