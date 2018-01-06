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
        Queued, // TaskUnit is queued and ready to execute
        //Starting, // TaskUnit activated and is preparing to do work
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
        public void TaskUnitToQueue()
        {
            //  Make a note that the preceding TaskUnit has completed
            //
            lock (TRun.TRLock)
            {
                if (State != TaskUnitState.Pending)
                    throw new ApplicationException("TaskUnit:TaskUnitExecute - Not in Pending state");

                State = TaskUnitState.Queued; // Mark this task as starting
                TRun.EnqueueTU(this); //  All preceding tasks are complete, queue this TaskUnit for immediate execution
            }
        }



        public void TaskUnitExecute()
        {
            if (State != TaskUnitState.Queued)
                throw new ApplicationException("TaskUnit:TaskUnitExecute - Not in Queued state");
            State = TaskUnitState.Running;

            if (TDStep != null)
            {
                TaskUnitExecuteTDStep(); // If there is a TDStep defined, then execute that step
                Counts.Close(); // Close - No more requests can be submitted
            }
            else
            {
                Counts.Close(); // Close - No more requests can be submitted
                TaskUnitCompleted(); // Else, we have completed this step            
            }
        }


        public void TaskUnitExecuteTDStep()
        {

            //  Setup the initial data collections needed by TextSubstitution
            //
            List<PreLoadValueCollectionItem> preLoadedValues = new List<PreLoadValueCollectionItem>() {
                        new PreLoadValueCollectionItem(){ Name = "[MC]", RowList = TRun.MC.VcMonitorControl },
                        // new PreLoadValueCollectionItem(){Name="[Task]", RowList=curTU.VcTask},
                    };
            TargetQueryBase curQry = TDStep.TargetQuery; // Get the TskQueryBase derived object associated with this step

            //  Now pass the query to the collection of targets
            //
            using (DvrGroupList trgtList = new DvrGroupList("[Target]", TRun.DefInfoList.ValueCollection))
            {
                foreach (List<DvrGroupRow> trgtGrpRows in trgtList.ByGroup(trgtList.ColumnNames.GetRange(0, 1).ToList())) // TODO: add InfoList
                {
                    TargetBase curTrgt = TargetBase.GetTarget(TRun.MC, (string)trgtGrpRows[0][0], curQry.TargetType);
                    preLoadedValues.Add(new PreLoadValueCollectionItem() { Name = "[Target]", RowList = trgtGrpRows });

                    using (TextSubstitution tsubQuery = new TextSubstitution(TRun.MC, curQry.CnfQuery.QueryText, preLoadedValues))
                    {
                        tsubQuery.Generate((qryStr) =>
                        {
                            TargetRequest tReq = new TargetRequest(this, curTrgt, qryStr, TRun.CaptureDateTime);
                            Counts.CountNewTargets();
                            TRun.TskDef.WorkQueueCtl.EnqueueRequest(tReq);  // Add this request to the designated worker queue
                        });
                    }

                    preLoadedValues.RemoveAt(preLoadedValues.Count - 1); // Remove the last entry "[Target]"
                }
            }
        }
        

        public void TaskUnitRequestCompleted(bool isSuccessful, Int64 rowsReturned)
        {
            bool TUCompletedFlg = Counts.CountCompletion(isSuccessful, rowsReturned);  // log a request as completed

            if (TUCompletedFlg)  // All submitted requests completed?
                TaskUnitCompleted(); // YES!  Mark this TaskUnit complete
        }



        public void TaskUnitCompleted()
        {
            bool FlgCompleted = false;

            lock (TRun.TRLock)
            {
                FlgCompleted = (State == TaskUnitState.Running);
                if (FlgCompleted)
                {
                    State = TaskUnitState.Stopping; // Make a note that this TaskUnit is stopping and needs to perform final cleanup.
                }
            }

            //  If this TaskUnit is marked as "Stopping"< perfom needed completion tasks and check for subsequen TaskUnits
            //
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
                        int cmplCnt = Interlocked.Increment(ref nxtTU.PrecedingCompletionCount); // Increment the next task's preceding task completion count

                        if (cmplCnt >= nxtTU.PrecedingGates.Count) // Did we exceed the max?
                        {
                            if (cmplCnt == nxtTU.PrecedingGates.Count)
                                nxtTU.TaskUnitToQueue(); // Fire off the next task if it is ready
                            else
                                throw new ApplicationException("Incremented PrecedingCompletionCount too high");
                        }
                    }
                    else
                    {
                        throw new ApplicationException("Cannot find precedingTU in our PrecedingGates collection");
                    }
                }

                lock (TRun.TRLock)
                {
                    TRun.TUCompleted++; // Count this TaskUnit completed             
                    State = TaskUnitState.Completed;
                }
            }

            lock (TRun.MC.SleepLock)
            {
                Monitor.PulseAll(TRun.MC.SleepLock); // Wake up the main thread to process any queued TaskUnits
            }
        }


        // ===================================================================================================
        //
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

}
