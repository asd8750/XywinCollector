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
            int? GetXmlIntAttr(XElement xEle, string aName, int? defVal = null) =>
                ((xEle.Attribute(aName) != null) ? int.Parse(xEle.Attribute(aName).Value) : defVal);

            bool GetXmlBoolAttr(XElement xEle, string aName, bool? defVal = null) =>
                ((xEle.Attribute(aName) != null) ? bool.Parse(xEle.Attribute(aName).Value) : (bool) defVal);

            string GetXmlStrAttr(XElement xEle, string aName, string defVal = null) =>
                ((xEle.Attribute(aName) != null) ? xEle.Attribute(aName).Value : defVal);

            //
            //  Global queue setting defaults
            //
            XElement xgSetting = xGlobal.Element("settings");
            XElement xQueue = xgSetting.Element("queue");
            _mc.MConfig.DefQCSettings = new TQueueControllerSettings(_mc, // Create the initial queuecontroller settings object
                maxWorkers: GetXmlIntAttr(xQueue, "maxThreads", 1),
                maxIdleTime: GetXmlIntAttr(xQueue, "maxIdleSeconds", 5),
                nextStartDelay: GetXmlIntAttr(xQueue, "startNewDelay", 5),
                slowThreads: GetXmlIntAttr(xQueue, "slowThreads", 0),
                maxRequeueCount: GetXmlIntAttr(xQueue, "requeue", 0),
                fastFirst: GetXmlBoolAttr(xQueue, "fastFirst", false),
                isThrottled: GetXmlBoolAttr(xQueue, "throttle", false)
            );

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

                                       tqSettings: new TQueueControllerSettings(_mc,
                                           maxWorkers: GetXmlIntAttr(sch, "maxThreads"),
                                           nextStartDelay: GetXmlIntAttr(sch, "nextStartDelay"),
                                           maxIdleTime: GetXmlIntAttr(sch, "maxIdleTime"),
                                           slowThreads: GetXmlIntAttr(sch, "slowThreads"),
                                           maxRequeueCount: GetXmlIntAttr(sch, "requeue"),
                                           fastFirst: GetXmlBoolAttr(sch, "fastFirst"),
                                           isThrottled: GetXmlBoolAttr(sch, "throttle"),
                                           defOpts: _mc.MConfig.DefQCSettings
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
                               (rqp, ridx) => new{
                                   Name = GetXmlStrAttr(rqp, "name", string.Format("RQSTP_{0:000}", ridx)),

                                   DefaultPath = GetXmlBoolAttr(rqp, "defaultPath", (ridx == 0)),

                                   Steps = (List<string>) rqp.Elements("step").Select(
                                       (stp) => GetXmlStrAttr(stp, "step", "UnknownStep").ToList())
                               }
                           ).ToDictionary(k => k.Name,
                               k => new RequestPath(k.Name,
                                   k.DefaultPath,
                                   k.Steps.Select((stp, sidx) =>
                                                      {
                                                      TQueueControllerBase _tqcb_ = null;
                                                      _mc.DefinedQueueControllers.TryGetValue(stp, out _tqcb_);
                                                      if (_tqcb_ == null)
                                                          _mc.AddErrorMsg(string.Format("Unknown TQueueController [{0}] in RequestPath [{1}]", stp, k.Name));
                                                      return new KeyValuePair<string, TQueueControllerBase>(stp, _tqcb_);
                                                      }
                                   ).ToList()));
            }

        }
    }

}
