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
        //public struct QueueSettings
        //{
        //    public int MaxWorkers; // Maximum number of worker threads
        //    public int MaxIdleTime; // Max worker idle time (sec) before stopping the worker thread
        //    public int NextStartDelay; // Number of seconds to wait before starting another worker thread
        //    public int SlowThreads; // Number of threads allowed to run slow requests
        //    public bool FastFirst; // Task dequeue direction 
        //    public bool Throttled; // If true, check memory pressure beore initiating the next task
        //    public int MaxRequeueCount; // Maximum number of times a request can be requeued
        //    public TQueueControllerBase NextQueueController; // Reference o the next Queue for requests on this queue
        //}

        public void ParseConfigXML(string xmlPath, string defaultPath)
        {
            XElement xcnfCollector = null;
            XElement subX = null;

            //
            //  Load the XML configuration file loaded
            //
            xcnfCollector = XmlHelpers.LoadXElementFromFile(xmlPath);
            string fileName = (new FileInfo(xmlPath)).Name;

            if (xcnfCollector == null)
            {
                throw new ApplicationException("No XML statements found in the configuration file");
            }

            //
            //  Single statement macro functions
            //
            string AttrNullNotNull(XElement xEle, string aName, string defValue) => (xEle.Attribute(aName) != null ? xEle.Attribute(aName).Value : defValue);

            string GetXmlAttr(XElement xEle, string aName, string defVal) => AttrNullNotNull(xEle, aName, defVal);

            string GetDefValue(XElement xEleDef, XElement xEle, string aName, string defVal) => GetXmlAttr(xEle, aName, GetXmlAttr(xEleDef, aName, defVal));

            //
            //  =============== G L O B A L   S E T T I N G S ===============================================================================
            //

            //  Parse the global options and lists
            //
            XElement xGlobal;
            if ((xGlobal = xcnfCollector.Element("global")) != null)
            {
                //
                //  Parse configuration identification
                //
                if (xGlobal.Element("identification") != null)
                {
                    XElement xIdent = xGlobal.Element("identification");
                    _mc.MConfig.Name = GetXmlAttr(xIdent, "name", fileName);

                    _mc.Site = GetXmlAttr(xIdent, "site", _mc.Site);

                    _mc.MConfig.Description = GetXmlAttr(xIdent, "description", "unknown");

                    // Parse IP address of the SMTP email forwarding server
                    _mc.MConfig.SmtpIPAddress = GetXmlAttr(xIdent, "smtpForwarder", string.Empty);

                    // Parse the email address of the administrator
                    _mc.MConfig.AdminEmailAddress = GetXmlAttr(xIdent, "adminEmail", string.Empty);
                }

                //
                //  Parse email configuration
                //
                // Parse IP address of the SMTP email forwarding server
                if (xGlobal.Element("email") != null)
                {
                    XElement xEmail = xGlobal.Element("email");
                    _mc.MConfig.AdminEmailAddress = GetXmlAttr(xEmail, "smtpServer", string.Empty);
                    // Parse the email address of the administrator
                    _mc.MConfig.AdminEmailAddress = GetXmlAttr(xEmail, "adminAddress", string.Empty);
                }


                //
                //  =============== P R O V I D E R S ===============================================================================
                //
                //  Load "provider" assemblies.  Provider assemblies implement the programatic classes and methods to access 
                //  information that needs to be gathered by the data collector.  The SQL provider implements access to data 
                //  residing in a SQL Server instance/database.  The WMI provider implements methods to access Windows WMI data.  etc...
                //
                if (xGlobal.Element("providers") != null)
                {
                    _mc.DefinedProviders =
                        xGlobal.Element("providers")
                               .Elements("provider")
                               .Where(mdl => bool.Parse(GetXmlAttr(mdl, "enabled", "true")))
                               .Select((mdl, idx) => new{
                                   Name = GetXmlAttr(mdl,
                                       "name",
                                       Path.GetFileNameWithoutExtension(GetXmlAttr(mdl,
                                           "path",
                                           string.Format("Module-{0}", idx)))),
                                   Path = GetXmlAttr(mdl, "path", ""),
                                   ProviderName = GetXmlAttr(mdl, "providerName", ""),
                                   Enabled = bool.Parse(GetXmlAttr(mdl, "enabled", "true"))
                               }).ToDictionary(
                                   mdln => mdln.Name,
                                   mdcnf => new ConfigModule(){
                                       Name = mdcnf.Name,
                                       Path = mdcnf.Path,
                                       Enabled = mdcnf.Enabled,
                                       ProviderName = mdcnf.ProviderName,
                                       ModAssembly = Assembly.LoadFile(string.Format(@"{0}\{1}", defaultPath, mdcnf.Path))
                                   },
                                   StringComparer.CurrentCultureIgnoreCase);
                }
                else
                    throw new Exception("No <module> entries found in config file");

                //  Add the currently executing module
                //
                _mc.DefinedProviders.Add("[current]",
                    new ConfigModule(){
                        Enabled = true,
                        ModAssembly = Assembly.GetExecutingAssembly(),
                        Name = "[Current]",
                        ProviderName = ""
                    });

                //  Get the list of distinct provider names
                //
                _mc.DefinedProviderNames = _mc.DefinedProviders.Values.Where(
                                                  cfgMod => (!string.IsNullOrEmpty(cfgMod.ProviderName))).Select(cnfMod => cnfMod.ProviderName)
                                              .Distinct(StringComparer.CurrentCultureIgnoreCase)
                                              .ToDictionary(pn => pn, pn => pn, StringComparer.CurrentCultureIgnoreCase);


                //
                //  Find all derived monitoring classes in the loaded assemblies
                //
                _mc.ModMgr = new ModuleManager(_mc,
                    new List<string>{
                        "TargetBase",
                        "TableDef",
                        "TargetQueryBase",
                        "RepDbControlBase",
                        "PatternDirective",
                        "TQueueControllerBase",
                        "TQueueWorkerBase",
                        "TQueueBase"
                    }); // Initialize the loaded module manager


                //  Prepare the list of all pattern template directives and types
                //
                foreach (DerivedClassInfo drvCls in _mc.DefinedDerivedClasses["PatternDirective"].Values)
                {
                    var DirAttrib =
                        (DirectiveAttribute)
                        drvCls.ClassType.GetCustomAttributes(typeof(DirectiveAttribute), false).FirstOrDefault();
                    if (DirAttrib != null)
                        _mc.DefinedPatternDirectives.Add(DirAttrib.Name, drvCls.ClassType);
                }


                //
                //  Parse the repository location information and open the repository
                //
                if (xGlobal.Element("repository") != null)
                {
                    XElement xRepo = xGlobal.Element("repository");
                    _mc.MConfig.RepoSettings.ProviderName = GetXmlAttr(xRepo, "providerName", "NotSet");
                    _mc.MConfig.RepoSettings.InstanceName = GetXmlAttr(xRepo, "server", "NotSet");
                    _mc.MConfig.RepoSettings.DatabaseName = GetXmlAttr(xRepo, "database", "NotSet");
                }
                else
                {
                    throw new ApplicationException("No repository specified");
                }

                //
                //  Prepare the Repository database connections
                //
                RepCache.Setup(_mc);

                _mc.MCDbConn = RepDbControlBase.CreateRepDbControl(_mc, _mc.MConfig.RepoSettings.ProviderName);
                _mc.MCDbConn.Open(_mc.RepoConnectionString); // Repository SQLConnection for use by the mainline task

                //  Initialize the module manager
                //
                _mc.ModMgr.DiscoverNewDerivedClasses();

                //
                //  Initial cache loading
                //
                //TargetBase.PreloadTargetTypeCodes();  // Get all known Target types to date
                //RepCache.LoadInventoryTargets();    // Load the list of inventory targets

                //
                //  SETTINGS -- Parse the global config setting information
                //
                XElement xgSetting = xGlobal.Element("settings");
                if (xgSetting != null)
                {
                    ParseQueues(xGlobal);
                    //  Global queue setting defaults
                    //
                    //if (xgSetting.Element("queue") != null)
                    //{
                    //    XElement xQueue = xgSetting.Element("queue");
                    //    _mc.MConfig.DefQSettings.MaxWorkers = int.Parse(GetXmlAttr(xQueue,
                    //        "maxThreads",
                    //        _mc.MConfig.DefQSettings.MaxWorkers.ToString(CultureInfo.InvariantCulture)));
                    //    _mc.MConfig.DefQSettings.MaxIdleTime = int.Parse(GetXmlAttr(xQueue,
                    //        "maxIdleSeconds",
                    //        _mc.MConfig.DefQSettings.MaxIdleTime.ToString(CultureInfo.InvariantCulture)));
                    //    _mc.MConfig.DefQSettings.NextStartDelay = int.Parse(GetXmlAttr(xQueue,
                    //        "startNewDelay",
                    //        _mc.MConfig.DefQSettings.NextStartDelay.ToString(CultureInfo.InvariantCulture)));
                    //    _mc.MConfig.DefQSettings.SlowThreads = int.Parse(GetXmlAttr(xQueue,
                    //        "slowThreads",
                    //        _mc.MConfig.DefQSettings.SlowThreads.ToString(CultureInfo.InvariantCulture)));
                    //    _mc.MConfig.DefQSettings.MaxRequeueCount = int.Parse(GetXmlAttr(xQueue,
                    //        "requeue",
                    //        _mc.MConfig.DefQSettings.MaxRequeueCount.ToString(CultureInfo.InvariantCulture)));
                    //    _mc.MConfig.DefQSettings.FastFirst = bool.Parse(GetXmlAttr(xQueue,
                    //        "fastFirst",
                    //        _mc.MConfig.DefQSettings.FastFirst.ToString(CultureInfo.InvariantCulture)));
                    //    _mc.MConfig.DefQSettings.IsThrottled = bool.Parse(GetXmlAttr(xQueue,
                    //        "throttle",
                    //        _mc.MConfig.DefQSettings.IsThrottled.ToString(CultureInfo.InvariantCulture)));
                    //}

                    //  System resource limits 
                    //
                    if (xgSetting.Element("resources") != null)
                    {
                        XElement xResrc = xgSetting.Element("resources");
                        _mc.MConfig.MaxMemoryLimitMB = int.Parse(GetXmlAttr(xResrc,
                            "maxMemoryMB",
                            _mc.MConfig.MaxMemoryLimitMB.ToString(CultureInfo.InvariantCulture)));
                    }

                    //  Target open/close defaults
                    //
                    if (xgSetting.Element("target") != null)
                    {
                        XElement xTrgt = xgSetting.Element("target");
                        _mc.MConfig.MaxOpenAttempts = int.Parse(GetXmlAttr(xTrgt,
                            "maxOpenAttempts",
                            _mc.MConfig.MaxOpenAttempts.ToString(CultureInfo.InvariantCulture)));
                    }

                    //  Location of standard query configurations
                    //
                    if (xgSetting.Element("stdQueries") != null)
                    {
                        XElement xStdQry = xgSetting.Element("stdQueries");
                        _mc.MConfig.PathStandardQueries = GetXmlAttr(xStdQry,
                            "path",
                            "");
                    }

                    //  Default query provider
                    //
                    if (xgSetting.Element("provider") != null)
                    {
                        XElement xProvdr = xgSetting.Element("provider");
                        _mc.MConfig.DefProviderName = GetXmlAttr(xProvdr,
                            "name",
                            _mc.MConfig.RepoSettings.ProviderName);
                    }

                    //  Work / task scheduler configuration
                    //
                    if (xgSetting.Element("scheduler") != null)
                    {
                        XElement xSched = xgSetting.Element("scheduler");
                        _mc.MConfig.MaxSchedulerThreads = int.Parse(GetXmlAttr(xSched,
                            "maxSchedulerThreads",
                            _mc.MConfig.MaxSchedulerThreads.ToString(CultureInfo.InvariantCulture)));

                        _mc.MConfig.MaxSchedulerThreads = int.Parse(GetXmlAttr(xSched,
                            "timerDelay",
                            _mc.MConfig.TimerDelay.ToString(CultureInfo.InvariantCulture)));

                        _mc.MConfig.MaxSchedulerThreads = int.Parse(GetXmlAttr(xSched,
                            "timerRepeat",
                            _mc.MConfig.TimerRepeat.ToString(CultureInfo.InvariantCulture)));
                    }
                }


                //
                //  =============== P H A S E L I S T S ===============================================================================
                //

                //  Parse standard phase lists
                //
                if (xGlobal.Element("phaseLists") != null)
                {
                    _mc.DefinedPhaseLists = xGlobal.Element("phaseLists").Elements("phaseList")
                                                   .Select
                                                   (
                                                       pl => new{
                                                           Name = GetXmlAttr(pl, "name", "missing"),
                                                           Phases = pl.Elements("phase").Select
                                                           (
                                                               phz1 =>
                                                                   (TaskPhase)
                                                                   Enum.Parse(typeof(TaskPhase), GetXmlAttr(phz1, "name", "NoPhase"), true)
                                                           ).ToList()
                                                       }).ToDictionary(
                                                       pls => pls.Name,
                                                       pls => pls.Phases,
                                                       StringComparer.CurrentCultureIgnoreCase);
                }


                ////
                ////  =============== Q U E U E S ===============================================================================
                ////

                ////
                ////  Create the standard work queues
                ////

                ////_mc.WorkQueueStandard = TQueueControllerBase.CreateQueueController(_mc,
                ////    _mc.MConfig.StandardQueueName,
                ////    _mc.MConfig.DefQSettings.MaxWorkers,
                ////    _mc.MConfig.DefQSettings.MaxIdleTime,
                ////    _mc.MConfig.DefQSettings.NextStartDelay,
                ////    _mc.MConfig.DefQSettings.SlowThreads,
                ////    _mc.MConfig.DefQSettings.MaxRequeueCount,
                ////    "Target",
                ////    _mc.MConfig.DefQSettings.Throttle,
                ////    _mc.MConfig.StandardQueueNamePersist);

                ////_mc.WorkQueueDefault = TQueueControllerBase.CreateQueueController(_mc,
                ////    _mc.MConfig.QueueNameDefault,
                ////    _mc.MConfig.DefQSettings.MaxWorkers,
                ////    _mc.MConfig.DefQSettings.MaxIdleTime,
                ////    _mc.MConfig.DefQSettings.NextStartDelay,
                ////    _mc.MConfig.DefQSettings.SlowThreads,
                ////    _mc.MConfig.DefQSettings.MaxRequeueCount,
                ////    "Target",
                ////    _mc.MConfig.DefQSettings.Throttle,
                ////    _mc.MConfig.StandardQueueNamePersist);

                //_mc.WorkQueueTarget = TQueueControllerBase.CreateQueueController(_mc,
                //    _mc.MConfig.StandardQueueNameTarget,
                //    typeof(TQueueControllerTarget).Name,
                //    new TQueueSettings(_mc, 
                //        nextQueueName: _mc.MConfig.StandardQueueNamePersist
                //        )
                //);

                ////_mc.WorkQueuePersist = TQueueControllerBase.CreateQueueController(_mc,
                ////    _mc.MConfig.StandardQueueNamePersist,
                ////    _mc.MConfig.DefQSettings.MaxWorkers,
                ////    _mc.MConfig.DefQSettings.MaxIdleTime,
                ////    _mc.MConfig.DefQSettings.NextStartDelay,
                ////    _mc.MConfig.DefQSettings.SlowThreads,
                ////    _mc.MConfig.DefMaxRequeue_Repository,
                ////    "Persist",
                ////    _mc.MConfig.DefQSettings.Throttle,
                ////    _mc.MConfig.StandardQueueNameCompletion);

                //_mc.WorkQueuePersist = TQueueControllerBase.CreateQueueController(_mc,
                //    _mc.MConfig.StandardQueueNamePersist,
                //    typeof(TQueueControllerPersist).Name,
                //    new TQueueSettings(_mc,
                //        maxRequeueCount: _mc.MConfig.DefMaxRequeue_Repository,
                //        nextQueueName: _mc.MConfig.StandardQueueNameCompletion
                //    )
                //);

                ////_mc.WorkQueueCompletion = TQueueControllerBase.CreateQueueController(_mc,
                ////    _mc.MConfig.StandardQueueNameCompletion,
                ////    _mc.MConfig.DefQueueThreads_Completion,
                ////    _mc.MConfig.DefQSettings.MaxIdleTime,
                ////    _mc.MConfig.DefQSettings.NextStartDelay,
                ////    _mc.MConfig.DefQSettings.SlowThreads,
                ////    _mc.MConfig.DefQSettings.MaxRequeueCount,
                ////    "Completion",
                ////    false, // Do not throttle the completion queue                 
                ////    null);

                //_mc.WorkQueueCompletion = TQueueControllerBase.CreateQueueController(_mc,
                //    _mc.MConfig.StandardQueueNameCompletion,
                //    typeof(TQueueControllerCompletion).Name,
                //    new TQueueSettings(_mc,
                //        maxWorkers: _mc.MConfig.DefQueueThreads_Completion,
                //        nextQueueName: null
                //    )
                //);


                ////
                ////  Parse standard work queue config.
                ////  If the queue already exists, the new values will override the existing values
                ////
                //if (xGlobal.Element("queues") != null)
                //{
                //    Dictionary<string, TQueueControllerBase> parsedControllers =
                //        (Dictionary<string, TQueueControllerBase>)
                //        xGlobal.Element("queues").Elements("queue")
                //               .Select
                //               (
                //                   (sch, idx) => new{
                //                       Name = GetXmlAttr(sch,
                //                           "name",
                //                           string.Format("SCH_{0:000}", idx)
                //                       ),
                //                       QCntrlr = TQueueControllerBase.CreateQueueController(
                //                           mc: _mc,

                //                           name: GetXmlAttr(sch,
                //                               "name",
                //                               string.Format("SCH_{0:000}", idx)
                //                           ),

                //                           controllerTypeName: GetXmlAttr(sch,
                //                               "controller",
                //                               "UnknownQControllerType"),

                //                           workerTypeName: GetXmlAttr(sch,
                //                               "worker",
                //                               "UnknownWorkerType"),

                //                           tqSettings: new TQueueSettings(_mc,

                //                               maxWorkers:
                //                               int.Parse(GetXmlAttr(sch,
                //                                   "maxThreads",
                //                                   TQueueControllerBase.GetExistingController(_mc,
                //                                       GetXmlAttr(sch,
                //                                           "name",
                //                                           string.Format("SCH_{0:000}", idx)
                //                                       )).Settings.MaxWorkers.ToString())),

                //                               nextStartDelay:
                //                               int.Parse(GetXmlAttr(sch,
                //                                   "nextStartDelay",
                //                                   TQueueControllerBase.GetExistingController(_mc,
                //                                       GetXmlAttr(sch,
                //                                           "name",
                //                                           string.Format("SCH_{0:000}", idx)
                //                                       )).Settings.NextStartDelay.ToString())
                //                               ),
                //                               maxIdleTime:
                //                               int.Parse(GetXmlAttr(sch,
                //                                   "maxIdleTime",
                //                                   TQueueControllerBase.GetExistingController(_mc,
                //                                       GetXmlAttr(sch,
                //                                           "name",
                //                                           string.Format("SCH_{0:000}", idx)
                //                                       )).Settings.MaxIdleTime.ToString())),

                //                               slowThreads:
                //                               int.Parse(GetXmlAttr(sch,
                //                                   "slowThreads",
                //                                   TQueueControllerBase.GetExistingController(_mc,
                //                                       GetXmlAttr(sch,
                //                                           "name",
                //                                           string.Format("SCH_{0:000}", idx)
                //                                       )).Settings.SlowThreads.ToString())),

                //                               maxRequeueCount:
                //                               int.Parse(GetXmlAttr(sch,
                //                                   "requeue",
                //                                   TQueueControllerBase.GetExistingController(_mc,
                //                                       GetXmlAttr(sch,
                //                                           "name",
                //                                           string.Format("SCH_{0:000}", idx)
                //                                       )).Settings.MaxRequeueCount.ToString())),

                //                               nextQueueName: GetXmlAttr(sch,
                //                                   "nextQueueName",
                //                                   TQueueControllerBase.GetExistingController(_mc,
                //                                       GetXmlAttr(sch,
                //                                           "name",
                //                                           string.Format("SCH_{0:000}", idx)
                //                                       )).Settings.NextQueueName),

                //                               isThrottled:
                //                               bool.Parse(GetXmlAttr(sch,
                //                                   "throttle",
                //                                   TQueueControllerBase.GetExistingController(_mc,
                //                                       GetXmlAttr(sch,
                //                                           "name",
                //                                           string.Format("SCH_{0:000}", idx)
                //                                       )).Settings.IsThrottled.ToString())
                //                               )
                //                           )

                //                       )
                //                   }).ToDictionary(
                //                   sch => sch.Name,
                //                   sch => sch.QCntrlr,
                //                   StringComparer.CurrentCultureIgnoreCase
                //               );
                //}

                ////
                ////  Make sure all referenced queues are defined
                ////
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


                //
                //  =============== S C H E D U L E S ===============================================================================
                //

                //
                //  Parse config file defined schedules
                //
                if (xGlobal.Element("schedules") != null)
                {
                    _mc.DefinedSchedules =
                        (Dictionary<string, TaskSchedule>)
                        xGlobal.Element("schedules").Elements("schedule")
                               .Select
                               (
                                   (sch, idx) => new{
                                       Name = GetXmlAttr(sch,
                                           "name",
                                           string.Format("SCH_{0:000}", idx)
                                       ),
                                       Enabled = bool.Parse(
                                           GetXmlAttr(sch, "enabled", "true")
                                       ),
                                       SWindows = ((sch.Elements("window") != null)
                                           ? (sch.Elements("window").Select
                                           (
                                               (wnd1) => new ScheduleWindow(
                                                   enabled:
                                                   bool.Parse(
                                                       GetXmlAttr(wnd1, "enabled", "true")
                                                   ),
                                                   windowStart:
                                                   TimeSpan.Parse(
                                                       GetXmlAttr(wnd1, "start", "00:00:00")
                                                   ),
                                                   windowEnd:
                                                   TimeSpan.Parse(
                                                       GetXmlAttr(wnd1, "end", "23:59:59.990")
                                                   ),
                                                   repeat:
                                                   TimeSpan.Parse(
                                                       GetXmlAttr(wnd1,
                                                           "repeat",
                                                           GetXmlAttr(sch, "repeat", "999.00:00:00")
                                                       )
                                                   )
                                               )
                                           ).OrderBy(ps => ps.WindowStart)).ToList()
                                           : null),

                                       Repeat = TimeSpan.Parse(
                                           GetXmlAttr(sch, "repeat", "00:00:00")
                                       )
                                   }
                               ).ToDictionary(
                                   sch => sch.Name,
                                   sch => new TaskSchedule(sch.Name, sch.SWindows, sch.Enabled, sch.Repeat),
                                   StringComparer.CurrentCultureIgnoreCase);
                }



                //
                //  =============== I N F O L I S T S ===============================================================================
                //

                //
                //  Parse global target lists
                //
                if ((subX = xGlobal.Element("infoLists")) != null)
                {
                    _mc.DefinedInfoLists =
                        subX.Elements("infoList")
                            .Select
                            (
                                (tlst, idx) => new{
                                    Name = GetXmlAttr(tlst, "name", string.Format("$TL_{0:000}", idx)),

                                    Path = GetXmlAttr(tlst, "path", ""),

                                    GBCols =
                                    ((tlst.Element("groupBy") != null) &&
                                     (tlst.Element("groupBy").Elements("column") != null))
                                        ? (tlst.Element("groupBy").Elements("column").Select
                                        (
                                            (gbc, cIdx) => new ConfigInfoListColumn(
                                                name: GetXmlAttr(gbc, "name", string.Format("gbc{0:000}", cIdx)),
                                                isAsc: ((GetXmlAttr(gbc, "sort", "asc")).ToLower() != "desc"),
                                                ordinal: cIdx)
                                        ).ToList())
                                        : new List<ConfigInfoListColumn>(),

                                    QryText = tlst.Value

                                }).ToDictionary(
                                sch => sch.Name,
                                sch =>
                                    ConfigInfoList.CreateConfigInfoList(sch.Name,
                                        sch.Path.Trim(),
                                        sch.QryText,
                                        sch.GBCols),
                                StringComparer.CurrentCultureIgnoreCase
                            );
                }

                // TODO: Add InfoList parsing and pre-processing 
                //

                //
                //  =============== Q U E R Y D E F I N I T I O N S ===============================================================================
                //

                //  Parse external query definition XML files
                //
                List<ConfigQueryDefinition> tmpQDefs = new List<ConfigQueryDefinition>();
                XElement xqDefs = xGlobal.Element("queryDefinitions");
                if (xqDefs != null)
                {
                    string qdDir = GetXmlAttr(xqDefs, "dir", "");
                    _mc.DefinedQueryDefs =
                        xqDefs.Elements("queryDefinition")

                              .Select((qdef, qidx) => ParseQueryDefXml(
                                          GetXmlAttr(qdef, "name", ""),
                                          GetXmlAttr(qdef, "path", ""),
                                          qdDir))

                              .ToDictionary(qdf => qdf.Name,
                                  qdf => qdf,
                                  StringComparer.CurrentCultureIgnoreCase);
                }


                //
                //  =============== Q U E R Y G R O U P S ===============================================================================
                //
                XElement xqGrps = xcnfCollector.Element("queryGroups");
                if (xqGrps != null)
                {
                    string qdDir = GetXmlAttr(xqDefs, "dir", "");
                    _mc.DefinedQueryGroups =
                        xqGrps.Elements("queryGroup")
                              .Select
                              (
                                  (grp, idx) => new{
                                      name = GetXmlAttr(grp,
                                          "name",
                                          string.Format("QGrp_{0:000}", idx)
                                      ),
                                      qDef = GetXmlAttr(grp, "queryDefinition", ""),

                                      qrys = ((grp.Elements("query") != null)
                                          ? (grp.Elements("query").Select
                                                (
                                                    (qry, qIdx) => new{
                                                        Name =
                                                        GetXmlAttr(qry, "queryName", string.Format("Qry_{0:000}", qIdx)),

                                                        QDef = GetDefValue(grp, qry, "queryDefinition", ""),

                                                        Order = (qry.Attribute("order") == null)
                                                            ? _mc.MConfig.DefQueryOrder
                                                            : ((int.Parse(qry.Attribute("order").Value) > 0)
                                                                ? int.Parse(qry.Attribute("order").Value)
                                                                : _mc.MConfig.DefQueryOrder),

                                                        QIdx = qIdx + 1
                                                    }
                                                )
                                                .Where(
                                                    qry =>
                                                        ((_mc.DefinedQueryDefs.ContainsKey(qry.QDef) &&
                                                          _mc.DefinedQueryDefs[qry.QDef].ContainsKey(qry.Name)) || _mc.AddErrorMsg(
                                                             string.Format(
                                                                 "Unknown query '{1}'[#{2}] in QueryGroup<{0}>",
                                                                 qry.QDef,
                                                                 qry.Name,
                                                                 qry.QIdx),
                                                             false))
                                                )

                                                .ToDictionary(
                                                    qry => qry.Name,
                                                    qry => new ConfigQueryGroupMember(){
                                                        Name = qry.Name,
                                                        QDefName = qry.QDef,
                                                        Order = qry.Order,
                                                        CnfQry = _mc.DefinedQueriesByQDefQName[qry.QDef][qry.Name]
                                                    },
                                                    StringComparer.CurrentCultureIgnoreCase)
                                          )
                                          : null),
                                  }).ToDictionary(
                                  grp => grp.name,
                                  grp => new ConfigQueryGroup(){
                                      Name = grp.name,
                                      QDefName = grp.qDef,
                                      Members = grp.qrys
                                  },
                                  StringComparer.CurrentCultureIgnoreCase);
                }



                //  =============== T A S K S ===============================================================================
                //
                //  Parse the tasks now
                //
                _mc.DefinedConfigTasks =
                    ParseTasks(
                        xcnfCollector,
                        _mc.DefinedSchedules,
                        _mc.MConfig.Name,
                        _mc.DefinedPhaseLists);


                //
                //  Prepare the collection of enabled TaskDefinition objects from the list of enabled and valid ConfigTask objects
                //
                foreach (ConfigTask cfTsk in _mc.DefinedConfigTasks.Where(tsk => tsk.Enabled))
                {
                    foreach (ConfigTaskWork cTskWrk in cfTsk.TaskWorkList.Where(tw => tw.Enabled))
                    {
                        TaskDefinition tskDef = new TaskDefinition(_mc, cfTsk, cTskWrk, true);

                        if (tskDef.PhaseTaskStepList.Count > 0)
                        {
                            //  Setup the initial schedule times
                            //
                            List<vw_CurrentTaskStatus> tskst = RepCache.LoadCurrentStatus(_mc.MConfig.Name,
                                tskDef.Name);

                            if (tskst.Count() == 1)
                            {
                                tskDef.StartTime = tskst[0].StartTime;
                                tskDef.NextStartTime = tskDef.CnfSchedule.NextStartTime(tskDef.StartTime);
                            }
                            else
                            {
                                tskDef.NextStartTime = DateTime.Now + tskDef.CnfSchedule.InitDelay;
                                tskDef.StartTime = tskDef.NextStartTime - tskDef.CnfSchedule.Repeat;
                            }

                            _mc.DefinedTaskDefs.Add(tskDef);
                        }
                    }

                }
            }

        }
    }

}
