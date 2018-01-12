using System;
using System.Linq;
using System.Threading;
using System.Web.UI.WebControls;
using CollectorCore;
using CollectorCore.Repository;

namespace CollectorCore
{

    /// <summary>
    /// Task 
    /// </summary>
    public enum SchedulerStates
    {
        Initializing = 0, // Initial state of a task
        ScanSchedule, // Looking for eligible TasksDefs
        ScanActive, // Look at active TaskRunners for any needing attention
        AdjustThreads, //Review active thread counts
        Sleeping // Sleeping until work is present
        //Pending, // Initialized and waiting for a preceeding TaskUnit to complete
        //Ready, // TaskUnit is now ready to start working
        //Running, // Actively working
        //Stopping, // TaskUnit has completed, but waiting for the scheduler to acknowledge stop
        //Completed, // Task completed, the scheduler can cleanup this TaskRunner
        //Errored // Task completed but with an error, follow on tasks do not get scheduled        
    }


    public class TaskScheduler
    {
        private MonitorControl _mc;

        public SchedulerStates State = SchedulerStates.Initializing;  // Start in initializiing state

        /// <summary>
        /// ScheduleWork will periodically cycle through the task list looking for work that can be scheduled at that time.
        /// </summary>
        public void ScheduleWork()
        {
            //
            //TODO: Detect config changes
            //TODO: Detect admin commands
            //

            //
            //  Start a recurring timer to signal a review of tasks for scheduled work.
            //
            Timer workTimer =
                new System.Threading.Timer(delegate
                                               {
                                               lock (_mc.SleepLock)
                                               {
                                                   Monitor.PulseAll(_mc.SleepLock);
                                               }
                                               },
                    null,
                    _mc.MConfig.TimerDelay,
                    _mc.MConfig.TimerRepeat);

            //
            //  Lock down the task list and start processing tasks
            //
            while (_mc.flgShutdown == false)
            {
                // Look at each TaskDefinition to determine if a new TaskRunner should be instantiated and scheduled for work
                //
                int actions = 0; // Number of actions performed by the scheduler
                foreach (TaskDefinition tDef in _mc.DefinedTaskDefs.AsQueryable()
                                                   .Where(p => ((p.CnfSchedule.IsSchedulable) && (p.ActiveTasks.Count == 0))))
                {
                    State = SchedulerStates.ScanSchedule; // Look for work

                    //  Currently, a max of one active TaskRunner can be active per TaskDefinition
                    //  First check if TaskDefinition is idle (No attached TaskRunners)
                    //
                    if ((DateTime.Now >= tDef.NextStartTime) && tDef.CnfSchedule.IsSchedulable)
                    {
                        //  TODO: Check for tight memory hold
                        //
                        if (DateTime.Now >= tDef.NextStartTime)
                        {
                            ++actions; // something to do!
                            TaskRunner tRun = new TaskRunner(_mc, tDef);
                            tRun.TaskRunnerExecute(_mc);
                        }
                    }
                }

                //  Now, look at all actve TaskRunners and see if any require attention
                //
                State = SchedulerStates.ScanActive; 
                foreach (TaskDefinition tDef in _mc.DefinedTaskDefs.AsQueryable())
                {
                    foreach (TaskRunner tRun in tDef.ActiveTasks.Values)
                    {
                        switch (tRun.State)
                        {
                            //case TaskState.Initializing:
                            //    ++actions; // something to do!
                            //    tRun.State = TaskState.Idle; // Initial work unit setup                        
                            //    break;

                            case TaskState.Stopping:
                                ++actions;  // something to do!
                                if (tDef.CnfSchedule.IsSchedulable)
                                {
                                    if ((DateTime.Now + tDef.CnfSchedule.NextTaskDelay) > tDef.NextStartTime)
                                        tDef.NextStartTime = (DateTime.Now + tDef.CnfSchedule.NextTaskDelay);  // If needed, Insert delay before we repeat this task
                                }

                                TaskRunner tRunOld = null;
                                if (!tDef.ActiveTasks.TryRemove(tRun.Seq, out tRunOld))
                                    throw new ApplicationException("Cannot remove finnished TaskRunner from tDef.ActiveTasks");

                                tRun.TaskRunnerCompletion();
                                break;

                            //case TaskState.Completed:
                            //    ++actions; // something to do!

                            //    tRun.Status.EndTime = DateTime.Now;
                            //    RepCache.SubmitChanges();

                            //    tRun.State = TaskState.Idle;
                            //    break;
                        }
                    }

                }

                //
                //  Manage the number of TQueueWorkerBase threads
                //
                State = SchedulerStates.AdjustThreads;
                foreach (TQueueControllerBase tqc in _mc.DefinedQueueControllers.Values)
                {
                    tqc.WorkerStartUp(); // Startup another TQueueWorkerBase thread is the conditions are okay
                }

                //
                //  Wait for more work 
                //
                State = SchedulerStates.Sleeping;
                if (actions == 0)
                    lock (_mc.SleepLock)
                    {
                        Monitor.Wait(_mc.SleepLock);
                        Monitor.PulseAll(_mc.SleepLock);
                    }
            }


            //
            // Shutdown the timer
            //
            workTimer.Change(int.MaxValue,
                int.MaxValue);
        }


        // =================================================================== 
        //
        //  Constructor
        //
        // =================================================================== 
        //
        public TaskScheduler(MonitorControl mc)
        {
            _mc = mc;
        }
    }
}