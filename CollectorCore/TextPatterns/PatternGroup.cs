using System;
using System.Collections.Generic;
using System.Text;

namespace CollectorCore
{

    // =======================================================================================================  
    //
    //  P a t t e r n   T o k e n    C l a s s e s 
    //
    // ========================================================================================================

    // ============================================================================================
    //
    // PatternGroup -- Pattern structure base class
    //
    // ============================================================================================
    public class PatternGroup
    {
        protected int debugLoop = 0;

        //  Pattern structure information 
        //
        public PatternRoot Root { get; protected internal set; }
        public PatternGroup Parent { get; protected internal set; }

        public readonly List<PatternGroup> GroupList = new List<PatternGroup>(); // Pattern objects at this level

        public StringBuilder Text { get; protected set; }
        public StringBuilder ErrorMsgs = new StringBuilder();

        public int Depth { get; protected internal set; }
        public int StartColumn { get; protected internal set; }

        //
        //  Generation phase methods
        //
        protected virtual void Generate()
        {
            foreach (PatternGroup pgrp in GroupList)
            {
                pgrp.Generate(); // Generate the output string for this group
            }
        }


        //
        //  Compile phase methods
        //
        public void Add(PatternGroup newMember)
        {
            if (newMember != null)
            {
                this.GroupList.Add(newMember);
                newMember.Depth = this.Depth + 1;
                newMember.Parent = this;
            }
        }

        public void Remove(PatternGroup memberToRemove)
        {
            GroupList.Remove(memberToRemove);
            memberToRemove.Parent = null;
        }

        public virtual void AttachTo(PatternGroup hostGroup)
        {
            if ((hostGroup != null) && (this.Parent == null))
            hostGroup.Add(this);
        }

        //
        //  Constructors
        //
        public PatternGroup(PatternGroup root, ParserToken tkn)
        {
            Root = root as PatternRoot;
            if (tkn != null)
            {
                StartColumn = tkn.Index ;
                Text = new StringBuilder(tkn.Text);
            }
        }

        public PatternGroup() {}
    }


    // ============================================================================================
    //
    //  PatternString -- Contains a string of text
    //
    // ============================================================================================
    public class PatternString : PatternGroup
    {
        protected override void Generate()
        {
            Root.OutputSB.Append(Text);
        }

        public PatternString(PatternRoot root, ParserToken tkn)
            : base(root, tkn)
        {}
    }

}
