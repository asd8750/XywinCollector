using System;
using System.Collections.Generic;
using System.Text;

namespace CollectorCore
{

    // ============================================================================================
    //
    //  PatternRoot -- Contains a information about the compiler pattern structure
    //
    // ============================================================================================
    public class PatternRoot : PatternGroup, IDisposable
    {
        private object _lockPtRoot = new object(); // Pattern root lock

        public MonitorControl MC { get; private set; }
        public Dictionary<string, object> NamedCollections = new Dictionary<string, object>(StringComparer.CurrentCultureIgnoreCase);
        public List<DvrGroupRow> ActiveRows = new List<DvrGroupRow>();
        public StringBuilder OutputSB = null;

        public ConfigQueryXmlDefinition QxDef { get; set; }

        protected Action<string> ActionSubmitQueryText;
        protected Func<string, string, string, string> FuncGetValue;
        //protected TaskUnit TUnit = null; // Used during Generate --  Reference to the current TaskUnit

        public Dictionary<string, List<string>> RequiredQueries = new Dictionary<string, List<string>>(StringComparer.CurrentCultureIgnoreCase); // <queryName>,<queryDefName>

        public int UnscannedCount = 0;

        public int SubmitCount { get; private set; } // Number of queries submitted
        public bool SubmitFlag { get; private set; } // True if a statement 

        /// <summary>
        /// String generation entry point.  This will execute the compiled pattern object structure
        /// </summary>
        /// <returns>Stringbuilder holding the final query to be submitted</returns>
        public StringBuilder Generate(Action<string> processQuery, Func<string, string, string, string> funcGetValue )
        {
            //if (TUnit != null) throw new ApplicationException("Generate called again during an existing execution");

            OutputSB = new StringBuilder(); // Get ready for a new output string

            ActionSubmitQueryText = processQuery; // Save the reference to the submit action method
            FuncGetValue = funcGetValue; // Save the reference to the get value function

            lock (_lockPtRoot) // Lock the counter
            {
                SubmitCount = 0; // Initialize current state
                SubmitFlag = true;
            }

            base.Generate();    // Entry point for execution of the compiled pattrn
            if (SubmitFlag)                                 // Only submit the generated query if
                SubmitQueryText(OutputSB.ToString());

            //TUnit = null;  // Clear this reference
            return OutputSB;
        }


        //  Required Query method
        //
        public void AddRequiredQuery(string qryName, string qryDefName)
        {
            if (!RequiredQueries.ContainsKey(qryName))
                RequiredQueries.Add(qryName, new List<string>()); // Add a new query name to the dictionary
            if (!RequiredQueries[qryName].Contains(qryDefName))
                RequiredQueries[qryName].Add(qryDefName);  // Add an optional QueryDefinition name
        }

        //  Value collection methods
        //
        public string GetValue(string className, string listName, string valueName)
        {
            return FuncGetValue(className, listName, valueName);
        }

        public void AddValueCollection(string clName, IEnumerable<DvrGroupRow> dvrList)
        {
            NamedCollections.Add(clName, dvrList); // Add standard value collections
        }


        //
        //  Current Row Stack Manipulation
        //
        public int PushActiveRow(DvrGroupRow activeRow)
        {
            ActiveRows.Add(activeRow);
            return ActiveRows.Count - 1; // Return the current top index of the list to the caller
        }

        public DvrGroupRow PopActiveCollection(int idxExpected)
        {
            if (ActiveRows.Count <=0)
                throw new ApplicationException("Cannot pop from empty ActiveRows");
            else if ( idxExpected != (ActiveRows.Count -1))
                throw new ApplicationException(string.Format("Supplied index '{0}' does not match Active count '{1}", idxExpected, (ActiveRows.Count - 1)));

            DvrGroupRow poppedRow = ActiveRows[ActiveRows.Count - 1];
            ActiveRows.RemoveAt(ActiveRows.Count - 1);
            return poppedRow;
        }


        /// <summary>
        /// Submit the constructed query text to the passed action function
        /// </summary>
        /// <param name="queryText">Text Query string</param>
        public void SubmitQueryText(string queryText)
        {
            lock (_lockPtRoot)
            {
                ++SubmitCount;
                SubmitFlag = false;
            }
            ActionSubmitQueryText(queryText);
        }

        public void AddErrorMsg(string errorMsg)
        {
            ErrorMsgs.AppendLine(errorMsg);
        }


        //
        //  Constructor
        //
        public PatternRoot(MonitorControl mc, string pattern)
        {
            MC = mc;
            Text = new StringBuilder(pattern); // Save the pattern to be compiled
            Root = this;  // Save the root TextSubstitution object
            Parent = null;
            Depth = 0;
        }

        public void Dispose()
        {
            ActiveRows.Clear();
            ActiveRows = null;
            NamedCollections.Clear();
            NamedCollections = null;
        }
    }

}
