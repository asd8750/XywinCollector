using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace CollectorCore
{
    public class DirectiveAttribute : Attribute
    {
        public string Name { get; set; }
        public DirectiveAttribute()
        {
            Name = "unknown";
        }
    }

    //
    //  PatternDirective -- Contains instructions that will be interpreted at string generation time
    //
    public class PatternDirective : PatternGroup
    {
        public enum DirectiveType
        {
            Unknown = 0,
            Group = 1,
            Attribute = 2
        }

        public DirectiveType Role { get; protected set; }
        protected List<string> PathParts = new List<string>();

        /// <summary>
        /// Create the proper PatternDirective based object for the given pattern token
        /// </summary>
        /// <param name="root"></param>
        /// <param name="tkn"></param>
        /// <returns>Returns a PatternDirective based object</returns>
        public static PatternDirective CreateDirective(PatternRoot root, PatternGroup hostGroup, ParserToken tkn)
        {
            List<string> pathParts = new List<string>();
            PatternDirective retDirective = null;

            //  Parse the directive text string after the initial "$" is removed
            //
            string pPat = @"^(?:([^:]+?)(?:(\:|(?=$))))+?$";
            MatchCollection tm = Regex.Matches(tkn.Text.Substring(1),
                pPat,
                RegexOptions.IgnoreCase);

            //  Parse the InfoList Path into the component parts
            //
            if (tm.Count > 0)
            {
                pathParts = (from Capture cap in tm[0].Groups[1].Captures
                             select cap.Value).ToList();
            }

            //  Now select the type of directive
            //
            if (pathParts[0].StartsWith("$"))
            {
                pathParts[0] = pathParts[0].Substring(1);   // Value reference = remove the second "$"
                retDirective = new PatternValue(root, pathParts); // A variable value reference
            }
            else
            {
                string strDirectiveName = pathParts[0];
                if (root.MC.DefinedPatternDirectives.ContainsKey(strDirectiveName))
                {
                    Type ptnType = root.MC.DefinedPatternDirectives[strDirectiveName];
                    retDirective = (PatternDirective) Activator.CreateInstance(ptnType,
                        new object[]{
                            root,
                            hostGroup,
                            pathParts
                        });
                }
                else
                {
                    throw new ApplicationException(string.Format("Unknown PatternDirective name: '{0}'", strDirectiveName));
                }
            }
            return retDirective;
        }


        //  Constructors
        //
        public PatternDirective(PatternRoot root, List<string> pathParts)
            : base(root, null)
        {
            PathParts = pathParts;  // Save the directive path details
            Role = DirectiveType.Unknown; //This directive has no role
        }
    }


}
