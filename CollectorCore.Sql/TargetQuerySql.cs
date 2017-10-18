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
       

        //public override string TableDefTypeName
        //{
        //    get { return "TableDefSql"; }
        //}

        //  Methods
        //
        public override void SubmitQuery(TaskUnit tuBase, TargetBase trgt, DateTime captureTime, List<DvrGroupRow> trgtGrpRows)
        {
            //  TODO: Add any special collections to the source text substitution collection

            base.SubmitQuery(tuBase, trgt, captureTime, trgtGrpRows);
        }
        

        //
        //  Constructors
        //
        public TargetQuerySql(MonitorControl mc, ConfigQuery cnfQry) : base(mc, cnfQry)
        { }

        public TargetQuerySql() : base() { }
    }
}
