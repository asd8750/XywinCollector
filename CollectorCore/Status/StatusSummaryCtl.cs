using System;
using System.Linq;
using CollectorCore.Repository;

namespace CollectorCore
{
    //public class StatusSummaryCtl
    //{
    //    static public void SaveStatusSummary (TaskContext pwu, string condition, 
    //                                        int countAttention, int countDown, int countFlap, int countItems, int countRecovering, int countUnknown, int countUp, int countDefer)
    //    {
    //        bool stNew = false;
    //        StatusSummary stsSummry = null;
    //        var stSumms = from sts in pwu.RDC.StatusSummaries
    //                      where sts.ClassName == pwu.TaskConfig.Name && sts.ConditionTest == condition
    //                      select sts;

    //        if (stSumms != null)
    //        {
    //            foreach (StatusSummary sts in stSumms)
    //            {
    //                if (stsSummry == null)
    //                {
    //                    stsSummry = sts;
    //                    break;
    //                }
    //            }
    //        }

    //        if (stsSummry == null)
    //        {
    //            stsSummry = new StatusSummary();
    //            stNew = true;
    //        }

    //        stsSummry.DateUpdated = DateTime.Now;
    //        stsSummry.ClassName = pwu.TaskConfig.Name;
    //        stsSummry.ConditionTest = condition;
    //        stsSummry.CountAttention = countAttention;
    //        stsSummry.CountDown = countDown;
    //        stsSummry.CountFlap = countFlap;
    //        stsSummry.CountItems = countItems;
    //        stsSummry.CountRecovering = countRecovering;
    //        stsSummry.CountUnknown = countUnknown;
    //        stsSummry.CountDefer = countDefer;
    //        stsSummry.CountUp = countUp;
    //        if (stNew) pwu.RDC.StatusSummaries.InsertOnSubmit(stsSummry);
    //        pwu.RDC.SubmitChanges();
    //    }

    //    public StatusSummaryCtl() { }
    //}
}
