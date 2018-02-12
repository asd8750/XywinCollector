using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;

using CollectorCore.Repository;

namespace CollectorCore
{
    public partial class ParseConfig
    {
        public struct QueueSettings
        {
            public int MaxWorkers; // Maximum number of worker threads
            public int MaxIdleTime; // Max worker idle time (sec) before stopping the worker thread
            public int NextStartDelay; // Number of seconds to wait before starting another worker thread
            public int SlowThreads; // Number of threads allowed to run slow requests
            public bool FastFirst; // Task dequeue direction 
            public bool Throttled; // If true, check memory pressure beore initiating the next task
            public int MaxRequeueCount; // Maximum number of times a request can be requeued
            public TQueueControllerBase NextQueueController; // Reference o the next Queue for requests on this queue
        }

        public void ParseQueues(XElement xGlobal)
        {
            XElement xcnfCollector = null;
            XElement subX = null;

            //
            //  Single statement macro functions
            //
            string AttrNullNotNull(XElement xEle, string aName, string defValue) =>
                (xEle.Attribute(aName) != null ? xEle.Attribute(aName).Value : defValue);

            string GetXmlAttr(XElement xEle, string aName, string defVal) => AttrNullNotNull(xEle, aName, defVal);

            string GetDefValue(XElement xEleDef, XElement xEle, string aName, string defVal) =>
                GetXmlAttr(xEle, aName, GetXmlAttr(xEleDef, aName, defVal));

            //
            //  SETTINGS -- Parse the global queue setting information
            //
            XElement xgSetting = xGlobal.Element("settings");

            //  Global queue setting defaults
            //
            if (xgSetting?.Element("queue") != null)
            {
                XElement xQueue = xgSetting.Element("queue");
                _mc.MConfig.DefQSettings.MaxWorkers = int.Parse(GetXmlAttr(xQueue,
                    "maxThreads",
                    _mc.MConfig.DefQSettings.MaxWorkers.ToString(CultureInfo.InvariantCulture)));
                _mc.MConfig.DefQSettings.MaxIdleTime = int.Parse(GetXmlAttr(xQueue,
                    "maxIdleSeconds",
                    _mc.MConfig.DefQSettings.MaxIdleTime.ToString(CultureInfo.InvariantCulture)));
                _mc.MConfig.DefQSettings.NextStartDelay = int.Parse(GetXmlAttr(xQueue,
                    "startNewDelay",
                    _mc.MConfig.DefQSettings.NextStartDelay.ToString(CultureInfo.InvariantCulture)));
                _mc.MConfig.DefQSettings.SlowThreads = int.Parse(GetXmlAttr(xQueue,
                    "slowThreads",
                    _mc.MConfig.DefQSettings.SlowThreads.ToString(CultureInfo.InvariantCulture)));
                _mc.MConfig.DefQSettings.MaxRequeueCount = int.Parse(GetXmlAttr(xQueue,
                    "requeue",
                    _mc.MConfig.DefQSettings.MaxRequeueCount.ToString(CultureInfo.InvariantCulture)));
                _mc.MConfig.DefQSettings.FastFirst = bool.Parse(GetXmlAttr(xQueue,
                    "fastFirst",
                    _mc.MConfig.DefQSettings.FastFirst.ToString(CultureInfo.InvariantCulture)));
                _mc.MConfig.DefQSettings.IsThrottled = bool.Parse(GetXmlAttr(xQueue,
                    "throttle",
                    _mc.MConfig.DefQSettings.IsThrottled.ToString(CultureInfo.InvariantCulture)));
            }

            //
            //  =============== Q U E U E S ===============================================================================
            //

            //
            //  Create the standard work queues
            //

            //_mc.WorkQueueStandard = TQueueControllerBase.CreateQueueController(_mc,
            //    _mc.MConfig.StandardQueueName,
            //    _mc.MConfig.DefQSettings.MaxWorkers,
            //    _mc.MConfig.DefQSettings.MaxIdleTime,
            //    _mc.MConfig.DefQSettings.NextStartDelay,
            //    _mc.MConfig.DefQSettings.SlowThreads,
            //    _mc.MConfig.DefQSettings.MaxRequeueCount,
            //    "Target",
            //    _mc.MConfig.DefQSettings.Throttle,
            //    _mc.MConfig.StandardQueueNamePersist);

            //_mc.WorkQueueDefault = TQueueControllerBase.CreateQueueController(_mc,
            //    _mc.MConfig.QueueNameDefault,
            //    _mc.MConfig.DefQSettings.MaxWorkers,
            //    _mc.MConfig.DefQSettings.MaxIdleTime,
            //    _mc.MConfig.DefQSettings.NextStartDelay,
            //    _mc.MConfig.DefQSettings.SlowThreads,
            //    _mc.MConfig.DefQSettings.MaxRequeueCount,
            //    "Target",
            //    _mc.MConfig.DefQSettings.Throttle,
            //    _mc.MConfig.StandardQueueNamePersist);

            _mc.WorkQueueTarget = TQueueControllerBase.CreateQueueController(_mc,
                _mc.MConfig.StandardQueueNameTarget,
                typeof(TQueueControllerTarget).Name,
                new TQueueSettings(_mc,
                    nextQueueName: _mc.MConfig.StandardQueueNamePersist
                )
            );

            //_mc.WorkQueuePersist = TQueueControllerBase.CreateQueueController(_mc,
            //    _mc.MConfig.StandardQueueNamePersist,
            //    _mc.MConfig.DefQSettings.MaxWorkers,
            //    _mc.MConfig.DefQSettings.MaxIdleTime,
            //    _mc.MConfig.DefQSettings.NextStartDelay,
            //    _mc.MConfig.DefQSettings.SlowThreads,
            //    _mc.MConfig.DefMaxRequeue_Repository,
            //    "Persist",
            //    _mc.MConfig.DefQSettings.Throttle,
            //    _mc.MConfig.StandardQueueNameCompletion);

            _mc.WorkQueuePersist = TQueueControllerBase.CreateQueueController(_mc,
                _mc.MConfig.StandardQueueNamePersist,
                typeof(TQueueControllerPersist).Name,
                new TQueueSettings(_mc,
                    maxRequeueCount: _mc.MConfig.DefMaxRequeue_Repository,
                    nextQueueName: _mc.MConfig.StandardQueueNameCompletion
                )
            );

            //_mc.WorkQueueCompletion = TQueueControllerBase.CreateQueueController(_mc,
            //    _mc.MConfig.StandardQueueNameCompletion,
            //    _mc.MConfig.DefQueueThreads_Completion,
            //    _mc.MConfig.DefQSettings.MaxIdleTime,
            //    _mc.MConfig.DefQSettings.NextStartDelay,
            //    _mc.MConfig.DefQSettings.SlowThreads,
            //    _mc.MConfig.DefQSettings.MaxRequeueCount,
            //    "Completion",
            //    false, // Do not throttle the completion queue                 
            //    null);

            _mc.WorkQueueCompletion = TQueueControllerBase.CreateQueueController(_mc,
                _mc.MConfig.StandardQueueNameCompletion,
                typeof(TQueueControllerCompletion).Name,
                new TQueueSettings(_mc,
                    maxWorkers: _mc.MConfig.DefQueueThreads_Completion,
                    nextQueueName: null
                )
            );


            //
            //  Parse standard work queue config.
            //  If the queue already exists, the new values will override the existing values
            //
            if (xGlobal.Element("queues") != null)
            {
                Dictionary<string, TQueueControllerBase> parsedControllers =
                    (Dictionary<string, TQueueControllerBase>)
                    xGlobal.Element("queues").Elements("queue")
                        .Select
                        (
                            (sch, idx) => new
                            {
                                Name = GetXmlAttr(sch,
                                    "name",
                                    string.Format("SCH_{0:000}", idx)
                                ),
                                QCntrlr = TQueueControllerBase.CreateQueueController(
                                    mc: _mc,

                                    name: GetXmlAttr(sch,
                                        "name",
                                        string.Format("SCH_{0:000}", idx)
                                    ),

                                    controllerTypeName: GetXmlAttr(sch,
                                        "controller",
                                        "UnknownQControllerType"),

                                    workerTypeName: GetXmlAttr(sch,
                                        "worker",
                                        "UnknownWorkerType"),

                                    tqSettings: new TQueueSettings(_mc,

                                        maxWorkers:
                                        int.Parse(GetXmlAttr(sch,
                                            "maxThreads",
                                            TQueueControllerBase.GetExistingController(_mc,
                                                GetXmlAttr(sch,
                                                    "name",
                                                    string.Format("SCH_{0:000}", idx)
                                                )).Settings.MaxWorkers.ToString())),

                                        nextStartDelay:
                                        int.Parse(GetXmlAttr(sch,
                                            "nextStartDelay",
                                            TQueueControllerBase.GetExistingController(_mc,
                                                GetXmlAttr(sch,
                                                    "name",
                                                    string.Format("SCH_{0:000}", idx)
                                                )).Settings.NextStartDelay.ToString())
                                        ),
                                        maxIdleTime:
                                        int.Parse(GetXmlAttr(sch,
                                            "maxIdleTime",
                                            TQueueControllerBase.GetExistingController(_mc,
                                                GetXmlAttr(sch,
                                                    "name",
                                                    string.Format("SCH_{0:000}", idx)
                                                )).Settings.MaxIdleTime.ToString())),

                                        slowThreads:
                                        int.Parse(GetXmlAttr(sch,
                                            "slowThreads",
                                            TQueueControllerBase.GetExistingController(_mc,
                                                GetXmlAttr(sch,
                                                    "name",
                                                    string.Format("SCH_{0:000}", idx)
                                                )).Settings.SlowThreads.ToString())),

                                        maxRequeueCount:
                                        int.Parse(GetXmlAttr(sch,
                                            "requeue",
                                            TQueueControllerBase.GetExistingController(_mc,
                                                GetXmlAttr(sch,
                                                    "name",
                                                    string.Format("SCH_{0:000}", idx)
                                                )).Settings.MaxRequeueCount.ToString())),

                                        nextQueueName: GetXmlAttr(sch,
                                            "nextQueueName",
                                            TQueueControllerBase.GetExistingController(_mc,
                                                GetXmlAttr(sch,
                                                    "name",
                                                    string.Format("SCH_{0:000}", idx)
                                                )).Settings.NextQueueName),

                                        isThrottled:
                                        bool.Parse(GetXmlAttr(sch,
                                            "throttle",
                                            TQueueControllerBase.GetExistingController(_mc,
                                                GetXmlAttr(sch,
                                                    "name",
                                                    string.Format("SCH_{0:000}", idx)
                                                )).Settings.IsThrottled.ToString())
                                        )
                                    )

                                )
                            }).ToDictionary(
                            sch => sch.Name,
                            sch => sch.QCntrlr,
                            StringComparer.CurrentCultureIgnoreCase
                        );
            }

            //
            //  Make sure all referenced queues are defined
            //
            foreach (TQueueControllerBase tQc in _mc.DefinedQueueControllers.Values)
            {
                if (!(tQc is TQueueControllerCompletion))
                {
                    if (string.IsNullOrEmpty(tQc.NextTQueueName))
                        throw new ApplicationException(string.Format("No Next Step defined after Queue: {0}",
                            tQc.Name));
                    if (!_mc.DefinedQueueControllers.ContainsKey(tQc.NextTQueueName))
                        throw new ApplicationException(string.Format("Referenced queue '{0}' is not defined",
                            tQc.NextTQueueName));
                    tQc.NextStageQueue = _mc.DefinedQueueControllers[tQc.NextTQueueName];
                    // Setup the actual queue controller reference                                           
                }
            }

        }
    }

}
