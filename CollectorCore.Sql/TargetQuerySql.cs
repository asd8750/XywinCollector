using System;
using System.Collections.Generic;
using System.Data;
using CollectorCore;
using CollectorCore.Repository;
// ReSharper disable RedundantOverridenMember


namespace CollectorCore.Sql
{
    public class TargetQuerySql : TargetQueryBase
    {
        //  Properties
        //
        protected override Type TargetType => typeof(TargetSql);


        //  Methods
        //
        //public override void SubmitQuery(TaskUnit tuBase, TargetBase trgt, DateTime captureTime, List<DvrGroupRow> trgtGrpRows)
        //{
        //    //  TODO: Add any special collections to the source text substitution collection
        //    base.SubmitQuery(tuBase, trgt, captureTime, trgtGrpRows);
        //}

        //public override TargetBase GetTarget(List<DvrGroupRow> trgtGrpRows, string[] colNames = null)
        //{
        //    return base.GetTarget(trgtGrpRows, colNames);
        //}


        //
        //  Constructors
        //
        public TargetQuerySql(MonitorControl mc, ConfigQuery cnfQry) : base(mc, cnfQry) { }

        public TargetQuerySql() : base() { }
    }
}
