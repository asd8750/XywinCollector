using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Linq;
using System.Reflection;
using System.Threading;


//using AlgerSoftwareDesigns.AlgerLib;

namespace CollectorCore
{
    public class CachePlaceHolder
    {
        public string ReservedName;

        public CachePlaceHolder(string fullObjName)
        {
            ReservedName = fullObjName;
        }
    }

    public class MonitorControl
    {
        // 
        //  Private storage
        //
        private delegate int RunWorkDelegate(ConfigTask pTaskConfig, TaskDefinition pwc);

        //  
        //  Public fields
        //

        public bool flgShutdown = false; // Set true to stop work

        //
        //  Properties - Public 
        //
        public string Site { get; set; }    

        public string Version => "4.0";  // Version of data collector

        public object SleepLock = new object();

        public ConfigMonitor MConfig = null; // new ConfigMonitor(this); // Reference to monitor configuration parameters
        public ParseConfig Parser = null; // Reference to the XML parsing methods
        public ModuleManager ModMgr { get; set; }

        public RepoProviderBase MCDbConn { get; set; }

        public TargetBase RepTarget = null; // Reference to the repository target
        public Type RepTargetType = null; // The Type of the repository Target object
        public RepProviderBase RepProvider = null; // Reference to the Repository
        public Type RepProviderType = null; // The Type of the Repository provider object

        //  Value Collections
        //
        public DvrGroupList VcMonitorControl { get; set; }   // Global information about this montoring session

        //  Sequences
        //
        public int SessionID = 1;  // Current Session ID
        public int NextTRunnerSeq = 1; // Next TaskRunner sequence number
        public int NextTaskDefSeq = 1; // Next TaskDefinition sequence number  

        //  Task and worker pools
        //
        public int MaxConcurrentTasks = 0; // Maximum number of concurrent task threads, 0=no limit
        public int MaxConcurrentTaskUnits = 0; // Maximum number of concurrent task units, 0=no limit

        //  Queues
        //
        public TQueueControllerBase WorkQueueCompletion = null;

        //
        //  Configuration information from the XML
        //
        public List<ConfigTask> DefinedConfigTasks = new List<ConfigTask>(); 

        public List<TaskDefinition> DefinedTaskDefs = new List<TaskDefinition>();  // The list of individually schedulable task

        public Dictionary<string, List<TaskPhase>> DefinedPhaseLists =
            new Dictionary<string, List<TaskPhase>>(StringComparer.CurrentCultureIgnoreCase);

        public Dictionary<string, TaskSchedule> DefinedSchedules =
            new Dictionary<string, TaskSchedule>(StringComparer.CurrentCultureIgnoreCase);

        //
        //  Modules, providers, and derived objects
        //
        public List<string> DefinedBaseClasses = new List<string>();  // List of valid base classes scanned from the config
        public Dictionary<string, string> DefinedProviderNames = new Dictionary<string, string>(StringComparer.CurrentCultureIgnoreCase); // List of provider names

        public Dictionary<string, Assembly> DefinedAssemblies = new Dictionary<string, Assembly>(StringComparer.CurrentCultureIgnoreCase);  // OLD: Assembly info
        public Dictionary<string, ConfigModule> DefinedProviders = new Dictionary<string, ConfigModule>(StringComparer.CurrentCultureIgnoreCase); // List of configured providers 

        public Dictionary<string, Dictionary<string, DerivedClassInfo>> DefinedDerivedProviderClasses =
            new Dictionary<string, Dictionary<string, DerivedClassInfo>>(StringComparer.InvariantCultureIgnoreCase); // List of valid base & derived classes

        public Dictionary<string, Dictionary<string, DerivedClassInfo>> DefinedDerivedClasses =
            new Dictionary<string, Dictionary<string, DerivedClassInfo>>(StringComparer.InvariantCultureIgnoreCase); // List of valid base & derived classes

        public Dictionary<string, Type> DefinedPatternDirectives = new Dictionary<string, Type>(StringComparer.CurrentCultureIgnoreCase); // List of all PatternDirective derived classes

        //
        //  Query objects
        //
        //  List of query XML definitions
        public Dictionary<string, ConfigQueryXmlDefinition> DefinedQueryXmlDefs = 
            new Dictionary<string, ConfigQueryXmlDefinition>(StringComparer.CurrentCultureIgnoreCase); // List of Query definition files holding query source XML

        //  List of queries cross-referenced by definition file
        public readonly ConcurrentDictionary<string, Dictionary<string, ConfigQuery>> DefinedQueriesByQDefQName =
            new ConcurrentDictionary<string, Dictionary<string, ConfigQuery>>(StringComparer.CurrentCultureIgnoreCase); 

        public readonly ConcurrentDictionary<string, Dictionary<string,ConfigQuery>> DefinedQueriesByQNameQDef =
            new ConcurrentDictionary<string, Dictionary<string, ConfigQuery>>(StringComparer.CurrentCultureIgnoreCase);


        //  Query groups - queries that are explicitly grouped in the main configuration file
        public Dictionary<string, ConfigQueryGroup> DefinedQueryGroups = new Dictionary<string, ConfigQueryGroup>(StringComparer.CurrentCultureIgnoreCase);

        // Standard queries -- (Experimental) meant to hold standard queries that are not target type dependant
        public Dictionary<string, string> DefinedStandardQueries = new Dictionary<string, string>(StringComparer.CurrentCultureIgnoreCase);

        // List of data queries used as input to some queries
        public Dictionary<string, ConfigInfoList> DefinedInfoLists = new Dictionary<string, ConfigInfoList>(StringComparer.CurrentCultureIgnoreCase);


        //  Queue structures
        //
        //public Dictionary<string, TQueueControllerBase> DefinedQueueControllers = new Dictionary<string, TQueueControllerBase>();
        public TaskRequestPath DefaultRequestPath = null;
        public Dictionary<string, TaskRequestPath> DefinedRequestPaths = new Dictionary<string, TaskRequestPath>(StringComparer.CurrentCultureIgnoreCase);
        public Dictionary<string, TQueueControllerSettings> DefQueueSettingLists = new Dictionary<string, TQueueControllerSettings>(StringComparer.CurrentCultureIgnoreCase);
        
        //
        //  Cache
        //
        public object ObjectCacheLock = new object();

        private readonly ConcurrentDictionary<string, ConcurrentDictionary<string, object>> _objectCache =
            new ConcurrentDictionary<string, ConcurrentDictionary<string, object>>(StringComparer.CurrentCultureIgnoreCase);
 

        //
        //  Error objects
        //
        private object _errLock = new object(); // Lock object for single threading access
        public List<string> ErrMsgs = new List<string>(); // Add error messages to this list 


        //
        //  Properties
        //
        public string RepoConnectionString => MConfig.RepoSettings.ConnectionString;

        private WorkTimer _memCheckerTimer = null;
        private Int64 _workingSet64 = 0; // Current program working set size

        public bool MemLimitReached
        {
            get { return _workingSet64 > MConfig.MaxMemoryLimit; }  // Check against the value populated by the timer method
            //get { return System.Diagnostics.Process.GetCurrentProcess().WorkingSet64 > MConfig.MaxMemoryLimit; }
        }


        // =================================================================== 
        //
        //  Methods
        //
        // =================================================================== 

        /// <summary>
        /// Retrieve the requested cached objectif it exists.  If it does not exist, invoke the supplied lambda function to create the needed object.
        /// When a new object is created, it is placed on in the cache and will satisfy future requests.  While the new object is being created, concurren requests
        /// for that object will wait until the new object is successfully placed in the cache.
        /// </summary>
        /// <param name="objClass">Name of the object type</param>
        /// <param name="objName">String name of the instance of objClass</param>
        /// <param name="createNewObj">Lambda function that creates a new instance of the needed object</param>
        /// <returns>Reference to the cached object</returns>
        public object GetCachedObject(string objClass, string objName, Func<object> createNewObj )
        {

            object cachedObj;

            lock(ObjectCacheLock)
            {
                if (!_objectCache.ContainsKey(objClass))
                    _objectCache.AddOrUpdate(objClass, new ConcurrentDictionary<string, object>(StringComparer.CurrentCultureIgnoreCase), (tKey, tVal) => null);

                if (_objectCache[objClass].ContainsKey(objName))
                {
                    while ((cachedObj = _objectCache[objClass][objName]) is CachePlaceHolder)
                    {
                        Monitor.Wait(ObjectCacheLock);
                    }
                    return cachedObj;
                }
                else
                {
                    cachedObj = new CachePlaceHolder(string.Format("{0}:{1}", objClass, objName));
                    _objectCache[objClass].AddOrUpdate(objName, cachedObj, (oName, oValue) => null);
                }
            }

            //  We have reserved our right to create the new object
            //
            cachedObj = createNewObj(); // Create the new object for cache outside the lock

            //  Re-acquire the lock, replace the CachePlaceHolder with the correct object and re-activate any threads waiting for this object
            lock (ObjectCacheLock)
            {
                _objectCache[objClass].AddOrUpdate(objName, cachedObj, (oName, oValue) => cachedObj);
                Monitor.PulseAll(ObjectCacheLock);
            }
            
            return cachedObj;
        }


        /// <summary>
        /// Remove the named object from the cached object pool
        /// </summary>
        /// <param name="objClass"></param>
        /// <param name="objName"></param>
        public void DropCachedObject(string objClass, string objName)
        {
            lock (ObjectCacheLock)
            {
                if (_objectCache.ContainsKey(objClass))
                {
                    Object tmpObj = null;
                    if (_objectCache[objClass].ContainsKey(objName))
                    {
                        _objectCache[objClass].TryRemove(objName, out tmpObj);
                        tmpObj = null;
                    }
                    else
                    {
                        throw new ApplicationException(
                            string.Format("DropCachedObject: Cannot find {0} object: {1}", objClass, objName));
                    }
                }
            }
        }


        /// <summary>
        /// Add an error message to the collection then return a bool status
        /// </summary>
        /// <param name="errMsg"></param>
        /// <param name="retStatus">bool status to be returned to th caller</param>
        /// <returns></returns>
        public bool AddErrorMsg(string errMsg, bool retStatus = false)
        {
            lock (_errLock)
            {
                string errMsgLine = string.Format("{0}  {1}", DateTime.Now, errMsg);
                ErrMsgs.Add(errMsgLine);
                Console.WriteLine(errMsgLine);
            }

            return retStatus;
        }

        /// <summary>
        /// Log any exception rom this request
        /// </summary>
        /// <param name="tReq"></param>
        public virtual void LogException(Exception ex)
        {
            AddErrorMsg(ex.Message);
            AddErrorMsg(ex.Source);
            AddErrorMsg(ex.StackTrace);
        }


        /// <summary>
        /// ScheduleWork will periodically cycle through the task list looking for work that can be scheduled at that time.
        /// </summary>
        public void ScheduleWork()
        {
            TaskScheduler wrkSched = new TaskScheduler(this);

            wrkSched.ScheduleWork();
        }



        // =================================================================== 
        //
        //  Constructor
        //
        // =================================================================== 
        //
        public MonitorControl(string xmlPath, string defaultPath) : this()
        {
            Parser.ParseConfigXML(xmlPath, defaultPath); // Parse the monitor control XML config file
 //           Parser.ParseStandardQueries(MConfig.PathStandardQueries, "");

            Dictionary<string, string> monitorInfo = new Dictionary<string, string>(StringComparer.CurrentCultureIgnoreCase){
                { "Site", Site },
                { "Name", MConfig.Name },
                { "TaskCount", DefinedTaskDefs.Count.ToString() },
                { "RepoProvider", MConfig.RepoSettings.ProviderName },
                { "ConnectionString", RepoConnectionString }
            };

            VcMonitorControl = new DvrGroupList("MC", monitorInfo, monitorInfo.Keys.ToList());
        }

        public MonitorControl()
        {
            MConfig = new ConfigMonitor(this); // Instantiate the configuration constants
            Site = "Site";  // Default site name
            Parser = new ParseConfig(this); // Instantiate the XML parser object

            _memCheckerTimer = new WorkTimer(
                this,          
                obj => { 
                    _workingSet64 = System.Diagnostics.Process.GetCurrentProcess().WorkingSet64; 
                    },
                10,  // Initial delay (ms)
                1000  // Delay between checks (ms)
            );

        }
    }
}