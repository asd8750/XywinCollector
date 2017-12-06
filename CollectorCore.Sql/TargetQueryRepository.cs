using System;
using System.Collections.Generic;
using System.Data;
using CollectorCore.Sql;
// ReSharper disable RedundantOverridenMember

namespace CollectorCore.Repository
{
    public class TargetQueryRepository : TargetQuerySql
    {
        public override Type TargetType => typeof(TargetSql);  // Requires a TargetSql to connect to the destination


        public override void SubmitQuery(TaskUnit tuBase, TargetBase trgt, DateTime captureTime, List<DvrGroupRow> trgtGrpRows)
        {
            //  TODO: Add any special collections to the source text substitution collection

            base.SubmitQuery(tuBase, trgt, captureTime, trgtGrpRows);
        }


        //
        //  Constructors
        //
        public TargetQueryRepository(MonitorControl mc, ConfigQuery cnfQry) : base(mc, cnfQry) { }

        public TargetQueryRepository()
        { }
    }
}
