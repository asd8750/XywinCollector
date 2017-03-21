using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace CollectorCore
{
    public class ConfigQueryGroup
    {
        public string Name;     // Query set name
        public string QDefName; // Link to base QueryDefinition
        public string PersistScope;
        public Dictionary<string, ConfigQueryGroupMember> Members = new Dictionary<string, ConfigQueryGroupMember>(StringComparer.CurrentCultureIgnoreCase);
    }

    public class ConfigQueryGroupMember
    {
        public string Name;     // Name of referenced query 
        public int Order;
        public ConfigQuery CnfQry;
        public string QDefName; // Name of QueryDefinition containing this query
    }
}
