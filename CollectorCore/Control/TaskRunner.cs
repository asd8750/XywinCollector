using System;
using System.Collections.Generic;
using System.Linq;
using CollectorCore.Repository;

namespace CollectorCore
{

    /// <summary>
    /// Life cycle steps for a TaskUnit
    /// </summary>
    public enum TaskState
    {
        Initializing = 0, // Initial state of a task
        Idle, // Initialization complete, now idle
        Pending, // Initialized and waiting for a preceeding TaskUnit to complete
        Ready, // TaskUnit is now ready to start working
        Running, // Actively working
        Stopping, // TaskUnit has completed, but waiting for the scheduler to acknowledge stop
        Completed, // Task completed, the scheduler can cleanup this TaskRunner
        Errored // Task completed but with an error, follow on tasks do not get scheduled        
    }

    /// <summary>
    /// Task Counters  -- Used at both the task unit and task unit controller level 
    /// </summary>
    public class TUCounters
    {
        public bool Closed = false; // If true, the CountSubmitted value could increase
        public int CountSubmitted = 0; // Total queries submitted
        public int CountCompleted = 0; // Total queries completed (success or fail)
        public int CountErrored = 0; // Number of queries that returned errors
        public int CountEmpty = 0; // Number of queries that did not return data
        public int CountRows = 0;

        public int CountActive 
        {
            get { return CountSubmitted - CountCompleted; } // Number of active submissions
        }
    }


    public class TaskRunner
    {
        private int _nextTaskSeq = 1;
        public object TRLock = new object(); // Object used for lock synchronizing

        //  TaskRunner identity and state information
        //
        public string Name; // Task unit name

        public TaskDefinition TskDef; // TaskContext associated with these TaskUnits
        public MonitorControl MC { get; private set; }  // Reference to the MonitorControl structure

        public TaskState State { get; set; } // TaskRunner active state
        public TaskStatus Status = null; // Status record for databaase
        
        //  Progress information
        //
        public List<TaskUnitGate> Gates = new List<TaskUnitGate>(); // List of all gates associated with this scheduled task

        public TUCounters TotalCounts = new TUCounters();  // Global task counters, updated when individual sub-TaskUnits complete

        public int NextTaskSeq
        {
            get
            {
                lock (TRLock)
                {
                    int returnNo = _nextTaskSeq++;  // lock the TaskRunner object and get the next task sequence number
                    return _nextTaskSeq;
                }
            }
        }

        public List<TaskUnitBase> ReadyTaskUnits = new List<TaskUnitBase>(); // TaskUnits that are ready and waiting for work
        public List<TaskUnitBase> AllTaskUnits = new List<TaskUnitBase>();

        //  Methods
        //
        public void AddTaskUnit()
        {
            throw new ApplicationException("Not Implemented");
        }

        public void MarkTaskUnitGateComplete(TaskUnitBase tskUnit)
        {
            lock (TRLock)
            {
            }
        }

        public void TransferCounts(TUCounters totals, TUCounters newCounters)
        {
            totals.CountSubmitted += newCounters.CountSubmitted;
            totals.CountCompleted += newCounters.CountCompleted;
            totals.CountErrored += newCounters.CountErrored;
            totals.CountEmpty += newCounters.CountEmpty;
            totals.CountRows += newCounters.CountRows;         
        }


        public void MarkTaskUnitComplete(TaskUnitBase tUnit)
        {
            lock (TRLock)
            {
                TransferCounts(TotalCounts, tUnit.Counts);
            }
        }


        //  
        //  Compile -- Compile the TaskDefinition queries into a TaskUnit/TaskGate structure for execution
        //
        private void Compile()
        {


            //  Review/reorder/compile by phase
            //
            foreach (TaskPhase tPhase in TskDef.PhaseTaskQueryList.Keys)
            {
                //  Reorder queries if they are based on other queries within the same phase via a topological sort
                //
                Dictionary<string,List<string>> UsedBy = new Dictionary<string, List<string>>(StringComparer.CurrentCultureIgnoreCase);
                

                //  Now compile into TaskGate/TaskUnit groups based on ordering with the phase
                //
                IEnumerable<IGrouping<int, TaskDefQuery>> ordQueries = TskDef.PhaseTaskQueryList[tPhase].Values.GroupBy(tdq => tdq.TCnfQuery.Order);
                foreach (IGrouping<int, TaskDefQuery> phTasks in ordQueries)
                {
                    int qOrd = phTasks.Key;     // Get the key for this group
                    foreach (TaskDefQuery tdq in phTasks.OrderBy(tq0 => tq0.TCnfQuery.CompiledPattern.PtnRoot.RequiredQueries.Count)) {}

                }
            }

            TaskUnitGate gateIn = new TaskUnitGate(this, "Initial Gate");
            this.Gates.Add(gateIn);

            //  Build the basic TaskUnit gate=>query->gate structure for this scheduled task
            //
            foreach (TaskPhase tPhase in TskDef.Phases.OrderBy(p => p))
            {
                Dictionary<string, TaskUnitQuery> pTasks = new Dictionary<string, TaskUnitQuery>();
                TaskUnitGate gateOut = new TaskUnitGate(this, string.Format("PhaseOut-{0}", tPhase));
                this.Gates.Add(gateOut);



                //foreach (ConfigQuery cnfQry in tDef.PhaseTaskQueryList[tPhase].Values)
                //{
                //    TargetQueryBase trgtQry = TargetQueryBase.CreateTargetQuery(MC, cnfQry);
                //    TaskUnitQuery tuQuery = new TaskUnitQuery(this, cnfQry.Name, null /* trgtQry */, tPhase);
                //    if (tDef.PhaseTaskQueryList[tPhase].Values.Any(q => (q.TargetList == cnfQry.Name)))
                //    {
                //        tuQuery.GateFollowing = new TaskUnitGate(this, string.Format("AltOut-{0}", tPhase));
                //        this.Gates.Add(tuQuery.GateFollowing);
                //    }
                //    else
                //        tuQuery.GateFollowing = gateOut;
                //    pTasks.Add(trgtQry.Name, tuQuery);
                //}

                //  Finish setting up the task gate links
                //
                foreach (TaskUnitQuery tuQuery in pTasks.Values)
                {
                    if (tuQuery.TaskQuery.TargetList != null)
                    {
                        if (pTasks.ContainsKey(tuQuery.TaskQuery.TargetList))
                            tuQuery.GatePreceding = pTasks[tuQuery.TaskQuery.TargetList].GateFollowing;
                        else
                            throw new ApplicationException(string.Format("Cannot find preceeding task: {0}", tuQuery.TaskQuery.TargetList));
                    }
                    else
                        tuQuery.GatePreceding = gateIn;
                }

                //
                gateIn = gateOut;  // This phase complete
            }
        }



        //  Constructor
        //
        public TaskRunner(MonitorControl mc, TaskDefinition tDef)
        {
            MC = mc; // Save the entry parameters 
            TskDef = tDef;
            State = TaskState.Initializing; // This TaskRunner is being initialized
            Name = string.Format("{0}_{1}", tDef.Name, tDef.GetNextRunCount);  // Generate the TaskRunner Name
            Compile();  // Compile into an execution task/gate structure
        }
    }

}
