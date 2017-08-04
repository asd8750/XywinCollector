using System;
using System.Collections.Generic;
using System.Dynamic;
using System.Linq;
using System.Threading;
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
        public bool Open { get; set; } // If true, these counters are still updateable
        public int CountSubmitted = 0; // Total queries submitted
        public int CountCompleted = 0; // Total queries completed (success or fail)
        public int CountErrored = 0; // Number of queries that returned errors
        public int CountEmpty = 0; // Number of queries that did not return data
        public int CountRows = 0;

        public int CountActive 
        {
            get { return CountSubmitted - CountCompleted; } // Number of active submissions
        }

        public void CombineCounters(TUCounters newCounters)
        {
            if (newCounters.Open)
                throw new ApplicationException("Counter block being combined is still open");
            CountSubmitted += newCounters.CountSubmitted;
            CountCompleted += newCounters.CountCompleted;
            CountErrored += newCounters.CountErrored;
            CountEmpty += newCounters.CountEmpty;
            CountRows += newCounters.CountRows;
        }

        public TUCounters()
        {
            Open = true;
        }
    }

    /// <summary>
    /// The TaskRunner class will compile a TaskDefinition into a network of TaskUnitGates and TaskUnitWork objects that define the work and work sequence
    /// required to accomplish the task.  The TaskRunner will execute the defined work.  Once the full work load is complete, the TaskRunner object collection is 
    /// released.
    /// </summary>
    public class TaskRunner
    {
        //  TaskRunner identity and state information
        //
        //public object TRLock = new object(); // Object used for lock synchronizing
        public string Name; // Task unit name
        public TaskState State { get; set; } // TaskRunner active state
        public int Seq { get; private set; } // TaskRunner sequence, 

        public TaskDefinition TskDef; // TaskContext associated with these TaskUnits
        public MonitorControl MC { get; private set; }  // Reference to the MonitorControl structure

        //  TaskUnit Components
        //
        //public struct PhaseGate
        //{
        //    public int StartGate;  // Index of the entry gate
        //    public int FinishGate; // INdex of the exit gate
        //}
        //public List<PhaseGate> PhaseGates = new List<PhaseGate>();  // Start and end TaskGate information for each task phase

        public SortedList<int,TaskUnit> TaskUnitList = new SortedList<int, TaskUnit>();  // List of TaskUnits that define this TaskRunner's work
       
        //  Progress information
        //
        public TaskStatus Status = null; // Status record for databaase

        public TUCounters TotalCounts = new TUCounters();  // Global task counters, updated when individual sub-TaskUnits complete

        //public Dictionary<TaskPhase, List<TaskUnitGate>> PhaseGates = new Dictionary<TaskPhase, List<TaskUnitGate>>(); // List of all gates associated with this scheduled task

        //public List<TaskUnitBase> ReadyTaskUnits = new List<TaskUnitBase>(); // TaskUnits that are ready and waiting for work
        //public List<TaskUnitBase> AllTaskUnits = new List<TaskUnitBase>();

        //
        //  Properties
        //
        private static int _nxtTRunnerSeq = 0; // Next TaskRunner sequence number -- Reset when the program is restarted

        private int _nxtTDQ = 1; // Next TaskDefQuery sequence in this TaskRunner -- Set to zero for each new TaskRunner - Increases by one per TaskDefQuery
        private int _nxtTDQGates = 0; // Used to track phase start/end TaskGates -- Decrements by one -- all less than zero

        public int GetNextTRunnerSeq => _nxtTRunnerSeq++;
        public int GetNextTDQSeq => _nxtTDQ++;
        public int GetNextTDQSeqGates => _nxtTDQGates++;

        //
        //  Methods
        //

        /// <summary>
        /// Compile this task into a TaskRunner object and execute the task components
        /// </summary>
        public void RunTask(MonitorControl mc)
        {
            if (TskDef.ActiveTasks.Count > 0)
                throw new ApplicationException(string.Format("A TaskRunner is already active"));

            TaskRunner tRun = new TaskRunner(mc, TskDef);

            tRun.TskDef.ActiveTasks.AddOrUpdate(tRun.GetHashCode(), tRun, (key, value) => tRun); // Add this TaskRunner to the active list
            tRun.TskDef.StartTime = DateTime.Now; // Record task start time
            tRun.TskDef.NextStartTime = tRun.TskDef.StartTime + tRun.TskDef.CnfTaskWork.Schedule.Repeat; // Set the next time for this task
            tRun.Status = RepCache.CreateTaskStatus(mc.MConfig.Name, tRun.TskDef, tRun, tRun.TskDef.StartTime, null);

            //if (_mc.MConfig.MaxSchedulerThreads == 0)
            //    RunTaskWork(tRun); // No extra scheduler threads - run inline
            //else
            //{
            //    if (tRun.WorkThread != null)
            //        throw new ApplicationException("Workthread property must be null");
            //    tRun.WorkThread = new Thread(() => RunTaskWork(tRun));
            //    tRun.WorkThread.IsBackground = true;
            //    tRun.WorkThread.Start();
            //}
        }



        //  
        //  Compile -- Compile the TaskDefinition queries into a TaskUnit/TaskGate structure for execution
        //
        private void Compile()
        {
            int nxtGateSeq = -1; // Next sequence for entry / exit TaskGate
            int prevExitGate = 0;

            //  Interate for each execution phase required in this task
            //
            foreach (KeyValuePair<TaskPhase, SortedList<int, TaskDefQuery>> kvPhaseTqd in TskDef.PhaseTaskQueryList.OrderBy(p => p.Key))
            {
                TaskUnit EntryGate = new TaskUnit(this, null, nxtGateSeq--); // Create this phase's entry gate
                TaskUnitList.Add(EntryGate.Seq, EntryGate);
                if (prevExitGate != 0)
                    EntryGate.PrecedingGates.Add(prevExitGate, 0);

                TaskUnit ExitGate = new TaskUnit(this, null, nxtGateSeq--); // Create exit gate now
                TaskUnitList.Add(ExitGate.Seq, ExitGate);

                SortedList<int, TaskDefQuery> lstPhTdq = kvPhaseTqd.Value;
                foreach (int seqTdq in lstPhTdq.Keys)
                {
                    TaskDefQuery tdq = lstPhTdq[seqTdq];
                    TaskUnit tuTdq = new TaskUnit(this, tdq, seqTdq);
                    TaskUnitList.Add(seqTdq, tuTdq);
                }

                foreach (int seqTdq in lstPhTdq.Keys)
                {
                    TaskDefQuery tdq = lstPhTdq[seqTdq];
                    TaskUnit tuTdq = TaskUnitList[seqTdq];

                    if (tdq.PreQuelTDQ.Count > 0)
                    {
                        foreach (int prqIdx in tdq.PreQuelTDQ.Keys)
                        {
                            TaskUnitList[prqIdx].SucceedingGates.Add(seqTdq, 0);
                            TaskUnitList[seqTdq].PrecedingGates.Add(prqIdx, 0);
                        }
                    }
                    else
                    {
                        EntryGate.SucceedingGates.Add(seqTdq, 0);
                    }
                    
                    if (tdq.SequelTDQ.Count > 0)
                    {
                        foreach (int sqlIdx in tdq.SequelTDQ.Keys)
                        {
                            TaskUnitList[sqlIdx].PrecedingGates.Add(seqTdq, 0);
                            TaskUnitList[seqTdq].SucceedingGates.Add(sqlIdx, 0);
                        }
                    }
                    else
                    {
                        ExitGate.PrecedingGates.Add(seqTdq, 0);
                    }
                }
                prevExitGate = ExitGate.Seq;
            }

        }


        //  Constructor
        //
        public TaskRunner(MonitorControl mc, TaskDefinition tDef)
        {
            MC = mc; // Save the entry parameters 
            Seq = Interlocked.Increment(ref mc.NextTRunnerSeq); // Get this TaskRunner sequence number
            TskDef = tDef; // Save the reference to the TaskDefinition object
            State = TaskState.Initializing; // This TaskRunner is being initialized
            Name = string.Format("{0}_[{1}-{2}]", tDef.Name, tDef.GetNextRunCount, Seq);  // Generate the TaskRunner Name
            Compile();  // Compile into an execution task/gate structure
        }
    }

}
