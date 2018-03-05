using System;
using System.Collections.Generic;
using AlgerSoftwareDesigns.AlgerLib;
using CollectorCore.Repository;


namespace CollectorCore.WinReg
{
    public sealed class TargetWinReg : TargetBase
    {

        //
        //  Methods
        //
        public override TargetConnectionBase CreateTargetConnection()
        {
            return (new TargetConnectionWinReg(this)) as TargetConnectionBase;
        }

        //  Constructors
        //
        public TargetWinReg(MonitorControl mc, string targetName, int targetTypeCode, Dictionary<string, string> extraProps, object invObj)
            : base(mc, targetName, targetTypeCode, extraProps, invObj) { }
    }

    public class TargetConnectionWinReg : TargetConnectionBase
    {
        private TargetWinReg myTarget = null;

        protected override bool OpenImplSpecific()
        {
            return true;
        }

        public override void Close() { }


        //
        //  Constructors
        //
        public TargetConnectionWinReg(TargetBase target) : base(target)
        {
            myTarget = (TargetWinReg) target;
        }
    }


}
