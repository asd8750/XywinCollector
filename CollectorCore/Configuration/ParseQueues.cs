using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace CollectorCore
{

    public class RequestPath
    {
        public string Name;
        public bool IsDefaultPath = false;
        public List <KeyValuePair<string, TQueueControllerBase>> RequestSteps = new List<KeyValuePair<string, TQueueControllerBase>>();

        public RequestPath (string name, bool isDefaultPath, List<KeyValuePair<string, TQueueControllerBase>> requestSteps)
        {
            Name = name;
            IsDefaultPath = isDefaultPath;
            RequestSteps = requestSteps;
        }
    }


    public partial class ParseConfig
    {

        public void ParseQueues(XElement xGlobal)
        {
            //
            //  Single statement macro functions
            //
            int? GetXmlIntAttr(XElement xEle, string aName, int? defVal) =>
                ((xEle.Attribute(aName) != null) ? int.Parse(xEle.Attribute(aName).Value) : defVal);

            bool GetXmlBoolAttr(XElement xEle, string aName, bool defVal) =>
                ((xEle.Attribute(aName) != null) ? bool.Parse(xEle.Attribute(aName).Value) : defVal);

            string GetXmlStrAttr(XElement xEle, string aName, string defVal) =>
                ((xEle.Attribute(aName) != null) ? xEle.Attribute(aName).Value : defVal);

            //
            //  Global queue setting defaults
            //
            XElement xgSetting = xGlobal.Element("settings");
            XElement xQueue = xgSetting.Element("queue");
            _mc.MConfig.DefQCSettings = new TQueueControllerSettings(_mc, // Create the initial queuecontroller settings object
                maxWorkers: GetXmlIntAttr(xQueue,
                    "maxThreads",
                    null),
                maxIdleTime: GetXmlIntAttr(xQueue,
                    "maxIdleSeconds",
                    null),
                nextStartDelay: GetXmlIntAttr(xQueue,
                    "startNewDelay",
                    null),
                slowThreads: GetXmlIntAttr(xQueue,
                    "slowThreads",
                    null),
                maxRequeueCount: GetXmlIntAttr(xQueue,
                    "requeue",
                    null),
                fastFirst: GetXmlBoolAttr(xQueue,
                    "fastFirst",
                    false),
                isThrottled: GetXmlBoolAttr(xQueue,
                    "throttle",
                    false));

            //
            //  =============== Q U E U E S ===============================================================================
            //

            //
            //  Parse standard work queue config.
            //  If the queue already exists, the new values will override the existing values
            //

            if (xGlobal.Element("queues") != null)
            {
                _mc.DefinedQueueControllers =
                    (Dictionary<string, TQueueControllerBase>)
                    xGlobal.Element("queues").Elements("queue")
                           .Select
                           (
                               (sch, idx) => new{
                                   Name = GetXmlStrAttr(sch,
                                       "name",
                                       string.Format("SCH_{0:000}", idx)
                                   ),

                                   QCntrlr = TQueueControllerBase.CreateQueueController(
                                       mc: _mc,

                                       name: GetXmlStrAttr(sch, "name", string.Format("SCH_{0:000}", idx)),

                                       controllerTypeName: GetXmlStrAttr(sch, "controller", "UnknownQControllerType"),

                                       workerTypeName: GetXmlStrAttr(sch, "worker", "UnknownWorkerType"),

                                       nextQueueName: GetXmlStrAttr(sch, "nextQueueName", ""),

                                       tqSettings: new TQueueControllerSettings(_mc,

                                           maxWorkers: GetXmlIntAttr(sch,
                                               "maxThreads",
                                               _mc.MConfig.DefQCSettings.MaxWorkers),

                                           nextStartDelay: GetXmlIntAttr(sch,
                                               "nextStartDelay",
                                               _mc.MConfig.DefQCSettings.NextStartDelay),

                                           maxIdleTime: GetXmlIntAttr(sch,
                                               "maxIdleTime",
                                               _mc.MConfig.DefQCSettings.MaxIdleTime),

                                           slowThreads: GetXmlIntAttr(sch,
                                               "slowThreads",
                                               _mc.MConfig.DefQCSettings.SlowThreads),

                                           maxRequeueCount: GetXmlIntAttr(sch,
                                               "requeue",
                                               _mc.MConfig.DefQCSettings.MaxRequeueCount),

                                           fastFirst: GetXmlBoolAttr(sch,
                                               "fastFirst",
                                               _mc.MConfig.DefQCSettings.FastFirst),

                                           isThrottled: GetXmlBoolAttr(sch,
                                               "throttle",
                                               _mc.MConfig.DefQCSettings.IsThrottled)
                                       )
                                   )
                               }).ToDictionary(
                               sch => sch.Name,
                               sch => sch.QCntrlr,
                               StringComparer.CurrentCultureIgnoreCase
                           );
            }

            //
            //  Parse the requestPath XML that define the queue path requests will follow
            //

            if (xGlobal.Element("queues") != null)
            {
                _mc.DefinedRequestPath =
                    (Dictionary<string, RequestPath>)
                    xGlobal.Element("queues").Elements("requestPath")
                           .Select
                           (
                               (rqp, idx) => new{
                                   Name = GetXmlStrAttr(rqp, "name", string.Format("RQSTP_{0:000}", idx)),

                                   DefaultPath = GetXmlBoolAttr(rqp, "defaultPath", (idx == 0)),

                                   Steps = (List<string>) rqp.Elements("step").Select(
                                       (stp) => GetXmlStrAttr(stp, "step", "UnknownStep").ToList())
                               }
                           ).ToDictionary(k => k.Name,
                               k => new RequestPath( k.Name, k.DefaultPath, k.Steps.Select((st) =>
                                                       {
                                                       TQueueControllerBase _tqcb_ = null;
                                                       _mc.DefinedQueueControllers.TryGetValue(st, out _tqcb_);
                                                       if (_tqcb_ == null)
                                                           _mc.AddErrorMsg(string.Format("Unknown TQueueController [{0}] in RequestPath [{1}]", st, k.Name));
                                                       return new KeyValuePair<string, TQueueControllerBase>(st, _tqcb_);
                                                       }
                               ).ToList()));
            }

            //
            //  Make sure all referenced queues are defined
            //
            //foreach (TQueueControllerBase tQc in _mc.DefinedQueueControllers.Values)
            //{
            //    if (!(tQc is TQueueControllerCompletion))
            //    {
            //        if (string.IsNullOrEmpty(tQc.NextTQueueName))
            //            throw new ApplicationException(string.Format("No Next Step defined after Queue: {0}",
            //                tQc.Name));
            //        if (!_mc.DefinedQueueControllers.ContainsKey(tQc.NextTQueueName))
            //            throw new ApplicationException(string.Format("Referenced queue '{0}' is not defined",
            //                tQc.NextTQueueName));
            //        tQc.NextStageQueue = _mc.DefinedQueueControllers[tQc.NextTQueueName];
            //        // Setup the actual queue controller reference                                           
            //    }
            //}

        }
    }

}
