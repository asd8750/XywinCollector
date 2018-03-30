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
    public enum TaskRunnerState
    {
        Initializing = 0, // Initial state of a task
        Pending, // Initialized and waiting for a preceeding TaskUnit to complete
        Throttled, // Waiting for a open execution slot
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

        public MonitorControl MC { get; private set; } // Reference to the MonitorControl structure
        public TaskDefinition TDef; // TaskContext associated with these TaskUnits
        public TaskRequestPath RequestPath = null;

        public DateTime CaptureDateTime { get; private set; } // Date-time of the start of this work task
        public InfoList DefInfoList = null; // the InfoList holding the target list

        //  Execution information
        //
        public TaskRunnerState RunnerState { get; set; } // TaskRunner active state

        public Thread WorkThread = null;
        public TaskStatus Status = null; // Status record for databaase
        private WorkTimer TRTimer = null; // Used for timing purposes

        public int ActiveTUCount = 0; //Number of active TaskUnits
        public int CompletedTUCount = 0; // Number of TaskUnits that have completed work

        public object TRLock = new object(); // Object used for lock synchronizing
        public ConcurrentQueue<TaskUnit> TUQueue = new ConcurrentQueue<TaskUnit>(); // Queue of TaskUnits ready for immediate execution
        public ConcurrentQueue<TaskUnit> TUQueuePark = new ConcurrentQueue<TaskUnit>(); // Queue of TaskUnits parked until an execution slot is available

        //  Task results
        //
        public TUCounters TotalCounts = new TUCounters(); // Global task counters, updated when individual sub-TaskUnits complete    



        //  Compilation properties
        //
        //private int _nxtTDQ = 1; // Next TaskDefQuery sequence in this TaskRunner -- Set to zero for each new TaskRunner - Increases by one per TaskDefQuery
        //private int _nxtTDQGates = -1; // Used to track phase start/end TaskGates -- Decrements by one -- all less than zero

        public TaskUnit EntryGate { get; private set; }
        public TaskUnit ExitGate { get; private set; }

        public SortedDictionary<int, TaskUnit> TaskUnitList = new SortedDictionary<int, TaskUnit>(); // List of TaskUnits that define this TaskRunner's work

        //
        //  Methods
        //
        public void EnqueueTU(TaskUnit tu, bool parkedTU = false)
        {
            lock (TRLock)
            {
                if (!parkedTU)
                    TUQueue.Enqueue(tu); // Enqueue a TaskUnit for immediate execution
                else
                    TUQueuePark.Enqueue(tu); // Park a TaskUnit until a slot is open
                Monitor.PulseAll(TRLock);
            }
        }

        public TaskUnit DeQueueTU()
        {
            TaskUnit tu = null;
            if (ActiveTUCount < MC.MaxConcurrentTaskUnits)
                if (!TUQueuePark.TryDequeue(out tu)) // Remove a TaskUnit from the parked queue
                {
                    if (!TUQueue.TryDequeue(out tu)) // Remove a TaskUnit from the execution queue
                        return null;
                }

            return tu; // Return it to the user
        }


        /// <summary>
        /// Prepare the TaskRunner object for execution, then pass control to the task hierarchy execution
        /// </summary>
        public void TaskRunnerExecute()
        {
            try
            {
                MC.AddErrorMsg(string.Format("Task Runner Starting: {0}", Name));

                //  Perform checks to make sure this object is ready for execution
                //
                if (TDef.ActiveTasks.Count > 0)
                    throw new ApplicationException(string.Format("A TaskRunner is already active"));
                TDef.ActiveTasks.AddOrUpdate(this.Seq,
                    this,
                    (key, value) => value); // Add to the Active TRunner list for this task

                if (RunnerState != TaskRunnerState.Initializing)
                    throw new ApplicationException("TaskRunner must be in Initializing state to ExecuteTaskRunner");

                //  Perform last minute preparations
                //

                TDef.StartTime = DateTime.Now; // Record task start time
                TDef.NextStartTime = TDef.StartTime + TDef.CnfTaskWork.Schedule.Repeat; // Set the next time for this task
                TDef.ActiveTasks.AddOrUpdate(GetHashCode(), this, (key, value) => this); // Add this TaskRunner to the active list
                Status = RepCache.CreateTaskStatus(MC.MConfig.Name, TDef, this, TDef.StartTime, null);

                //  Prepare the default input DataTable based on the scheduled task definition
                //
                DefInfoList = InfoList.CreateInfoList(MC, TDef.Name, TDef.InfoListName);

                //lock (MC.MCDbConn.RepDbLock)
                //{
                //    DefInfoList.FillValueCollection(MC.MCDbConn);
                //}

                //lock (null)
                {
                    using (RepProviderBase repConn = RepProviderBase.LoadRepProvider(MC))
                    {
                        DefInfoList.FillValueCollection(repConn);
                    }
                }

                //  All preparations are done, fire off the TaskRunner
                //   
                RunnerState = TaskRunnerState.Pending; // Ready to Execute

                if (!MC.DefinedRequestPaths.ContainsKey(TDef.CnfTask.RequestPathName))
                    throw new ApplicationException(string.Format("Unknown TaskRequestPath name; {0}", TDef.CnfTask.RequestPathName));
                RequestPath = MC.DefinedRequestPaths[TDef.CnfTask.RequestPathName];

                if (MC.MConfig.MaxSchedulerThreads == 0) //  || true)
                    TaskRunnerRunLoop(); // No extra scheduler threads - run inline
                else
                {
                    if (WorkThread != null)
                        throw new ApplicationException("Workthread property must be null");
                    WorkThread = new Thread(TaskRunnerRunLoop){ IsBackground = true };
                    TDef.ActiveTasks.AddOrUpdate(Seq, this, (key, oldValue) => oldValue);
                    WorkThread.Start();
                }
            }

            catch (Exception ex)
            {
                SerializableException srlEx = new SerializableException(ex);
                Status.Exception = srlEx.SerializedXML; // Place the exception information into the task status record
                Status.Status = 99; // Non-zero is failure

                RunnerState = TaskRunnerState.Stopping; // Something bad happened!
                MC.AddErrorMsg(string.Format("Task Runner Exception: {0}", Name));
                MC.LogException(ex);
            }
        }



        /// <summary>
        /// Execute the TaskRunner/TaskUnits in the proper hierarchical sequence.
        /// </summary>
        public void TaskRunnerRunLoop()
        {
            CaptureDateTime = DateTime.Now;

            RunnerState = TaskRunnerState.Running; // Mark TaskRunner as ready to execute
            EntryGate.TaskUnitToQueue(); //Enqueue the very first TaskUnit in the task compilation

            TRTimer = new WorkTimer(MC,
                obj =>
                    {
                    lock (TRLock)
                    {
                        Monitor.PulseAll(TRLock);
                    }
                    },
                100, // Initial delay before event (ms)
                100 // Delay between events (ms)
            );


            while (CompletedTUCount < TaskUnitList.Count)
            {
                TaskUnit tskU = null;
                while ((tskU = DeQueueTU()) != null)
                {
                    switch (tskU.State)
                    {
                        case TaskUnitState.Ready:
                            if (ActiveTUCount < MC.MaxConcurrentTaskUnits)
                            {
                                tskU.TaskUnitExecute(); // Execute the dequeued TaskUnit
                            }
                            else
                                EnqueueTU(tskU, true); // Park this TaskUnit
                            break;

                        case TaskUnitState.Stopping:
                            tskU.TaskUnitCompleted(); // Perform TaskUnit execution cleanup 
                            Interlocked.Increment(ref CompletedTUCount); // Increment the completed TaskUnit Count
                            break;

                        default:
                            throw new ApplicationException("TaskRunner:EnqueueTU - Not in Ready/Stopping state");
                    }
                }

                lock (TRLock)
                {
                    Monitor.Wait(TRLock); // Sleep until work is queued
                    Monitor.PulseAll(TRLock);
                }
            }

            //  Cleanup and stop this thread
            //
            TRTimer.Stop(); // Stop the quantum timer
            RunnerState = TaskRunnerState.Stopping; // Mark this TaskRunner as Stopping
        }


        public void TaskRunnerCompletion()
        {
            Status.EndTime = DateTime.Now; // Add the completion time to the task logging record
            RepCache.SubmitChanges();

            RunnerState = TaskRunnerState.Completed; // Mark as completed

            MC.AddErrorMsg(string.Format("Task Runner Completed: {0}", Name));
        }


        //  
        //  Compile -- Compile the TaskDefinition queries into a TaskUnit/TaskGate structure for execution
        //
        private void Compile()
        {
            int nxtGateSeq = -1; // Next sequence for entry / exit TaskGate
            TaskUnit prevExitGate = null;
            TaskUnit firstGate = null;
            TaskUnit lastGate = null;

            EntryGate = null; // Set TaskRunner entry/exit gate references to null
            ExitGate = null;

            //  Interate for each execution phase required in this task
            //
            foreach (TaskPhase curPhase in TDef.PhaseTaskStepList
                                               .Select(p => p.Key)
                                               .Distinct()
                                               .OrderBy(p => p)) // Loop once per phase
            {
                //  Create a TaskUnit for each task in this phase
                //
                foreach (TaskDefinitionStep tdq in TDef.PhaseTaskStepList[curPhase].Values)
                {
                    TaskUnit tuTdq = new TaskUnit(this, tdq, tdq.Seq);
                    TaskUnitList.Add(tdq.Seq, tuTdq);
                }

                IEnumerable<IGrouping<int, TaskDefinitionStep>> grpTdqByOrder =
                    TDef.PhaseTaskStepList[curPhase].Values
                        .GroupBy(tdq => tdq.TCnfQuery.Order); // Group phase TDQ by ORDER

                // Loop through each ORDER value
                foreach (IGrouping<int, TaskDefinitionStep> kvPOrdTqd in grpTdqByOrder.OrderBy(pq => pq.Key))          
                {
                    void SetTaskLinks(int preTask, int pstTask)
                    {
                        TaskUnitList[preTask].SucceedingGates.Add(pstTask, TaskUnitList[pstTask]);
                        TaskUnitList[pstTask].PrecedingGates.Add(preTask, TaskUnitList[preTask]);
                    }

                    firstGate = new TaskUnit(this, null, nxtGateSeq--); // Create this phase's entry gate
                    TaskUnitList.Add(firstGate.CompileSeq, firstGate);

                    if (EntryGate == null)
                        EntryGate = firstGate; // Save the index of the very first TaskUnit

                    if (prevExitGate != null)
                        SetTaskLinks(prevExitGate.CompileSeq, firstGate.CompileSeq);

                    lastGate = new TaskUnit(this, null, nxtGateSeq--); // Create exit gate now
                    TaskUnitList.Add(lastGate.CompileSeq, lastGate);
                    ExitGate = lastGate; // Save the index of the very last gate
                    prevExitGate = lastGate;

                    //  Link the preceeding and succeeding tasks to the current task
                    //
                    foreach (TaskDefinitionStep tdq in kvPOrdTqd)
                    {
                        TaskUnit tuTdq = TaskUnitList[tdq.Seq];

                        //  Set prior/successor links
                        //
                        if (tdq.PreQuelTDQ.Count > 0)
                        {
                            foreach (int prqIdx in tdq.PreQuelTDQ.Keys)
                                SetTaskLinks(prqIdx, tdq.Seq);
                        }
                        else
                            SetTaskLinks(firstGate.CompileSeq, tdq.Seq);

                        if (tdq.SequelTDQ.Count > 0)
                        {
                            foreach (int sqlIdx in tdq.SequelTDQ.Keys)
                                SetTaskLinks(tdq.Seq, sqlIdx);
                        }
                        else
                            SetTaskLinks(tdq.Seq, lastGate.CompileSeq);

                        //  List any table Names
                        //
                        TDef.TaskUnit2TableName.Add(tuTdq.CnfQry.Name, tuTdq.RepTableDef.FullTableName);
                    }
                }
            }

        }


        //  Constructor
        //
        public TaskRunner(MonitorControl mc, TaskDefinition tskDef)
        {
            MC = mc; // Save the entry parameters 
            TDef = tskDef; // Save the reference to the TaskDefinition object
            RunnerState = TaskRunnerState.Initializing; // This TaskRunner is being initialized
            Name = string.Format("{0}_[{1}]", tskDef.Name, Seq); // Generate the TaskRunner Name
            Seq = Interlocked.Increment(ref MC.NextTRunnerSeq); // Get this TaskRunner sequence number
            Compile(); // Compile into an execution task/gate structure
        }
    }

}
