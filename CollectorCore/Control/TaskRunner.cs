using System;
using System.Collections.Concurrent;
using System.Collections.Generic;using System.Dynamic;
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
        // Ready, // TaskUnit is now ready to start working
        Running, // Actively working
        Stopping, // TaskUnit has completed, but waiting for the scheduler to acknowledge stop
        Completed, // Task completed, the scheduler can cleanup this TaskRunner
        Errored // Task completed but with an error, follow on tasks do not get scheduled        
    }


    /// <summary>
    /// The TaskRunner class will compile a TaskDefinition into a network of TaskUnitGates and TaskUnitWork objects that define the work and work sequence
    /// required to accomplish the task.  The TaskRunner will execute the defined work.  Once the full work load is complete, the TaskRunner object collection is 
    /// released.
    /// </summary>
    public class TaskRunner
    {
        //
        //  Properties
        //
        //  TaskRunner identity and state information
        //
        public string Name; // Task unit name
        public int Seq { get; private set; } // TaskRunner sequence, 

        public MonitorControl MC { get; private set; }  // Reference to the MonitorControl structure
        public TaskDefinition TskDef; // TaskContext associated with these TaskUnits

        public DateTime CaptureDateTime { get; private set; }  // Date-time of the start of this work task
        public InfoList DefInfoList = null; // the InfoList holding the target list

        //  Execution information
        //
        public TaskState State { get; set; } // TaskRunner active state
        public Thread WorkThread = null;
        public TaskStatus Status = null; // Status record for databaase

        public object TRLock = new object(); // Object used for lock synchronizing
        public ConcurrentQueue<TaskUnit> TUQueue = new ConcurrentQueue<TaskUnit>(); // Queue of TaskUnits ready for immediate execution

        //  Task results
        //
        public TUCounters TotalCounts = new TUCounters();  // Global task counters, updated when individual sub-TaskUnits complete    
        public int TUCompleted = 0; // Number of TaskUnits that have completed work


        //  Compilation properties
        //
        private int _nxtTDQ = 1; // Next TaskDefQuery sequence in this TaskRunner -- Set to zero for each new TaskRunner - Increases by one per TaskDefQuery
        private int _nxtTDQGates = -1; // Used to track phase start/end TaskGates -- Decrements by one -- all less than zero

        public TaskUnit EntryGate { get; private set; }
        public TaskUnit ExitGate { get; private set; }

        public SortedDictionary<int,TaskUnit> TaskUnitList = new SortedDictionary<int, TaskUnit>();  // List of TaskUnits that define this TaskRunner's work

        //
        //  Methods
        //
        public void EnqueueTU(TaskUnit tu)
        {
            TUQueue.Enqueue(tu); // Enqueue a TaskUnit for immediate execution
        }

        public TaskUnit DeQueueTU() 
        {
            TaskUnit tu = null;
            TUQueue.TryDequeue(out tu); // Remove a TaskUnit from the execution queue
            if ((tu != null) && (tu.State != TaskUnitState.Starting))
                throw new ApplicationException("TaskUnit is not in Starting state");
            return tu; // Return it to the user
        }


        /// <summary>
        /// Prepare the TaskRunner object for execution, then pass control to the task hierarchy execution
        /// </summary>
        public void ExecuteTaskRunner(MonitorControl mc)
        {
            //  Perform checks to make sure this object is ready for execution
            //
            if (TskDef.ActiveTasks.Count > 0)
                throw new ApplicationException(string.Format("A TaskRunner is already active"));
            if (State != TaskState.Initializing)
                throw new ApplicationException("TaskRunner must be in Initializing state to ExecuteTaskRunner");

            //  Perform last minute preparations
            //
            Seq = Interlocked.Increment(ref mc.NextTRunnerSeq); // Get this TaskRunner sequence number

            TskDef.StartTime = DateTime.Now; // Record task start time
            TskDef.NextStartTime = TskDef.StartTime + TskDef.CnfTaskWork.Schedule.Repeat; // Set the next time for this task
            TskDef.ActiveTasks.AddOrUpdate(GetHashCode(), this, (key, value) => this); // Add this TaskRunner to the active list
            Status = RepCache.CreateTaskStatus(mc.MConfig.Name, TskDef, this, TskDef.StartTime, null);

            //  Prepare the default input DataTable based on the scheduled task definition
            //
            DefInfoList = InfoList.CreateInfoList(MC, TskDef.Name, TskDef.InfoListName);

            lock (MC.MCDbConn.RepDbLock)
            {
                DefInfoList.FillValueCollection(MC.MCDbConn);
            }

            //  All preparations are done, fire off the TaskRunner
            //   
            State = TaskState.Pending;  // Ready to Execute
            if (MC.MConfig.MaxSchedulerThreads == 0 || true)
                ExecuteTaskUnits(); // No extra scheduler threads - run inline
            else
            {
                if (WorkThread != null)
                    throw new ApplicationException("Workthread property must be null");
                WorkThread = new Thread(ExecuteTaskUnits);
                WorkThread.IsBackground = true;
                WorkThread.Start();
            }
        }


        /// <summary>
        /// Execute the TaskUnits in the proper hierarchical sequence.
        /// </summary>
        public void ExecuteTaskUnits()
        {
            CaptureDateTime = DateTime.Now;

            State = TaskState.Running; // Mark TaskRunner as ready to execute
            EntryGate.TaskUnitExecute(); //Enqueue the very first TaskUnit in the task compilation

            for (TaskUnit tskU = DeQueueTU(); tskU != null; tskU = DeQueueTU())
            {
                // TaskUnit tuCopy = curTU;
                //TODO: Run the Query

                if (tskU.TDStep != null)
                {
                    tskU.TaskUnitSubmitRequests();

                    //List<PreLoadValueCollectionItem> preLoadedValues = new List<PreLoadValueCollectionItem>() {
                    //    new PreLoadValueCollectionItem(){ Name = "[MC]", RowList = this.MC.VcMonitorControl },
                    //    // new PreLoadValueCollectionItem(){Name="[Task]", RowList=curTU.VcTask},
                    //};
                    //TargetQueryBase curQry = tskU.TDStep.TargetQuery; // Get the TskQueryBase derived object associated with this step

                    ////  Now pass the query to the collection of targets
                    ////
                    //using (DvrGroupList trgtList = new DvrGroupList("[Target]", DefInfoList.ValueCollection))
                    //{
                    //    foreach (List<DvrGroupRow> trgtGrpRows in trgtList.ByGroup(trgtList.ColumnNames.GetRange(0, 1).ToList())) // TODO: add InfoList
                    //    {
                    //        preLoadedValues.Add(new PreLoadValueCollectionItem(){ Name = "[Target]", RowList = trgtGrpRows });
                    //        //string firstGroupKey = trgtList.ColumnNames[0];

                    //        TargetBase curTrgt = curQry.GetTarget(trgtGrpRows, null); // Get the TargetBase object for the destination

                    //        using (TextSubstitution tsubQuery = new TextSubstitution(MC, curQry.CnfQuery.QueryText, preLoadedValues))
                    //        {
                    //            tsubQuery.Generate(qryStr =>
                    //                                   {
                    //                                   TargetRequest tReq = new TargetRequest(tskU, curTrgt, qryStr, CaptureDateTime);
                    //                                   tskU.Counts.CountNewTargets();
                    //                                   curQry.SubmitRequest(tReq);
                    //                                   });
                    //        }

                    //        preLoadedValues.RemoveAt(preLoadedValues.Count - 1); // Remove the last entry "[Target]"
                    //    }
                    //}
                }

                tskU.Counts.Close();

                //tskU.TaskUnitCompleted(); 
            }

            if (TUCompleted != TaskUnitList.Count)
                throw new ApplicationException("Completion count is different from task count");
        }


        ////  
        ////  Build the TargetRequest object and submit it to the target for processing
        ////
        //public void InitiateQueryToTarget(TaskUnit tskU, TargetBase trgt, string qrySourceStr, DateTime captureTime)
        //{
        //    TargetRequest tReq = new TargetRequest(tskU, trgt, qrySourceStr, captureTime);
 
        //    tskU.Counts.CountNewSubmit();  // Add to the queued submission count
        //    tReq.Target.SubmitQuery(tReq); // Submit this query to the correct TargetBase queue
        //}


        //  
        //  Compile -- Compile the TaskDefinition queries into a TaskUnit/TaskGate structure for execution
        //
        private void Compile()
        {
            int nxtGateSeq = -1; // Next sequence for entry / exit TaskGate
            TaskUnit prevExitGate = null;
            TaskUnit firstGate = null;
            TaskUnit lastGate = null;

            EntryGate = null;   // Set TaskRunner entry/exit gate references to null
            ExitGate = null;

            //  Interate for each execution phase required in this task
            //
            foreach (TaskPhase curPhase in TskDef.PhaseTaskStepList.Select(p => p.Key).Distinct()
                .OrderBy(p => p)) // Loop once per phase
            {
                //  Create a TaskUnit for each task in this phase
                //
                foreach (TaskDefinitionStep tdq in TskDef.PhaseTaskStepList[curPhase].Values)
                {
                    TaskUnit tuTdq = new TaskUnit(this, tdq, tdq.Seq);
                    TaskUnitList.Add(tdq.Seq, tuTdq);
                }

                IEnumerable<IGrouping<int, TaskDefinitionStep>> grpTdqByOrder =
                    TskDef.PhaseTaskStepList[curPhase].Values
                        .GroupBy(tdq => tdq.TCnfQuery.Order); // Group phase TDQ by ORDER
                foreach (IGrouping<int, TaskDefinitionStep> kvPOrdTqd in grpTdqByOrder.OrderBy(pq => pq.Key)
                ) // Loop through each ORDER value
                {
                    Action<int, int> setTaskLinks = (preTask, pstTask) =>
                    {
                        TaskUnitList[preTask].SucceedingGates.Add(pstTask, TaskUnitList[pstTask]);
                        TaskUnitList[pstTask].PrecedingGates.Add(preTask, TaskUnitList[preTask]);
                    };

                    firstGate = new TaskUnit(this, null, nxtGateSeq--); // Create this phase's entry gate
                    TaskUnitList.Add(firstGate.Seq, firstGate);

                    if (EntryGate == null)
                        EntryGate = firstGate;  // Save the index of the very first TaskUnit

                    if (prevExitGate != null)
                        setTaskLinks(prevExitGate.Seq, firstGate.Seq);

                    lastGate = new TaskUnit(this, null, nxtGateSeq--); // Create exit gate now
                    TaskUnitList.Add(lastGate.Seq, lastGate);
                    ExitGate = lastGate;  // Save the index of the very last gate
                    prevExitGate = lastGate;

                    //  Link the preceeding and succeeding tasks to the current task
                    //
                    foreach (TaskDefinitionStep tdq in kvPOrdTqd)
                    {
                        TaskUnit tuTdq = TaskUnitList[tdq.Seq];

                        if (tdq.PreQuelTDQ.Count > 0)
                        {
                            foreach (int prqIdx in tdq.PreQuelTDQ.Keys)
                                setTaskLinks(prqIdx, tdq.Seq);
                        }
                        else
                            setTaskLinks(firstGate.Seq, tdq.Seq);

                        if (tdq.SequelTDQ.Count > 0)
                        {
                            foreach (int sqlIdx in tdq.SequelTDQ.Keys)
                                setTaskLinks(tdq.Seq, sqlIdx);
                        }
                        else
                            setTaskLinks(tdq.Seq, lastGate.Seq);
                    }
                }
            }

        }


        //  Constructor
        //
        public TaskRunner(MonitorControl mc, TaskDefinition tskDef)
        {
            MC = mc; // Save the entry parameters 
            TskDef = tskDef; // Save the reference to the TaskDefinition object
            State = TaskState.Initializing; // This TaskRunner is being initialized
            Name = string.Format("{0}_[{1}]", tskDef.Name, Seq);  // Generate the TaskRunner Name
            Compile();  // Compile into an execution task/gate structure
        }
    }

}
