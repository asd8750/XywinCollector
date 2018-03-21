using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace CollectorCore
{
    /// <summary>
    /// A pattern reference to a value from an InfoList value collection.  
    /// PathParts[0] = valueName or listname.ValueName
    /// PathParts[1] = (Optional) Default value if no value found
    /// </summary>
    public class PatternValue : PatternDirective
    {

        protected override void Generate()
        {
            int dIdx = PathParts[0].IndexOf("."); // Index of the first period
            string listName = (dIdx >= 0) ? PathParts[0].Substring(0, dIdx) : String.Empty;  // Get possible collection name
            string valueName = (dIdx >= 0) ? PathParts[0].Substring(dIdx + 1) : PathParts[0]; // Drop the first 2 characters ($$)

            string result = Root.GetValue("List", listName, valueName);

            Root.OutputSB.Append(result);
            //StringBuilder sbOutInner = new StringBuilder(result);
            //return sbOutInner;
        }

        public PatternValue(PatternRoot root, List<string> pathParts)
            : base(root, pathParts) { }
    }
}
