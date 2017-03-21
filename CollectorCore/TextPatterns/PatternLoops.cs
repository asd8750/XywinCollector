using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace CollectorCore
{

    // ============================================================================================
    //
    //  PatternUsing -- Handle values in the first row of the associated value collection
    //
    // ============================================================================================
    [Directive(Name = "Using")]
    public class PatternUsing : PatternLoop
    {
        public PatternUsing(PatternRoot root, List<string> pathParts)
            : base(root, null, pathParts)
        {
            DoNotLoop = true;
        }
    }


    // ============================================================================================
    //
    //  PatternLoop -- Handle looping through each row in the associated value collection
    //
    // ============================================================================================
    [Directive(Name = "Loop")]
    public class PatternLoop : PatternDirective
    {
        private int _idxActive = -1;
        private int attachCount = 0;

        public PatternLoop OuterLoop = null;

        //  Loop actionmodifier flags
        //
        protected bool DoNotLoop = false;   // Do not loop -- process only the firrst row of associated value collection
        protected bool ResetOutput = false; // Reset the output string to what is was at the start of the loop
        protected bool SubmitAtEnd = false; // Submit the generated string as it is at the end of the current loop iteration

        //
        //  Compile phase methods
        //
        public override void AttachTo(PatternGroup hostGroup)
        {
            if (attachCount++ > 0)
                throw new ApplicationException("attachCount not zero!");

            PatternGroup OldParent = hostGroup.Parent;
            if (OldParent != null)
            {
                OldParent.Remove(hostGroup);
                OldParent.Add(this);
            }
            this.Add(hostGroup);
        }


        //
        //  Generation phase methods
        //
        protected override void Generate()
        {
            //StringBuilder sbRet = new StringBuilder(); // All Generate for contained Pattern objects
            string collectionName = PathParts[1];

            if (!Root.NamedCollections.ContainsKey(collectionName))
            {
                Root.AddErrorMsg(string.Format("$Using: Cannot find valueList '{0}'", collectionName));
            }

            else
            {
                int strLen = Root.OutputSB.Length;  // Save the current length of the generated string
                foreach (DvrGroupRow activeRow in ((IEnumerable<DvrGroupRow>)Root.NamedCollections[collectionName]))
                {
                    _idxActive = Root.PushActiveRow(activeRow);
                    base.Generate(); // All Generate for contained Pattern objects
                    Root.PopActiveCollection(_idxActive);
                    if (DoNotLoop) break;
                    if (SubmitAtEnd) Root.SubmitQueryText(Root.OutputSB.ToString());
                    if (ResetOutput) Root.OutputSB.Length = strLen;
                }
            }
            //return sbRet;
        }


        //  Constructor
        //
        public PatternLoop(PatternRoot root, PatternGroup hostGroup, List<string> pathParts)
            : base(root, pathParts)
        {
            Role = DirectiveType.Attribute; // Attribute type
            DoNotLoop = false;

            // Look for loop modifiers
            //
            if (pathParts.Count > 2)
            {
                List<string> modifiers = pathParts[2].Split(new char[]{
                    ','
                }).ToList();
                foreach (string strMod in modifiers)
                {
                    switch (strMod.ToLower())
                    {
                        case "reset":
                            ResetOutput = true;
                            break;

                        case "submit":
                            SubmitAtEnd = true;
                            break;
                    }
                }
            }
        }
    }
}
