using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Dynamic;
using System.Linq;
using System.Threading;
using System.Web.UI.HtmlControls;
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
    /// Task Counters  -- Used at both the task unit and task unit controller level 
    /// </summary>
    public class TUCounters
    {
        protected object CLock = new object(); // Object lock

        public bool IsOpen { get; set; } // If true, these counters are still updateable

        public int CountQueued = 0; // Number of commands queued for target submission
        public int CountSubmitted = 0; // Total queries submitted
        public int CountCompleted = 0; // Total queries completed (success or fail)
        public int CountErrored = 0; // Number of queries that returned errors
        public int CountEmpty = 0; // Number of queries that did not return data
        public Int64 CountRows = 0; // Number of rows returned

        public int TotalActiveCount 
        {
            get { return CountSubmitted - CountCompleted; } // Number of active submissions
        }

        public void CountNewSubmit()
        {
            if (!IsOpen)
                throw new ApplicationException("Cannot submit - Counter block is closed");
            else
                lock (CLock)
                {
                    ++CountSubmitted; // Increment open request count
                }
        }

        public void CountCompletion(bool isSuccessful, Int64 rowsReturned)
        {
            lock (CLock)
            {
                if (CountCompleted >= CountSubmitted)
                    throw new ApplicationException("CountComplete already equals CountSubmitted");
                if (!isSuccessful) ++CountErrored; // Count as error if not successful
                if (rowsReturned == 0) ++CountEmpty; // Add to empty count if no rows returned
                CountRows += rowsReturned; // Add to total row count
                ++CountCompleted; // Add to completion count
            }
        }

        public void CombineCounters(TUCounters newCounters)
        {
            if (newCounters.IsOpen)
                throw new ApplicationException("Counter block being combined is still open");
            if (newCounters.CountSubmitted != newCounters.CountCompleted)
                throw new ApplicationException("CountSubmitted not equal to CountCompleted");

            lock (CLock)
            {
                CountSubmitted += newCounters.CountSubmitted;
                CountCompleted += newCounters.CountCompleted;
                CountErrored += newCounters.CountErrored;
                CountEmpty += newCounters.CountEmpty;
                CountRows += newCounters.CountRows;
            }
        }

        public void Close() 
        {
            IsOpen = false; // Mark this counter closed
        }

        public TUCounters()
        {
            IsOpen = true;
        }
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
        public TaskState State { get; set; } // TaskRunner active state
        public int Seq { get; private set; } // TaskRunner sequence, 

        public TaskDefinition TDef; // TaskContext associated with these TaskUnits
        public MonitorControl MC { get; private set; }  // Reference to the MonitorControl structure

 
        //  Execution information
        //
        public object TRLock = new object(); // Object used for lock synchronizing
        public Thread WorkThread = null;
        public TaskStatus Status = null; // Status record for databaase
        public TUCounters TotalCounts = new TUCounters();  // Global task counters, updated when individual sub-TaskUnits complete    

        public InfoList DefInfoList = null; // the InfoList holding the target list
        public int CompletionCount = 0; // Number of TaskUnits that have completed work

        public DateTime CaptureDateTime { get; private set; }

        public ConcurrentQueue<TaskUnit> TUQueue = new ConcurrentQueue<TaskUnit>(); // Queue of TaskUnits ready for immediate execution


        //  Compilation properties
        //
        private int _nxtTDQ = 1; // Next TaskDefQuery sequence in this TaskRunner -- Set to zero for each new TaskRunner - Increases by one per TaskDefQuery
        private int _nxtTDQGates = -1; // Used to track phase start/end TaskGates -- Decrements by one -- all less than zero
        public TaskUnit EntryGate { get; private set; }
        public TaskUnit ExitGate { get; private set; }

        public SortedDictionary<int,TaskUnit> TaskUnitList = new SortedDictionary<int, TaskUnit>();  // List of TaskUnits that define this TaskRunner's work

        //public int GetNextTDQSeqGates => _nxtTDQGates--;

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
            return tu; // Return it to the user
        }


        /// <summary>
        /// Prepare the TaskRunner object for execution, then pass control to the task hierarchy execution
        /// </summary>
        public void ExecuteTaskRunner(MonitorControl mc)
        {
            //  Perform checks to make sure this object is ready for execution
            //
            if (TDef.ActiveTasks.Count > 0)
                throw new ApplicationException(string.Format("A TaskRunner is already active"));
            if (State != TaskState.Initializing)
                throw new ApplicationException("TaskRunner must be in Initializing state to ExecuteTaskRunner");

            //  Perform last minute preparations
            //
            Seq = Interlocked.Increment(ref mc.NextTRunnerSeq); // Get this TaskRunner sequence number

            TDef.StartTime = DateTime.Now; // Record task start time
            TDef.NextStartTime = TDef.StartTime + TDef.CnfTaskWork.Schedule.Repeat; // Set the next time for this task
            TDef.ActiveTasks.AddOrUpdate(GetHashCode(), this, (key, value) => this); // Add this TaskRunner to the active list
            Status = RepCache.CreateTaskStatus(mc.MConfig.Name, TDef, this, TDef.StartTime, null);

            CaptureDateTime = DateTime.Now;

            //  Prepare the default input DataTable based on the scheduled task definition
            //
            DefInfoList = InfoList.CreateInfoList(MC, TDef.Name, TDef.InfoListName);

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
            State = TaskState.Running; // Mark as ready to execute
            EntryGate.ExecuteStart(); //Enqueue the very first TaskUnit in the task compilation
            

            for (TaskUnit curTU = DeQueueTU(); curTU != null; curTU = DeQueueTU())
            {
               // TaskUnit tuCopy = curTU;

                //TODO: Run the Query

                if (curTU.TDStep != null)
                {

                    List<PreLoadValueCollectionItem> preLoadedValues = new List<PreLoadValueCollectionItem>()
                    {
                        new PreLoadValueCollectionItem(){Name="[MC]", RowList=this.MC.VcMonitorControl},
                       // new PreLoadValueCollectionItem(){Name="[Task]", RowList=curTU.VcTask},
                       // new PreLoadValueCollectionItem(){Name="[Target]",RowList=trgtGrpRows}
                    };

                    TargetQueryBase curQry = curTU.TDStep.TargetQuery; // Get the TskQueryBase derived object associated with this step

                    //  Now pass the query to the collection of targets
                    //
                    //DataTable vtrgtList = defInfoList.ValueCollection;
                    using (DvrGroupList trgtList = new DvrGroupList("[Target]", DefInfoList.ValueCollection))
                    {
                        foreach (List<DvrGroupRow> trgtGrpRows in trgtList.ByGroup(trgtList.ColumnNames.GetRange(0, 1).ToList()))  // TODO: add InfoList
                        {
                            preLoadedValues.Add(new PreLoadValueCollectionItem() { Name = "[Target]", RowList = trgtGrpRows });
                            string firstGroupKey = trgtList.ColumnNames[0];

                            TargetBase curTrgt = curQry.GetTarget(trgtGrpRows,null); // Get the TargetBase object for the destination

                            curQry.SubmitQuery(curTU, null, this.CaptureDateTime,trgtGrpRows);  // Submit this action to the target

                            using (TextSubstitution tsubQuery = new TextSubstitution(null /*tuBase.MC */, curQry.CnfQuery.QueryText, preLoadedValues)) //TODO:
                            {
                                tsubQuery.Generate(qryStr => { InitiateQueryToTarget(curTU, curTrgt, qryStr, this.CaptureDateTime); });
                            }

                            //trgt.SubmitQuery(this, tuCopy, trgtGrpRows, CaptureDateTime);
                            //TargetQueryBase trgtQry = trgt.GetTargetQueryObj();  //TODO: Write method
                            //trgtQry.SubmitQuery(tuCopy, CaptureDateTime, trgtGrpRows); //TODO: write method
                            //trgtQry.SubmitQuery(tuCopy, trgt, CaptureDateTime, trgtGrpRows);
                        }
                    }
                }

                curTU.Counts.Close();

                curTU.ExecuteFinish();
            }

            if (CompletionCount != TaskUnitList.Count)
                throw new ApplicationException("Completion count is different from task count");
        }


        //  
        //  Build the TargetRequest object and submit it to the target for processing
        //
        public void InitiateQueryToTarget(TaskUnit tskU, TargetBase trgt, string qrySourceStr, DateTime captureTime)
        {
            TargetRequest tReq = new TargetRequest(tskU, trgt, qrySourceStr, captureTime);

            Interlocked.Increment(ref tskU.Counts.CountSubmitted);

            //TaskTargetQueryContext ttqCtx = tuBase.ActiveRequestsByQuery.AddOrUpdate(this,
            //    new TaskTargetQueryContext(),
            //    (trgtQry, tqCtx) => tqCtx);

            //Interlocked.Increment(ref ttqCtx.CountActive);
            //Interlocked.Increment(ref ttqCtx.CountSubmitted);

            tReq.Target.SubmitQuery(tReq);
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

            EntryGate = null;   // Set TaskRunner entry/exit gate references to null
            ExitGate = null;

            //  Interate for each execution phase required in this task
            //
            foreach (TaskPhase curPhase in TDef.PhaseTaskStepList.Select(p => p.Key).Distinct()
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
        public TaskRunner(MonitorControl mc, TaskDefinition tDef)
        {
            MC = mc; // Save the entry parameters 
            TDef = tDef; // Save the reference to the TaskDefinition object
            State = TaskState.Initializing; // This TaskRunner is being initialized
            Name = string.Format("{0}_[{1}]", tDef.Name, Seq);  // Generate the TaskRunner Name
            Compile();  // Compile into an execution task/gate structure
        }
    }

}
