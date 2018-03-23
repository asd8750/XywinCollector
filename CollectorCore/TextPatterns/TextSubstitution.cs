using System;
using System.Collections.Generic;
using System.Text;

namespace CollectorCore
{

    public class TextSubstitution : IDisposable
    {
        //  Private properties
        //
        private MonitorControl _mc = null;
        private TemplateParser _tkParser;

        //  Public properties
        //
        public TaskUnit TUnit { get; private set; } // Reference to the current TaskUnit
        public string QryPattern { get; private set; }
        public PatternRoot PtnRoot { get; private set; } // Current pattern being processed

        // =================================================================================================================
        //  Public Methods
        // =================================================================================================================
        //
        //  GenerateQuery -- Process the compiled pattern and submit the resulting text query
        //
        public void Generate(Action<string> processQuery)
        {
            StringBuilder processResult = PtnRoot.Generate(processQuery, GetValue);  // Now call the pattern's compiled Generate method to walk the compile tree
        }

        public void Generate(Action<string> processQuery, Func<string, string, string, string> funcGetValue)
        {
            StringBuilder processResult = PtnRoot.Generate(processQuery, funcGetValue);  // Now call the pattern's compiled Generate method to walk the compile tree
        }

        //public void Generate(Action<string> processQuery, Func<string, string, string> funcGetValue)
        //{
        //    StringBuilder processResult = PtnRoot.Generate(processQuery, funcGetValue);  // Now call the pattern's compiled Generate method to walk the compile tree
        //}



        /// <summary>
        /// 
        /// </summary>
        /// <param name="listName"></param>
        /// <param name="valueName"></param>
        /// <returns></returns>
        public string GetValue(string className, string listName, string valueName)
        {
            string retValue = String.Format("<<{0}.{1}>>", (!string.IsNullOrEmpty(listName)) ? listName : "--", valueName);

            for (int ci = PtnRoot.ActiveRows.Count - 1; ci >= 0; ci--)
            {
                DvrGroupRow currentRow = ((DvrGroupRow) PtnRoot.ActiveRows[ci]);
                if (currentRow.ContainsColumnName(valueName))
                {
                    retValue = currentRow[valueName].ToString();
                    break;
                }
            }
            return retValue;
        }



        // =================================================================================================================
        //  Pattern Compilation
        // =================================================================================================================
        //

        /// <summary>
        /// Compile -- Compile the pattern into an action tree
        /// </summary>
        public PatternRoot Compile(List<PreLoadValueCollectionItem> preLoadList)
        {
            _tkParser = new TemplateParser(QryPattern);
            PtnRoot = new PatternRoot(_mc, QryPattern);

            PatternGroup ptnGrp = PtnRoot;

            for (int idx = preLoadList.Count - 1; idx >= 0; idx--)
            {
                PtnRoot.AddValueCollection(preLoadList[idx].Name, preLoadList[idx].RowList);
                PatternUsing ptnUsing = new PatternUsing(PtnRoot, new List<string>() { "using", preLoadList[idx].Name });
                ptnGrp.Add(ptnUsing);
                ptnGrp = ptnUsing;
            }

            _tkParser.GetNextToken();  // Prime the token scanner

            PatternGroup parsedPattern = ParseGroup(null, 0);    // Parse the pattern and compile the pattern tree
            ptnGrp.Add(parsedPattern);

            PtnRoot.UnscannedCount = QryPattern.Length - _tkParser.Index;  // Check for any unscanned text
            if (PtnRoot.UnscannedCount > 0)
                PtnRoot.AddErrorMsg("Extra right brace '}' found -- Remaining characters ignored");

            return PtnRoot;
        }


        // 
        //  ParseGroup -- Handle all tokens appearing within this pattern group
        //
        private PatternGroup ParseGroup(PatternGroup hostGroup, int depth)
        {
            PatternGroup newPBC = null;
            PatternGroup thisGroup = null;

            while (_tkParser.CurrentToken.TkType != TokenType.EOF) // Loop until EOF or end of group
            {
                //  Handle the PatternDirective case first - It must be the first token in this group scan
                //
                if (thisGroup == null) // First token of this invoke
                {
                    if ((_tkParser.CurrentToken.TkType == TokenType.Text) && (_tkParser.CurrentToken.Text.StartsWith("$"))) // Special case - Directive?
                    {
                        newPBC = PatternDirective.CreateDirective(PtnRoot, hostGroup, _tkParser.CurrentToken);
                        _tkParser.GetNextToken(); // Get the next token
                        if (_tkParser.CurrentToken.TkType != TokenType.RBrace) // The next token must be end of group
                            PtnRoot.AddErrorMsg("Expecting right brace after a directive");
                        return newPBC;
                    }
                }

                if (thisGroup == null)
                {
                    thisGroup = new PatternGroup(PtnRoot, _tkParser.CurrentToken);
                    thisGroup.AttachTo(hostGroup);
                }

                //  Not a directive, so treat as a normal group object
                //
                if (_tkParser.CurrentToken.TkType == TokenType.Text)
                {
                    newPBC = new PatternString(PtnRoot, _tkParser.CurrentToken); // We have a normal
                    _tkParser.GetNextToken();
                }

                else if (_tkParser.CurrentToken.TkType == TokenType.LBrace)
                {
                    _tkParser.GetNextToken(); // Scan past the left brace
                    newPBC = ParseGroup(thisGroup, depth + 1);
                    if (_tkParser.CurrentToken.TkType == TokenType.RBrace)
                        _tkParser.GetNextToken(); // Scan past the right brace
                    else
                    {
                        PtnRoot.AddErrorMsg("Expected a right closing brace -'}'");
                        return thisGroup;
                    }
                }

                else
                    break; // The token is either an EOF or right brace (end of group)

                newPBC.AttachTo(thisGroup);
            }
            return thisGroup;
        }


        //
        //  Constructor
        //
        public TextSubstitution(MonitorControl mc, string patternString, List<PreLoadValueCollectionItem> preLoadList)
            : this(mc, null, patternString, null, preLoadList) { }

        public TextSubstitution(TaskUnit tUnit, string patternString, ConfigQueryXmlDefinition qxDef, List<PreLoadValueCollectionItem> preLoadList)
           : this(tUnit.TRun.MC, tUnit, patternString, qxDef, preLoadList) { }


        private TextSubstitution(MonitorControl mc, TaskUnit tUnit, string patternString, ConfigQueryXmlDefinition qxDef, List<PreLoadValueCollectionItem> preLoadList)
        {
            TUnit = tUnit;
            _mc = mc;
            QryPattern = patternString;
            PtnRoot = Compile(preLoadList);
            PtnRoot.QxDef = qxDef;
        }

        public void Dispose()
        { }
    }


    public class PreLoadValueCollectionItem
    {
        public string Name;
        public IEnumerable<DvrGroupRow> RowList;
    }

}