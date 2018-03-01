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

        public int ActiveTaskCount = 0;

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
            WorkTimer workTimer = new WorkTimer(_mc,
                obj =>
                    {
                    lock (_mc.SleepLock)
                    {
                        Monitor.PulseAll(_mc.SleepLock);
                    }
                    }); ;

            //
            //  Lock down the task list and start processing tasks
            //
            while (_mc.flgShutdown == false)
            {
                // Look at each TaskDefinition to determine if a new TaskRunner should be instantiated and scheduled for work
                //
                int actions = 0; // Number of actions performed by the scheduler
                foreach (TaskDefinition tDef in _mc.DefinedTaskDefs.AsQueryable()
                                                   .Where(p => (p.CnfSchedule.IsSchedulable)).OrderBy(p => (p.NextStartTime)))
                {
                    State = SchedulerStates.ScanSchedule; // Look for work

                    if ((_mc.MaxConcurrentTasks > 0) && (ActiveTaskCount >= _mc.MaxConcurrentTasks)) break; // Bail out of this loop if we have reched the Max concurrent tasks limit

                    //  Currently, a max of one active TaskRunner can be active per TaskDefinition
                    //  First check if TaskDefinition is idle (No attached TaskRunners)
                    //
                    if ((DateTime.Now >= tDef.NextStartTime) && tDef.CnfSchedule.IsSchedulable )
                    {
                        //  TODO: Check for tight memory hold
                        //
                        if ((DateTime.Now >= tDef.NextStartTime) && (tDef.ActiveTasks.Count == 0))
                        {
                            ++actions; // something to do!
                            TaskRunner tRun = new TaskRunner(_mc, tDef);
                            ++ActiveTaskCount;
                            //tDef.ActiveTasks.AddOrUpdate(tRun.Seq,tRun, (key, value) => value);  // Add to the Active TRunner list for this task
                            tRun.TaskRunnerExecute();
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
                        switch (tRun.RunnerState)
                        {
                            //case TaskRunnerState.Initializing:
                            //    ++actions; // something to do!
                            //    tRun.RunnerState = TaskRunnerState.Idle; // Initial work unit setup                        
                            //    break;

                            case TaskRunnerState.Stopping:
                                ++actions;  // something to do!
                                if (tDef.CnfSchedule.IsSchedulable)
                                {
                                    if ((DateTime.Now + tDef.CnfSchedule.NextTaskDelay) > tDef.NextStartTime)
                                        tDef.NextStartTime = (DateTime.Now + tDef.CnfSchedule.NextTaskDelay);  // If needed, Insert delay before we repeat this task
                                }

                                //  Rmove this TaskRunner from the list of active ones for this Task
                                TaskRunner tRunOld = null;
                                if (!tDef.ActiveTasks.TryRemove(tRun.Seq, out tRunOld))
                                    throw new ApplicationException("Cannot remove finnished TaskRunner from tDef.ActiveTasks");
                                ActiveTaskCount--; // Subtract from active task count

                                tRun.TaskRunnerCompletion();
                                break;

                            //case TaskRunnerState.Completed:
                            //    ++actions; // something to do!

                            //    tRun.Status.EndTime = DateTime.Now;
                            //    RepCache.SubmitChanges();

                            //    tRun.RunnerState = TaskRunnerState.Idle;
                            //    break;
                        }
                    }

                }

                //
                //  Manage the number of TQueueWorkerBase worker threads
                //
                State = SchedulerStates.AdjustThreads;
                foreach (string rqPathName in _mc.DefinedRequestPaths.Keys)
                {
                    foreach (TQueueControllerBase tqc in _mc.DefinedRequestPaths[rqPathName].PathControllers.Where(qc => qc.QCount > 0))
                    {
                        tqc.WorkerStartUp(); // Startup another TQueueWorkerBase thread is the conditions are okay               
                    }
                }

                //
                //  Wait for more work 
                //
                State = SchedulerStates.Sleeping;
                if (actions == 0)
                {
                    lock (_mc.SleepLock)
                    {
                        Monitor.Wait(_mc.SleepLock);
                        Monitor.PulseAll(_mc.SleepLock);
                    }
                    System.Threading.Thread.Sleep(2000);
                }
            }


            //
            // Shutdown the timer
            //
            workTimer.Stop();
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