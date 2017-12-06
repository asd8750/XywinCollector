using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using CollectorCore;
using CollectorCore.Repository;
// ReSharper disable RedundantOverridenMember

namespace CollectorCore.WMI
{
    public class TargetQueryWMI : TargetQueryBase
    {
        //  Methods
        //
        public override Type TargetType => typeof(TargetWMI);  // Requires a TargetWMI to connect to the destination

        public override void SubmitQuery(TaskUnit tuBase, TargetBase trgt, DateTime captureTime, List<DvrGroupRow> trgtGrpRows)
        {
            //  TODO: Add any special collections to the source text substitution collection

            base.SubmitQuery(tuBase, trgt, captureTime, trgtGrpRows);
        }

        //
        //  Constructors
        //
        public TargetQueryWMI(MonitorControl mc, ConfigQuery cnfQry) : base(mc, cnfQry) { }

        public TargetQueryWMI()
        {
        }
    }
}
