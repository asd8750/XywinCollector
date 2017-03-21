using System;
using System.Linq;
using CollectorCore.Repository;

namespace CollectorCore
{
    //public class CurrentAlerts
    //{
    //    public static void CreateAlertCurrent(TaskContext pwu, string className, DateTime timeNow, int sourceID1, int sourceID2, int alertType, int status, string condition, string message, string Content)
    //    {
    //        AlertsCurrent newAlert = new AlertsCurrent();
    //        newAlert.Class = className;
    //        newAlert.DateCreated = timeNow;
    //        newAlert.sourceID1 = sourceID1;
    //        newAlert.sourceID2 = sourceID2;
    //        newAlert.AlertType = alertType;
    //        newAlert.Status = status;
    //        newAlert.Condition = condition;
    //        newAlert.Message = message;
    //        newAlert.ObjectContent = Content;
    //        pwu.RDC.AlertsCurrents.InsertOnSubmit(newAlert);
    //        pwu.RDC.SubmitChanges();
    //    }


    //    public static void RemoveAlertCurrent(TaskContext pwu, string className, DateTime timeNow, int sourceID1 = 0, int sourceID2 = 0, int alertType = 0)
    //    {
    //        var delAlerts = from alt in pwu.RDC.AlertsCurrents
    //                        where (alt.Class == className) && (alt.DateCreated == timeNow) &&
    //                                ((alertType == 0) || (alt.AlertType == alertType)) &&
    //                                ((sourceID1 == 0) || (alt.sourceID1 == sourceID1)) && ((sourceID2 == 0) || (alt.sourceID2 == sourceID2))
    //                        select alt;

    //        foreach (AlertsCurrent alt in delAlerts)
    //            pwu.RDC.AlertsCurrents.DeleteOnSubmit(alt);

    //        pwu.RDC.SubmitChanges();
    //    }


    //    public static void CreateAlertPersistent(TaskContext pwu, string className, DateTime timeNow, int sourceID1, int sourceID2, int alertType, int status, string condition, string message, string Content)
    //    {
    //        AlertsPersistent newAlert = new AlertsPersistent();
    //        newAlert.Class = className;
    //        newAlert.DateCreated = timeNow;
    //        newAlert.sourceID1 = sourceID1;
    //        newAlert.sourceID2 = sourceID2;
    //        newAlert.AlertType = alertType;
    //        newAlert.Status = status;
    //        newAlert.Condition = condition;
    //        newAlert.Message = message;
    //        newAlert.ObjectContent = Content;
    //        pwu.RDC.AlertsPersistents.InsertOnSubmit(newAlert);
    //        pwu.RDC.SubmitChanges();
    //    }

    //    public CurrentAlerts() { }
    //}
}
