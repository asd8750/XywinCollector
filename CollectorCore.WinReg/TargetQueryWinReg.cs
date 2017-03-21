using System;
using System.Collections.Generic;
using CollectorCore;
using CollectorCore.Repository;
// ReSharper disable RedundantOverridenMember


namespace CollectorCore.WinReg
{
    public class TargetQueryWinReg : TargetQueryBase
    {
        //  Methods
        //
        public override void SubmitQuery(TaskUnitBase tuBase, TargetBase trgt, DateTime captureTime, List<DvrGroupRow> trgtGrpRows)
        {
            //  TODO: Add any special collections to the source text substitution collection

            base.SubmitQuery(tuBase, trgt, captureTime, trgtGrpRows);
        }


        //
        //  Constructors
        //
        public TargetQueryWinReg(MonitorControl mc, ConfigQuery cnfQry) : base(mc, cnfQry) { }

        public TargetQueryWinReg() 
        { }
    }
}
