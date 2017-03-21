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
        public TargetWinReg(string name, ALCredential credential, int maxOpenAttempts)
            : base(name,
                   credential,
                   maxOpenAttempts)
        {
            if (credential == null)
                Credential = new ALCredential(ALCredentialType.ADPassThrough);
        }

        public TargetWinReg() 
        { }
    }
}
