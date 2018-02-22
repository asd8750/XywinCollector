using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace CollectorCore
{

    public partial class ParseConfig
    {

        public void ParseQueues(XElement xGlobal)
        {
            //
            //  Single statement macro functions
            //
            int GetXmlIntAttr(XElement xEle, string aName, int? defVal = null) =>
                ((xEle.Attribute(aName) != null) ? int.Parse(xEle.Attribute(aName).Value) : (int) defVal);

            bool GetXmlBoolAttr(XElement xEle, string aName, bool? defVal = null) =>
                ((xEle.Attribute(aName) != null) ? bool.Parse(xEle.Attribute(aName).Value) : (bool) defVal);

            string GetXmlStrAttr(XElement xEle, string aName, string defVal = null) =>
                ((xEle.Attribute(aName) != null) ? xEle.Attribute(aName).Value : (string) defVal);

            //
            //  Global queue setting defaults
            //
            XElement xgSetting = xGlobal.Element("settings");
            XElement xQueue = xgSetting.Element("queue");
            _mc.MConfig.DefQCSettings = new TQueueControllerSettings(xQueue);

            //
            //  =============== Q U E U E S ===============================================================================
            //

            //
            //  Parse standard work queue config.
            //  If the queue already exists, the new values will override the existing values
            //

            Dictionary<string, TQueueControllerSettings> tqSettingList = new Dictionary<string, TQueueControllerSettings>();

            if (xGlobal.Element("queues") != null)
            {
                tqSettingList =
                    (Dictionary<string, TQueueControllerSettings>)
                    xGlobal.Element("queues").Elements("setting")
                           .Select
                           (
                               (qset, sidx) => new{
                                   Name = GetXmlStrAttr(qset,
                                       "name",
                                       string.Format("QSET_{0:000}", sidx)
                                   ),

                                   QSettings = new TQueueControllerSettings(
                                       xQueue: qset,
                                       defOpts: _mc.MConfig.DefQCSettings
                                   )
                               }).ToDictionary(
                               sch => sch.Name,
                               sch => sch.QSettings,
                               StringComparer.CurrentCultureIgnoreCase
                           );
            }


            //
            //  Parse the requestPath XML that define the queue path requests will follow
            //
            if (xGlobal.Element("queues") != null)
            {
                Dictionary<string, TQueueRequestPath> tqPaths =
                    (Dictionary<string, TQueueRequestPath>)
                    xGlobal.Element("queues").Elements("requestPath")
                           .Select
                           (
                               (rqp, ridx) => new{
                                   Name = GetXmlStrAttr(rqp, "name", string.Format("RQSTP_{0:000}", ridx)),

                                   DefaultPath = GetXmlBoolAttr(rqp, "defaultPath", (ridx == 0)),

                                   Steps = (List<TQueueControllerBase>) rqp.Elements("step").Select(
                                       (stp, sidx) =>
                                           {
                                           TQueueControllerBase _tqcb_ = TQueueControllerBase.CreateQueueController(
                                               mc: _mc,
                                               name: GetXmlStrAttr(stp, "name", string.Format("SCH_{0:000}", sidx)),
                                               controllerTypeName: GetXmlStrAttr(stp, "controller", "UnknownQControllerType"),
                                               workerTypeName: GetXmlStrAttr(stp, "worker", "UnknownWorkerType"),
                                               tqSettings: new TQueueControllerSettings(
                                                   xQueue: stp,
                                                   defOpts: ((GetXmlStrAttr(stp, "setting") != null) && (tqSettingList.ContainsKey(GetXmlStrAttr(stp, "setting"))))
                                                        ? tqSettingList[GetXmlStrAttr(stp, "setting")] 
                                                        : _mc.MConfig.DefQCSettings
                                               )
                                           );

                                           return _tqcb_;
                                           }
                                   ).ToList()
                               }

                           ).ToDictionary(k => k.Name,
                               k => new TQueueRequestPath(
                                   k.Name,
                                   k.Steps));
            }

        }

    }


    public class TQueueControllerSettings
    {
        public int MaxWorkers { get; private set; } // Maximum number of worker threads
        public int MaxIdleTime { get; private set; } // Max worker idle time (sec) before stopping the worker thread
        public int NextStartDelay { get; private set; } // Number of seconds to wait before starting another worker thread
        public int SlowThreads { get; private set; } // Number of threads allowed to run slow requests
        public bool FastFirst { get; private set; } // Task dequeue direction 
        public bool IsThrottled { get; private set; } // If true, check memory pressure beore initiating the next task
        public int MaxRequeueCount { get; private set; } // Maximum number of times a request can be requeued

        //
        //  Single statement macro functions
        //
        int GetXmlIntAttr(XElement xEle, string aName, int? defVal = null) =>
            ((xEle.Attribute(aName) != null) ? int.Parse(xEle.Attribute(aName).Value) : (int)defVal);

        bool GetXmlBoolAttr(XElement xEle, string aName, bool? defVal = null) =>
            ((xEle.Attribute(aName) != null) ? bool.Parse(xEle.Attribute(aName).Value) : (bool)defVal);

        //  Constructor
        //
        public TQueueControllerSettings(XElement xQueue,
                                        TQueueControllerSettings defOpts = null,
                                        bool? isThrottled = null, bool? fastFirst = null,
                                        int? maxWorkers = null, int? maxIdleTime = null,
                                        int? nextStartDelay = null, int? slowThreads = null,
                                        int? maxRequeueCount = null)
        {
            FastFirst = GetXmlBoolAttr(xQueue, "fastFirst", fastFirst ?? (defOpts?.FastFirst ?? false));
            IsThrottled = GetXmlBoolAttr(xQueue, "throttle", isThrottled ?? (defOpts?.IsThrottled ?? false));

            MaxWorkers = GetXmlIntAttr(xQueue,
                "maxThreads",
                (maxWorkers != null) ? ((maxWorkers < 1) ? 1 : (int)maxWorkers) : (defOpts?.MaxWorkers ?? 1));
            MaxIdleTime = GetXmlIntAttr(xQueue,
                "maxIdleSeconds",
                (maxIdleTime != null) ? ((maxIdleTime < 1) ? 1 : (int)maxIdleTime) : (defOpts?.MaxIdleTime ?? 5));
            NextStartDelay = GetXmlIntAttr(xQueue,
                "nextStartDelay",
                (nextStartDelay != null) ? ((nextStartDelay < 1) ? 1 : (int)nextStartDelay) : (defOpts?.NextStartDelay ?? 5));
            SlowThreads = GetXmlIntAttr(xQueue,
                "slowThreads",
                (slowThreads != null) ? ((slowThreads < 1) ? 1 : (int)slowThreads) : (defOpts?.SlowThreads ?? 0));
            MaxRequeueCount = GetXmlIntAttr(xQueue,
                "requeue",
                (maxRequeueCount != null) ? ((maxRequeueCount < 1) ? 1 : (int)maxRequeueCount) : (defOpts?.MaxRequeueCount ?? 0));
        }
    }


}
