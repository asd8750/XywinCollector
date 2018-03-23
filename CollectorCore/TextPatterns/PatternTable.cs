using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace CollectorCore
{
    //[Directive(Name = "Table")]
    //public class PatternTable : PatternDirective
    //{

    //    protected override void Generate()
    //    {
    //        string strTable = PathParts[1];

    //        if ((Root.MC.DefinedQueriesByScope.ContainsKey("Site")) && (Root.MC.DefinedQueriesByScope["Site"].ContainsKey(strTable)))
    //            Root.OutputSB.Append(Root.MC.DefinedQueriesByScope["Site"][strTable].FullTableName);
    //        else
    //        {
    //            if ((Root.MC.DefinedQueriesByScope.ContainsKey("Global")) && (Root.MC.DefinedQueriesByScope["Global"].ContainsKey(strTable)))
    //                Root.OutputSB.Append(Root.MC.DefinedQueriesByScope["Global"][strTable].FullTableName);
    //            else
    //            {
    //                Root.AddErrorMsg(string.Format("$Using: Cannot find table '{0}'", strTable));
    //                Root.OutputSB.AppendFormat("<<{0}>>", strTable);
    //            }
    //        }
    //    }


    //    //  Constructor
    //    //
    //    public PatternTable(PatternRoot root, PatternGroup hostGroup, List<string> pathParts)
    //        : base(root, pathParts)
    //    {
    //        Role = DirectiveType.Group; // Attribute type
    //    }
    //}



    [Directive(Name = "Repository")]
    public class PatternRepository : PatternDirective
    {
        protected override void Generate()
        {
            List<string> tnParts = new List<string>();
            tnParts = PathParts[1].Split(new char[]{ '.' }).ToList();
            Root.OutputSB.AppendFormat("[{0}].[{1}]", tnParts[0], tnParts[1]);
        }

        //  Constructor
        //
        public PatternRepository(PatternRoot root, PatternGroup hostGroup, List<string> pathParts)
            : base(root, pathParts)
        {
            Role = DirectiveType.Group; // Attribute type
        }
    }



    [Directive(Name = "Query")]
    public class PatternQuery : PatternDirective
    {
        private string qryName = "";
        private string qryDef = "";

        protected override void Generate()
        {
            string tableName = Root.GetValue("Query", qryDef, qryName);  // Get the full table name associated with the named query

            Root.OutputSB.Append(tableName);


            //if (Root.MC.DefinedQueriesByQDefQName.ContainsKey(qryDef))
            //{
            //    if (Root.MC.DefinedQueriesByQDefQName[qryDef].ContainsKey(qryName))
            //        Root.OutputSB.Append(Root.MC.DefinedQueriesByQDefQName[qryDef][qryName].FullTableName);
            //    else
            //    {
            //        Root.AddErrorMsg(string.Format("$Using: Cannot find Query '{0}'", qryName));
            //        Root.OutputSB.AppendFormat("<<{0}>>", qryName);
            //    }
            //}
            //else
            //{
            //    Root.AddErrorMsg(string.Format("$Using: Cannot find QueryDef '{0}'", qryDef));
            //    Root.OutputSB.AppendFormat("<<{0}>>", qryDef);
            //}

            //if (Root.MC.DefinedQueriesByScope["Site"].ContainsKey(strTable))
            //    Root.OutputSB.Append(Root.MC.DefinedQueriesByScope["Site"][strTable].FullTableName);
            //else
            //{
            //    if (Root.MC.DefinedQueriesByScope["Global"].ContainsKey(strTable))
            //        Root.OutputSB.Append(Root.MC.DefinedQueriesByScope["Global"][strTable].FullTableName);
            //    else
            //    {
            //        Root.AddErrorMsg(string.Format("$Using: Cannot find table '{0}'", strTable));
            //        Root.OutputSB.AppendFormat("<<{0}>>", strTable);
            //    }
            //}
        }


        //  Constructor
        //
        public PatternQuery(PatternRoot root, PatternGroup hostGroup, List<string> pathParts)
            : base(root, pathParts)
        {
            Role = DirectiveType.Group; // Attribute type

            switch (pathParts.Count)
            {
                case 1:
                    root.MC.AddErrorMsg("No query name specified after $Query");
                    break;

                case 2:
                    qryName = pathParts[1];
                    qryDef = (root.QxDef != null) ? root.QxDef.Name : "";  // Name of the Query def container
                    root.AddRequiredQuery(pathParts[1], ""); // Only query name is present
                    break;

                default:
                    qryName = pathParts[1];
                    qryDef = pathParts[2];
                    root.AddRequiredQuery(pathParts[1], pathParts[2]); // query name and queryDef name is supplied
                    break;
            }

        }
    }
}
