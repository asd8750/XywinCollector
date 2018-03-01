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
            //int GetXmlIntAttr(XElement xEle, string aName, int? defVal = null) =>
            //    ((xEle.Attribute(aName) != null) ? int.Parse(xEle.Attribute(aName).Value) : (int) defVal);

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

            //Dictionary<string, TQueueControllerSettings> tqSettingList = new Dictionary<string, TQueueControllerSettings>(StringComparer.CurrentCultureIgnoreCase);
            if (xGlobal.Element("queues") != null)
            {
                _mc.DefQueueSettingLists =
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
                // Dictionary<string, TaskRequestPath> tqPaths =
                _mc.DefinedRequestPaths =
                    (Dictionary<string, TaskRequestPath>)
                    xGlobal.Element("queues").Elements("requestPath")
                           .Select
                           (
                               (rqp, ridx) => new{
                                   Name = GetXmlStrAttr(rqp, "name", string.Format("RQSTP_{0:000}", ridx)),

                                   DefaultPath = GetXmlBoolAttr(rqp, "defaultPath", (ridx == 0)),

                                   DefOrder = ridx, // Definition order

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
                                                   defOpts: ((GetXmlStrAttr(stp, "setting") != null) &&
                                                             (_mc.DefQueueSettingLists.ContainsKey(GetXmlStrAttr(stp, "setting"))))
                                                       ? _mc.DefQueueSettingLists[GetXmlStrAttr(stp, "setting")]
                                                       : _mc.MConfig.DefQCSettings
                                               )
                                           );

                                           return _tqcb_;
                                           }
                                   ).ToList()
                               }
                           ).ToDictionary(
                               k => k.Name,
                               k =>
                                   {
                                   // Add a completion queue as the last step for every TaskRequestPath
                                   //
                                   List<TQueueControllerBase> _tqList_ = k.Steps;
                                   _tqList_.Add(TQueueControllerBase.CreateQueueController(
                                       mc: _mc,
                                       name: string.Format("{0}_Cmpl", k.Name),
                                       controllerTypeName: "FIFO",
                                       workerTypeName: "Completion",
                                       tqSettings: (_mc.DefQueueSettingLists.ContainsKey("Completion"))
                                           ? _mc.DefQueueSettingLists["Completion"]
                                           : _mc.MConfig.DefQCSettings));
                                   return new TaskRequestPath(k.Name, k.DefaultPath, k.DefOrder, _tqList_);
                                   }
                           );

                _mc.DefaultRequestPath = _mc.DefinedRequestPaths
                                            .Where(rp => (rp.Value.IsDefaultPath && (rp.Value.PathControllers.Count > 0)))
                                            .OrderByDescending(rp => rp.Value.DefOrder)
                                            .FirstOrDefault().Value;

                if (_mc.DefaultRequestPath == null)
                    _mc.DefaultRequestPath = _mc.DefinedRequestPaths
                                                .Where(rp => (rp.Value.IsDefaultPath && (rp.Value.PathControllers.Count > 0)))
                                                .OrderBy(rp => rp.Value.DefOrder)
                                                .FirstOrDefault().Value;
            }

        }

    }


    /// <summary>
    /// The TQueueControllerSettings object holds the settings that control
    /// </summary>
    public class TQueueControllerSettings
    {
        private int _maxWorkers = 1;    // The private property initialization values can be changed here if you need a different ones.
        private int _maxIdleTime = 1;
        private int _nextStartDelay = 1;
        private int _slowThreads = 0;
        private int _maxRequeueCount = 0;

        private bool _fastFirst = false;
        private bool _isThrottled = false;


        //  Setting properties.  Some have limit checks to prevent out-of-bound entries from being applied.
        //
        public int MaxWorkers { get => _maxWorkers; private set => _maxWorkers = (value < 1) ? 1 : value; } // Maximum number of worker threads
        public int MaxIdleTime { get => _maxIdleTime; private set => _maxIdleTime = (value < 1) ? 1 : value; } // Max worker idle time (sec) before stopping the worker thread
        public int NextStartDelay { get => _nextStartDelay; private set => _nextStartDelay = (value < 1) ? 1 : value; } // Number of seconds to wait before starting another worker thread
        public int SlowThreads { get => _slowThreads; private set => _slowThreads = (value < 0) ? 0 : value; } // Number of threads allowed to run slow requests
        public int MaxRequeueCount { get => _maxRequeueCount; private set => _maxRequeueCount = (value < 0) ? 0 : value; } // Maximum number of times a request can be requeued

        public bool FastFirst { get => _fastFirst; private set => _fastFirst = value; } // Task dequeue direction 
        public bool IsThrottled { get => _isThrottled; private set => _isThrottled = value; } // If true, check memory pressure beore initiating the next task

        //
        //  Single statement macro functions
        //
        int? GetXmlIntAttr(XElement xEle, string aName, int? defVal = null) =>
            ((xEle.Attribute(aName) != null) ? int.Parse(xEle.Attribute(aName).Value) : (int?)defVal);

        bool? GetXmlBoolAttr(XElement xEle, string aName, bool? defVal = null) =>
            ((xEle.Attribute(aName) != null) ? bool.Parse(xEle.Attribute(aName).Value) : (bool?)defVal);

        //  Constructor
        //
        public TQueueControllerSettings(XElement xQueue,
                                        TQueueControllerSettings defOpts = null,
                                        bool? isThrottled = null, bool? fastFirst = null,
                                        int? maxWorkers = null, int? maxIdleTime = null,
                                        int? nextStartDelay = null, int? slowThreads = null,
                                        int? maxRequeueCount = null)
        {
            //  Initial setting values:
            //  1) Parse the provided XElement for the attribute names cooresponding to the setting names
            //  2) If no attribute found, refer to values in the supplied "defOpts" TQueueControllerSettings object
            //  3) Finally, if "defOpts" was not supplied, use the hardcoded default instantiation value.
            //

            //FastFirst = GetXmlBoolAttr(xQueue, "fastFirst", (defOpts?.FastFirst ?? false));
            //IsThrottled = GetXmlBoolAttr(xQueue, "throttle", (defOpts?.IsThrottled ?? false));

            //MaxWorkers = GetXmlIntAttr(xQueue, "maxThreads", (defOpts?.MaxWorkers ?? 1));
            //MaxIdleTime = GetXmlIntAttr(xQueue, "maxIdleSeconds", (defOpts?.MaxIdleTime ?? 1));
            //NextStartDelay = GetXmlIntAttr(xQueue, "nextStartDelay", (defOpts?.NextStartDelay ?? 1));
            //SlowThreads = GetXmlIntAttr(xQueue, "slowThreads", (defOpts?.SlowThreads ?? 0));
            //MaxRequeueCount = GetXmlIntAttr(xQueue, "requeue", (defOpts?.MaxRequeueCount ?? 0));


            FastFirst = GetXmlBoolAttr(xQueue, "fastFirst") ?? defOpts?.FastFirst ?? FastFirst;
            IsThrottled = GetXmlBoolAttr(xQueue, "throttle") ?? defOpts?.IsThrottled ?? IsThrottled;

            MaxWorkers = GetXmlIntAttr(xQueue, "maxWorkers") ?? defOpts?.MaxWorkers ?? MaxWorkers;
            MaxIdleTime = GetXmlIntAttr(xQueue, "maxIdleSeconds") ?? defOpts?.MaxIdleTime ?? MaxIdleTime;
            MaxRequeueCount = GetXmlIntAttr(xQueue, "requeue") ?? defOpts?.MaxRequeueCount ?? MaxRequeueCount;
            NextStartDelay = GetXmlIntAttr(xQueue, "nextStartDelay") ?? defOpts?.NextStartDelay ?? NextStartDelay;
            SlowThreads = GetXmlIntAttr(xQueue, "slowThreads") ?? defOpts?.SlowThreads ?? SlowThreads;
        }
    }


}
