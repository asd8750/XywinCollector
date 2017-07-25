using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Linq;
using System.Runtime.InteropServices;

namespace CollectorCore
{

    //  Enum -- TaskPhase -- All the allowed phase names
    //
    public enum TaskPhase
    {
        NoPhase = 0,
        Initialize,
        Discover,
        Configure,
        Collect,
        CollectObservations = Collect,
        Analyze,
        GenerateAlerts,
        DataRollup,
        Maintenance,
        CloseDown
    }


    /// <summary>
    /// TaskDefQuery is used to facilitate the schedule build of the queries in a task
    /// </summary>
    public class TaskDefQuery
    {
        //  Private 
        private static int _TDQCouunt = 0; // 
        public int LoopID { get; set; } // Loop ID is used during circular reference detection

        //  Public properties / fields
        //
        public ConfigQuery TCnfQuery = null;  // Reference to the associated parsd query definition
        public int TdqSeq { get; private set; } // TQD creation sequence

        public int Order = 0;   // Ordering value declared in the query def / overridden order value

        public List<string> RequiredQueryNames = new List<string>(); // List of 

        public List<TaskDefQuery> PreQuelTDQ = new List<TaskDefQuery>();
        public List<TaskDefQuery> SequelTDQ = new List<TaskDefQuery>();


        /// <summary>
        /// Constructor 
        /// </summary>
        /// <param name="tQry">Reference to the associated parsed XML query</param>
        public TaskDefQuery(ConfigQuery tQry)
        {
            TCnfQuery = tQry;
            Order = tQry.Order;
            TdqSeq = ++_TDQCouunt; // Get a sequence count
            if (tQry.CompiledPattern.PtnRoot.RequiredQueries.Count > 0)
            {
                RequiredQueryNames = tQry.CompiledPattern.PtnRoot.RequiredQueries.Keys.ToList();
            }
        }
    }


    /// <summary>
    /// TaskDefinition --  This object describes the information housed in an XML query file
    /// </summary>
    public class TaskDefinition
    {
        //  Configuration
        //
        public string Name; // Work unit name
        public bool Enabled = false;

        private int _loopRefId = 0;

        public string InfoListName = string.Empty;
        public TQueueControllerBase WorkQueueCtl = null; // Reference to destination queue for target requests initiated by this task

        //  Specific task configuration information
        //
        public List<TaskPhase> Phases { get; private set; } // List of phases for this task def
        public List<string> QueryList { get; set; } // List of all the QueryLists for this task

        public readonly SortedDictionary<TaskPhase, Dictionary<string, TaskDefQuery>> PhaseTaskQueryList = new SortedDictionary<TaskPhase, Dictionary<string, TaskDefQuery>>();

        //  General task config objects
        //
        public ConfigTask CnfTask { get; private set; }
        public ConfigTaskWork CnfTaskWork { get; private set; }
        public TaskSchedule CnfSchedule { get; private set; }

         //  Operational information
        //
        private int _runCount = 0;      // Number of times this TaskDef has been run
        public DateTime StartTime;
        public DateTime NextStartTime;

        public ConcurrentDictionary<int, TaskRunner> ActiveTasks = 
            new ConcurrentDictionary<int, TaskRunner>(); // Active TaskUnitControllers for this task are added to this list

        // =============================================================================
        //
        //  Properties
        //
        public int GetNextRunCount => ++_runCount;


        // =============================================================================
        //
        //  Methods
        //


        // =============================================================================
        //
        //  Constructor
        //
        public TaskDefinition(MonitorControl mc, ConfigTask cfTsk, ConfigTaskWork cfTskWrk, bool enabled = true)
        {
           
            //  TaskDefinition Identification  
            //
            Name = cfTskWrk.Name;
            Enabled = false; // default to disabled for now

            CnfTask = cfTsk;
            CnfTaskWork = cfTskWrk;
            CnfSchedule = cfTskWrk.Schedule; // Initialize reference to our schedule object

            //  Setup the default info source and work queue
            //
            InfoListName = (!string.IsNullOrEmpty(cfTskWrk.InfoListName)) ? cfTskWrk.InfoListName : cfTsk.InfoListName;
            WorkQueueCtl = cfTsk.WorkQueueCtl;

            // Determine the list of querys for this work task from the supplied QueryGroup name
            //
            Phases = cfTskWrk.Phases;
            QueryList = (cfTskWrk.QueryList.Count > 0)
                ? cfTskWrk.QueryList
                : (cfTsk.QueryList.Count > 0) ? cfTsk.QueryList : new List<string>();

            //  Loop for each phase in the task configuration and extract the list of associated queries
            //
            foreach (string qgName in QueryList)
            {
                List<ConfigQuery> mbrQrys = new List<ConfigQuery>();

                //  A QueryGroup has been selected
                //
                if (mc.DefinedQueryGroups.ContainsKey(qgName))
                {
                    mbrQrys = mc.DefinedQueryGroups[qgName].Members.Select(q => q.Value.CnfQry).Where(cq => Phases.Contains(cq.Phase)).ToList();
                }

                //  The query contents of a full query XML definition file have been selected
                //
                else if (mc.DefinedQueryDefs.ContainsKey(qgName))
                {
                    mbrQrys = mc.DefinedQueryDefs[qgName].CnfQrys.Where(cq => Phases.Contains(cq.Phase)).ToList();
                }

                //  Individually named single query
                // 
                // TODO: Implement individual query references
                //
                else
                {
                    mc.AddErrorMsg(string.Format("Unknown query list name: '{0}'", qgName));
                }

                //  Add the selected queries to the current phase collection 
                //
                foreach (ConfigQuery tQry in mbrQrys)
                {
                    TaskPhase tph = tQry.Phase; // Get the query phase
                    if (!PhaseTaskQueryList.ContainsKey(tph))
                        PhaseTaskQueryList.Add(tph, new Dictionary<string, TaskDefQuery>(StringComparer.CurrentCultureIgnoreCase));
                    if (!PhaseTaskQueryList[tph].ContainsKey(tQry.FullTableName))
                        PhaseTaskQueryList[tph].Add(tQry.FullTableName,
                            new TaskDefQuery(tQry));
                    int a = tQry.QryDefinition.CqdSeq;
                }
            }

            if (PhaseTaskQueryList.Count == 0)
                return; // Return if no ConfigQuery objects defined


            //  
            // Next step is to compile the task queries lists by phase/order into TaskGate/TaskUnit hierarchies
            // 
            // TODO: Topologically sort the queries within thee same phase/order to make sure any prerequisites are done in the correct order
            // TODO: Each phase will have a separate execution hierarchy.  Any Query ORDER attributes will explicitly help determine the execution ordering.
            // TODO: Ordering can also be directed by the repository tables used by the queries. A selecting query will be ordered after a table populating query
            // TODO: A query may refer to the results of another query that is in the same or smaller ORDER value.  Depending on a query result that occurs in a later
            // TODO: ORDER is not allowed.  Dependency loops within an ORDER will be flagged in error.
            // TODO: At execution time, the parsed query hierarchy will be compiled into a TaskGate/TaskUnit structure fo actual execution.
            // 

            foreach (TaskPhase tPhase in PhaseTaskQueryList.Keys)
            {
                int nextGate = 0; // Next TaskGate Index
                IEnumerable<IGrouping<int, TaskDefQuery>> ordQueries = PhaseTaskQueryList[tPhase].Values.GroupBy(tdq => tdq.TCnfQuery.Order);
                foreach (IGrouping<int, TaskDefQuery> phTdq in ordQueries.OrderBy(pq => pq.Key))
                {
                    Dictionary<string, TaskDefQuery> ord2TQD = phTdq.ToDictionary(pq => pq.TCnfQuery.Name, pq => pq);
                    foreach (TaskDefQuery tqd in phTdq)
                    {
                        // TODO: Use the TaskDefName
                        int newGate = 0;
                        foreach (string strRQ in tqd.RequiredQueryNames)
                        {
                            if (ord2TQD.ContainsKey(strRQ))
                            {
                                TaskDefQuery reqTqd = ord2TQD[strRQ];
                                if (tqd.Order > reqTqd.Order)
                                {
                                    //TODO: ERROR!! Output a warning
                                    continue; // Required query is before this one - SKIP
                                }
                                else if (tqd.Order < reqTqd.Order)
                                {
                                    continue; // Required query is after this one - OK
                                }

                                // Required query is in the same ORDER as current query.  Check for circular reference
                                //
                                if (TestCircularRef(tqd, reqTqd, ++_loopRefId))
                                {
                                    //TODO: ERROR!!!
                                    continue;
                                }

                                reqTqd.SequelTDQ.Add(tqd); // Link current to follow required query
                                tqd.PreQuelTDQ.Add(reqTqd); // Ditto
                            }
                        }
                    }
                }
            }

            //  Finalize the TaskDefinition
            //
            Enabled = enabled;  // Now set the enabled prooerty to the desired value
        }


        /// <summary>
        /// Test the query sequencing chain that follows this query.  Return true if we detect a loop
        /// </summary>
        /// <returns>Return true if loop detected</returns>
        private bool TestCircularRef(TaskDefQuery curQry, TaskDefQuery reqQry, int loopID)
        {
            curQry.LoopID = loopID;  // Set our Looping var
            foreach (TaskDefQuery nxtTqd in curQry.SequelTDQ)
            {
                if (nxtTqd.LoopID == loopID)
                {
                    //TODO: Loop Error!!
                    return true;
                }
                else if (nxtTqd.Equals(reqQry))
                {
                    //TODO: Loop detected!
                    return true;
                }
                if (TestCircularRef(nxtTqd, reqQry, loopID)) return true;
            }
            return false;
        }

    }
}
