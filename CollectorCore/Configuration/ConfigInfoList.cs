using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace CollectorCore
{
    public class ConfigInfoList
    {
        public string Name { get; private set; }
        public string Path { get; private set; }
        public string QueryText { get; private set; }
        public List<string> PathParts { get; private set; }
        public List<ConfigInfoListColumn> GroupColumns = new List<ConfigInfoListColumn>();


        static public ConfigInfoList CreateConfigInfoList(string name, string path, string queryText, List<ConfigInfoListColumn> ilCols)
        {
            string qryInfoList = queryText;
            List<string> pathParts = new List<string>();

            //  Parse any path present
            //
            if ((path.Length > 0) && (path.Substring(0, 1) == "{"))
            {
                MatchCollection tm = Regex.Matches(path,
                    @"^\{(?:([^:}]+?)(?:(\:|(?=(\}|$)))))+?\}$",
                    RegexOptions.IgnoreCase);

                //  Parse the InfoList Path into the component parts
                //
                if (tm.Count > 0)
                {
                    pathParts = (from Capture cap in tm[0].Groups[1].Captures
                                 select cap.Value).ToList();
                }
            }

            //  Any embedded CDATA query overrides any query from the path
            //
            if (!string.IsNullOrEmpty(queryText))
            {
                if (pathParts.Count > 0)
                    pathParts[0] = "$CDATA-Query";
                else
                {
                    pathParts.Add("$CDATA-Query");
                }
                qryInfoList = queryText;
            }

            //  If no GroupBy column list was specified, then check for a comma separated list in the path
            //
            else if ((ilCols.Count == 0) && (pathParts.Count >= 4) && (!string.IsNullOrEmpty(pathParts[3])))
            {
                ilCols = pathParts[3].Split(new char[]{ ',' }).Select((cn, idx) => new ConfigInfoListColumn(cn, true, idx)).ToList();
            }

            return new ConfigInfoList(name, path, qryInfoList, pathParts, ilCols);
        }


        private ConfigInfoList(string name, string path, string queryText, List<string> pathParts, List<ConfigInfoListColumn> gbCols )
        {
            Name = name;
            Path = path;
            QueryText = queryText;
            PathParts = pathParts;
            GroupColumns = gbCols;
        }
    }

    public class ConfigInfoListColumn
    {
        public string Name { get; private set; } // Sort/group column name
        public bool IsAsc { get; private set; }  // True if ascending, false is descending
        public int Ordinal { get; private set; }

        public ConfigInfoListColumn(string name, bool isAsc, int ordinal)
        {
            Name = name;
            IsAsc = isAsc;
            Ordinal = ordinal;
        }
    }

}
