using System;
using System.Collections.Generic;

namespace CollectorCore
{
    /// <summary>
    /// ConfigQuery contains all information about a query that was parsed from the input XML configuration files.
    /// </summary>
    public class ConfigQuery
    {
        public string Name; // Query name
        public string Version; // Used to distinquish queries with the same name

        public string Description; // Description text

        public string ProviderName; // Data provider classname
        public string QueryText; // Text of the main query text

        public string InputList; // 

        private static int _cnfQSeq = 0; // 
        public int CnfQSeq { get; private set; } // Creation sequence number for the ConfigQuery

        public ConfigQueryDefinition QryDefinition;

        //  Resulting repository table identification
        //
        //public TableDef TDef = null; // TableDef reference to the persisted table
        //public string TablePrefix = string.Empty; // Table prefix from configuration XML attribute
        //public string SchemaName = string.Empty; // Full schema name of the associated database table
        public string TableName = string.Empty; // Full table name of the associated database table

        //public string FullTableName
        //{ get { return string.Format("[{0}].[{1}]", SchemaName, TableName); } }

        //  Execution Control
        //
        public bool Enabled = true; // If true, this query is eligible for 
        public int Order; // Query execution ordering group number
        public TaskPhase Phase;
        public TableDefPersistScope PersistScope; // Data visibility scope

        public TextSubstitution CompiledPattern = null; // Compiled text query pattern structure

        //  Target information
        //
        public string TargetList = ""; // Targetlist string parsed from the attribute

        //  Table Columns and Indexes
        //
        public List<ConfigQuerySysCol> SysColumns = new List<ConfigQuerySysCol>(); // Extra information about how a column is to be handled
        public List<ConfigQueryIndex> Indexes = new List<ConfigQueryIndex>();

        //  Parsing information
        //
        public int ParseOrder = 0;  // Node position within the XML "queries"
        public int ErrorCnt = 0;  // Number of parsing errors
        public List<string> ErrorMsgs = new List<string>(); // Array to hold error messages 

        //  Methods
        //
        public int PrimaryIndexOrdinal
        {
            get
            {
                for (int idx=0;  idx < Indexes.Count; idx++)
                    if (Indexes[idx].IsPrimaryKey)
                        return idx;
                return (Indexes.Count > 0) ? 0 : -1;
            }
        }


        public ConfigQuery()
        {
            CnfQSeq = ++_cnfQSeq; // Assign the next sequence number to this ConfigQuery
        }
    }

    //  Index Configuration
    //
    public class ConfigQueryIndex
    {
        public string Name; // Query name
        public bool IsUnique = false;
        public bool IsPrimaryKey = false;
        public Dictionary<string, ConfigIndexColumn> Columns = new Dictionary<string, ConfigIndexColumn>(StringComparer.CurrentCultureIgnoreCase);
    }

    public class ConfigIndexColumn
    {
        public string Name;
        public string Label;
        public bool OrderAsc = true;
    }

    public class ConfigQuerySysCol
    {
        public string Name;
        public ResultSignatureCol SysCol;
    }
 }
