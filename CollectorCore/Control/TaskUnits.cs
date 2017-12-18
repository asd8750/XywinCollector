using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

namespace CollectorCore
{

    /// <summary>
    /// Life cycle steps for a TaskUnit
    /// </summary>
    public enum TaskUnitState
    {
        Pending = 0, // Waiting for preceding steps to be completed
        --Initializing, // This step is being prepared to execute ASAP
        Starting, // TaskUnit activated and is preparing to do work
        Running, // Activities have been queued, waiting for completion
        Stopping, // TaskUnit activities have completed, cleaning up before passing control to the next task unit
        Completed, // Task completed
        Errored // Task completed but with an error, follow on tasks do not get scheduled        
    }


    //public class TaskUnitComparer : IComparer<TaskUnit>
    //{
    //    public int Compare(TaskUnit a, TaskUnit b)
    //    { return a.Seq.CompareTo(b.Seq); }
    //}


    /// <summary>
    /// TaskUnit is the basic task block that will be scheduled and executed by the TaskScheduler.
    /// </summary>
    public class TaskUnit
    {

        //  Properties
        //
        protected object TULock = new object(); // Object lock

        public string Name { get; protected set; } // Task unit name
        public int Seq { get; } // Sequence # set when this gate/work unit when execution starts.  Used to prioritize work in Target queue 

        public TaskRunner TRun { get; protected set; } // Reference to the main TaskUnit control instance managing this task
        public TaskDefinitionStep TDStep { get; protected set; } // Reference to the associated TaskDefinitionStep or null for entry / exit gate

        public ConfigQuery CnfQry { get; private set; } // Direct reference to the base query


        //  Execution Properties
        //
        public TaskUnitState State { get; protected set; } // Current scheduling status of this task unit

        public readonly TUCounters Counts; // Counters for work accomplished by this TaskUnit

        public SortedList<int, TaskUnit> PrecedingGates = new SortedList<int, TaskUnit>(); // Indexes of preceeding gates -- index, task complete flag
        public SortedList<int, TaskUnit> SucceedingGates = new SortedList<int, TaskUnit>(); // Indexes of succeeding gates -- index

        public int PrecedingCompletionCount = 0; // Number of preceding tasks completed

        //  Methods
        //
        public void ExecuteStart()
        {
            //  Make a note that the preceding TaskUnit has completed
            //
            lock (TRun.TRLock)
            {
                if (PrecedingCompletionCount == PrecedingGates.Count)
                {
                    if (State == TaskUnitState.Pending)
                    {
                        State = TaskUnitState.Starting; // Mark this task as starting
                        TRun.EnqueueTU(this); //  All preceding tasks are complete, queue this TaskUnit for immediate execution
                    }
                }
            }
        }


        public void ExecuteFinish()
        {
            bool FlgCompleted = false;
            lock (TRun.TRLock)
            {
                if (FlgCompleted = (State == TaskUnitState.Running))
                {
                    State = TaskUnitState.Stopping;
                }
            }

            if (FlgCompleted)
            {
                //  Record this tasks results
                //
                TRun.TotalCounts.CombineCounters(Counts); // Add our counts to the full TaskRunner

                //  After executing our associated query, kick off all suceeding TaskUnits
                //
                foreach (TaskUnit nxtTU in SucceedingGates.Values)
                {
                    if (nxtTU.PrecedingGates.ContainsKey(Seq))
                    {
                        int cmplCnt = Interlocked.Increment(ref nxtTU.PrecedingCompletionCount); // Increment th next task's preceding task completion count

                        if (cmplCnt > nxtTU.PrecedingGates.Count) // Did we exceed the max?
                            throw new ApplicationException("Incremented PrecedingCompletionCount too high");
                    }
                    else
                    {
                        throw new ApplicationException("Cannot find precedingTU in our PrecedingGates collection");
                    }
                    nxtTU.ExecuteStart(); // Fire off the next task if it is ready
                }

                Interlocked.Increment(ref TRun.TUCompleted); // Count this TaskUnit completed
                State = TaskUnitState.Completed;
            }

        }



        //  Constructors
        //
        public TaskUnit(TaskRunner tRun, TaskDefinitionStep tdStep, int seq)
        {
            TRun = tRun;
            TDStep = tdStep;
            CnfQry = tdStep?.TCnfQuery; // Copy the query reference to this object
            Seq = seq; // Sequence not set until actual execution begins
            State = TaskUnitState.Pending;
            Counts = new TUCounters();

            if (tdStep != null)
            {
                foreach (KeyValuePair<int, TaskDefinitionStep> kvp in tdStep.PreQuelTDQ)
                {
                    PrecedingGates.Add(kvp.Key, null);
                }
                foreach (KeyValuePair<int, TaskDefinitionStep> kvp in tdStep.SequelTDQ)
                {
                    SucceedingGates.Add(kvp.Key, null);
                }
            }
        }
    }


    ///// <summary>
    ///// TaskUnit -- A unit of work performed by the task.  One query running within a single phase.
    ///// </summary>
    //public class TaskUnitWork : TaskUnitBase
    //{
    //    public TaskDefQuery TDefQry { get; protected set; }

    //    public int GatePreceding = null;
    //    public TaskUnitGate GateFollowing = null;

    //    //public override void ProcessTaskUnit()
    //    //{
    //    //    State = TaskState.Running;

    //    //    // Call the ProcessTaskWorker(this)
    //    //    // Mark completed
    //    //    // Wait for work here?
    //    //}


    //    /// <summary>
    //    /// This method is invoked when each query is submitted to a Target
    //    /// </summary>
    //    public void CountWorkStart()
    //    {
    //        //lock (TULock)
    //        {
    //            if (Counts.Open)
    //                Counts.CountSubmitted++;  // Increment the work started counter
    //            else
    //                throw new ApplicationException("Attempt to incement CountSubmitted after task is closed");
    //        }
    //    }

    //    //public override void MarkComplete(TaskUnitBase taskCompleted)
    //    //{
    //    //    State = TaskState.Completed;
    //    //    TrCtl.MarkTaskUnitComplete(this); // Have the controller perform the completion tasks.
    //    //    //NextGates.ForEach(ng => { ng.MarkComplete(this); });
    //    //    //NextGate.MarkComplete(this); // Mark this task complete in the following gate
    //    //}

    //    public TaskUnitWork(TaskRunner tuCtl, string name, ConfigQuery cnfQuery, TaskPhase phase) : base(tuCtl, name)
    //    {
    //        Phase = phase;  // Save this query's phase name
    //        TaskQuery = cnfQuery;
    //    }
    //}


    /// <summary>
    /// This TaskUnit prevents the scheduler from executing TasksAfter until all preceeding tasks are completed.
    /// </summary>
    //public class TaskUnitGate : TaskUnitBase
    //{
    //    public int CompletedCount = 0;   // Number of preceeding tasks completed
    //    public List<TaskUnitWork> TasksPreceding = new List<TaskUnitWork>();
    //    public List<TaskUnitWork> TasksFollowing = new List<TaskUnitWork>(); 

    //    //public override void ProcessTaskUnit()
    //    //{
    //    //    foreach (TaskUnitBase tUnit in TasksFollowing)
    //    //    {
    //    //        //TUCtl.ScheduleTaskUnit(tUnit);
    //    //    }
    //    //}


    //    //public override void MarkComplete(TaskUnitBase taskCompleted)
    //    //{
    //    //    //lock (TULock) 
    //    //    {
    //    //        // Transfer the task count to the gate

    //    //        /*
    //    //        ++CompletedCount; // Add to the completion count
    //    //        if (CompletedCount > TasksBefore.Count)
    //    //            throw new ApplicationException("TaskUnitGate; Negative CompletedCount");
    //    //        else if (CompletedCount == TasksBefore.Count)
    //    //        {
    //    //            Status = TaskState.Completed;
    //    //            TUCtl.ScheduleTaskUnit(this);  // Mark this task completed
    //    //        }
    //    //         */
    //    //    }
    //    //}

    //    public TaskUnitGate(TaskRunner tuCtl, string name) : base(tuCtl, name) { }
    //}

}
