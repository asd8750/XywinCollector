using System;
using System.Collections.Generic;
using AlgerSoftwareDesigns.AlgerLib;
using CollectorCore.Repository;


namespace CollectorCore.WinReg
{
    public sealed class TargetWinReg : TargetBase
    {
       // public SqlInstance Instance { get; private set; }

        public readonly List<string> DatabaseList = new List<string>(); 


        //
        //  Methods
        //

        public override void Close()
        {
        }


        //  Constructors
        //
        public TargetWinReg(MonitorControl mc, string targetName, int targetTypeCode, Dictionary<string, string> extraProps, object invObj)
            : base(mc, targetName, targetTypeCode, extraProps, invObj)
        {
            //if (credential == null)
            //    Credential = new ALCredential(ALCredentialType.ADPassThrough);
        }

        public TargetWinReg() 
        { }
    }
}
