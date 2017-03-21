using System;
using System.Collections.Generic;

using CollectorCore;

namespace CollectorCore
{

    /// <summary>
    /// TaskUnitBase is the basic task block that will be scheduled and executed by the TaskScheduler.
    /// The TaskUnitBase class will not be used directly.  Derived classes will perform all actual task work.
    /// </summary>
    public class TaskUnitBase
    {
        //protected object TULock = new object();
        public string Name { get; protected set; } // Task unit name
        public int Seq { private set; get; }
        
        //public TaskRunner TUCtl { get; protected set; } // Reference to the main TaskUnit control instance managing this task
        public TaskState State { get; protected set; } // Current scheduling status of this task unit

        public readonly TUCounters Counts; // Counters for work accomplished by this TaskUnit

        //  Properties
        //
        //public virtual TaskState ChangeStatus(TaskState newStatus)
        //{
        //    switch (newStatus)
        //    {
        //        case TaskState.Pending:
        //            break;

        //        case TaskState.Ready:
        //            break;

        //        case TaskState.Running:
        //            break;

        //        case TaskState.Stopping:
        //            break;

        //        case TaskState.Completed:
        //            MarkComplete(this); // Mark this complete
        //            break;
        //    }

        //    State = newStatus;
        //    return State;
        //}


        //  Methods
        //
        public virtual void ProcessTaskUnit()
        {
            if (State != TaskState.Ready)
                throw new ApplicationException("TaskUnit - ProcessTask invoked when not in ready state");
        }


        public virtual void MarkComplete(TaskUnitBase tskUnit)
        {
            throw new ApplicationException("Method not implemented");
        }


        public void CountWorkStarted()
        {
            //lock (TULock)
            //{
            //    ; //if ()
            //}
        }

        /// <summary>
        /// This method is invoked after a result from a query is completely processed
        /// </summary>
        /// <param name="flgSucceeded">True if the query is successful</param>
        /// <param name="rowCount">Number of rows returned by a successful query</param>
        public void CountWorkCompleted(bool flgSucceeded, int rowCount)
        {
            // (TULock)
            {
                Counts.CountCompleted++;
                if (flgSucceeded)
                {
                    if (rowCount > 0)
                    {
                        Counts.CountRows += rowCount;
                    }
                    else
                    {
                        Counts.CountEmpty++;
                    }
                }
                else
                {
                    Counts.CountErrored++;
                }
                if (Counts.CountActive == 0)
                {
                    // Pulse the waiting TaskUnit
                }
            }
        }


        //  Constructors
        //
        public TaskUnitBase(TaskRunner tuCtl, string name)
        {
            TUCtl = tuCtl;
            Seq = TUCtl.NextTaskSeq;
            Name = name;
            State = TaskState.Initializing;
            Counts = new TUCounters();
        }
    }


    /// <summary>
    /// TaskUnit -- A unit of work performed by the task.  One query running within a single phase.
    /// </summary>
    public class TaskUnitQuery : TaskUnitBase
    {
        public ConfigQuery TaskQuery;
        public TaskPhase Phase;

        public TaskUnitGate GatePreceding = null;
        public TaskUnitGate GateFollowing = null;

        public override void ProcessTaskUnit()
        {
            State = TaskState.Running;

            // Call the ProcessTaskWorker(this)
            // Mark completed
            // Wait for work here?
        }


        /// <summary>
        /// This method is invoked when each query is submitted to a Target
        /// </summary>
        public void CountWorkStart()
        {
            //lock (TULock)
            {
                if (!Counts.Closed)
                    Counts.CountSubmitted++;  // Increment the work started counter
                else
                    throw new ApplicationException("Attempt to incement CountSubmitted after task is closed");
            }
        }

        public override void MarkComplete(TaskUnitBase taskCompleted)
        {
            State = TaskState.Completed;
            TUCtl.MarkTaskUnitComplete(this); // Have the controller perform the completion tasks.
            //NextGates.ForEach(ng => { ng.MarkComplete(this); });
            //NextGate.MarkComplete(this); // Mark this task complete in the following gate
        }

        public TaskUnitQuery(TaskRunner tuCtl, string name, ConfigQuery cnfQuery, TaskPhase phase) : base(tuCtl, name)
        {
            Phase = phase;  // Save this query's phase name
            TaskQuery = cnfQuery;
        }
    }


    /// <summary>
    /// This TaskUnit prevents the scheduler from executing TasksAfter until all preceeding tasks are completed.
    /// </summary>
    public class TaskUnitGate : TaskUnitBase
    {
        public int CompletedCount = 0;   // Number of preceeding tasks completed
        public List<TaskUnitQuery> TasksPreceding = new List<TaskUnitQuery>();
        public List<TaskUnitQuery> TasksFollowing = new List<TaskUnitQuery>(); 

        public override void ProcessTaskUnit()
        {
            foreach (TaskUnitBase tUnit in TasksFollowing)
            {
                //TUCtl.ScheduleTaskUnit(tUnit);
            }
        }


        public override void MarkComplete(TaskUnitBase taskCompleted)
        {
            //lock (TULock) 
            {
                // Transfer the task count to the gate

                /*
                ++CompletedCount; // Add to the completion count
                if (CompletedCount > TasksBefore.Count)
                    throw new ApplicationException("TaskUnitGate; Negative CompletedCount");
                else if (CompletedCount == TasksBefore.Count)
                {
                    Status = TaskState.Completed;
                    TUCtl.ScheduleTaskUnit(this);  // Mark this task completed
                }
                 */
            }
        }

        public TaskUnitGate(TaskRunner tuCtl, string name) : base(tuCtl, name) { }
    }

}
