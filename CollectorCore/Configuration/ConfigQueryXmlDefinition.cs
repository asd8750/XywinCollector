
using System;
using System.Collections.Generic;
using System.Xml.Linq;

namespace CollectorCore
{
    //
    // =======
    //
    public class ConfigQueryXmlDefinition
    {
        private static int _nextCqdSeq = 1;  // next sequence number to assign (STATIC)

        public string Name = String.Empty; // Name for this query set definition 
        public string Path; // File path to the XML definition file
        public readonly int CqdSeq = _nextCqdSeq++; //Sequence number of this ConfigQueryXmlDefinition

        public XElement QDefXml; // In-memory XML structure

        public int MaxOrder = 0; // Largest Order clause found on a Query
        public List<ConfigQuery> CnfQrys = new List<ConfigQuery>();

        //  Error messages
        //
        public int ParseErrors = 0;
        public List<string> ParseErrorList = new List<string>();

        //  Indexer
        //
        public ConfigQuery this[string qryName]
        {
            get { return CnfQrys.Find(q => (string.Compare(qryName, q.Name, StringComparison.CurrentCultureIgnoreCase)) == 0); }
        }

        public ConfigQuery this[int qryIdx]
        {
            get { return CnfQrys[qryIdx]; } // Return query by list position
        }

        //  Methods
        //
        public bool ContainsKey(string qryName)
        {
            return (CnfQrys.FindIndex(q => (string.Compare(qryName, q.Name, StringComparison.CurrentCultureIgnoreCase) == 0)) >= 0);
        }

        public void AddErrorMsg(string errMsg) // Add an error message to this QueryDefinition
        {
            ParseErrors++;
            ParseErrorList.Add(errMsg);
        }

        //  Constructor
        //
        public ConfigQueryXmlDefinition(string name, string path, XElement qDefXml)
        {
            Name = name; // Save the name and XML file path
            Path = path;
            QDefXml = qDefXml;
        }

        public ConfigQueryXmlDefinition() {}
    }

}
