using System;
using System.Linq;
using System.Threading;

using CollectorCore;
using CollectorCore.Repository;

namespace CollectorCore
{

    ///// <summary>
    ///// Life cycle steps for a TaskUnit
    ///// </summary>
    //public enum TaskState
    //{
    //    Initializing = 0, // Initial state of a task
    //    Idle, // Initialization complete, now idle
    //    Pending, // Initialized and waiting for a preceeding TaskUnit to complete
    //    Ready, // TaskUnit is now ready to start working
    //    Running, // Actively working
    //    Stopping, // TaskUnit has completed, but waiting for the scheduler to acknowledge stop
    //    Completed, // Task completed, the scheduler can cleanup this TaskRunner
    //    Errored // Task completed but with an error, follow on tasks do not get scheduled        
    //}


    public class TaskScheduler
    {
        private MonitorControl _mc;

        /// <summary>
        /// ScheduleWork will periodically cycle through the task list looking for work that can be scheduled at that time.
        /// </summary>
        public void ScheduleWork()
        {
            //
            // TODO: Detect config changes
            // TODO: Detect admin commands
            //


            object schedulerLock = new object();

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
            lock (_mc.DefinedTaskDefs) // Prevent any changes to the task list
            {
                while (_mc.flgShutdown == false)
                {
                    // Look at each TaskDefinition to determine if a new TaskRunner should be instantiated and scheduled for work
                    //
                    int actions = 0; // Number of actions performed by the scheduler
                    foreach (TaskDefinition tDef in _mc.DefinedTaskDefs.AsQueryable()
                        .Where(p => ((p.CnfSchedule.IsSchedulable) && (p.ActiveTasks.Count == 0))))
                    {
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
                                tRun.ExecuteTaskRunner(_mc);
                            }
                        }
                    }

                    //  Now, look at all tasks and see if any require attention
                    //
                    foreach (TaskDefinition tDef in _mc.DefinedTaskDefs.AsQueryable())
                    {
                        foreach (TaskRunner tRun in tDef.ActiveTasks.Values)
                        {
                            switch (tRun.State)
                            {
                                case TaskState.Initializing:
                                    ++actions; // something to do!
                                    tRun.State = TaskState.Idle; // Initial work unit setup                        
                                    break;

                                case TaskState.Stopping:
                                    //    if ((DateTime.Now >= tDef.NextStartTime) && tDef.IsSchedulable)
                                    //    {
                                    //   ++actions;  // something to do!
                                    //        tRun.State = TaskState.Starting;

                                    //        tDef.StartTime = DateTime.Now; // Default start times
                                    //        tDef.NextStartTime = tDef.StartTime + tDef.CnfTaskWork.Schedule.Repeat;

                                    //        //  Build the TaskStatus record
                                    //        //
                                    //        TaskStatus tStatus = RepCache.CreateTaskStatus(
                                    //            tDef.CnfTask.Container,
                                    //            tDef.CnfTask.Name,
                                    //            tDef.Name,
                                    //            tDef.StartTime,
                                    //            null
                                    //            );

                                    //        tDef.CurrentStatus = tStatus;
                                    //        tDef.CnfTask.ID = tStatus.ID;
                                    //        ExecuteTaskRunner(tDef);
                                    //    }
                                    break;

                                case TaskState.Completed:
                                    ++actions; // something to do!

                                    tRun.Status.EndTime = DateTime.Now;
                                    RepCache.SubmitChanges();

                                    tRun.State = TaskState.Idle;
                                    break;
                            }
                        }

                    }

                    //
                    //  Manage the number of TQueueWorkerBase threads
                    //
                    foreach (TQueueControllerBase tqc in _mc.DefinedQueueControllers.Values)
                    {
                        tqc.WorkerStartUp(); // Startup another TQueueWorkerBase thread is the conditions are okay
                    }

                    //
                    //  Wait for more work 
                    //
                    if (actions == 0)
                        lock (_mc.SleepLock)
                        {
                            Monitor.Wait(_mc.SleepLock);
                            Monitor.PulseAll(_mc.SleepLock);
                        }
                }
            }

            //
            // Shutdown the timer
            //
            workTimer.Change(int.MaxValue,
                int.MaxValue);
        }


        ///// <summary>
        ///// ExecuteTaskRunner -- Invoked to run all plugin work associated with a schedule.  This method will invoke the RunTaskWork either 
        ///// directly or via a new thread based on the task config XML.
        ///// </summary>
        //public void ExecuteTaskRunner(TaskRunner tRun)
        //{
        //    tRun.TskDef.ActiveTasks.AddOrUpdate(tRun.GetHashCode(), tRun, (key, value) => tRun); // Add this TaskRunner to the active list
        //    tRun.TskDef.StartTime = DateTime.Now; // Record task start time
        //    tRun.TskDef.NextStartTime = tRun.TskDef.StartTime + tRun.TskDef.CnfTaskWork.Schedule.Repeat; // Set the next time for this task
        //    tRun.Status = RepCache.CreateTaskStatus(_mc.MConfig.Name, tRun.TskDef, tRun, tRun.TskDef.StartTime, null);


        //    //if (_mc.MConfig.MaxSchedulerThreads == 0)
        //    //    RunTaskWork(tRun); // No extra scheduler threads - run inline
        //    //else
        //    //{
        //    //    if (tRun.WorkThread != null)
        //    //        throw new ApplicationException("Workthread property must be null");
        //    //    tRun.WorkThread = new Thread(() => RunTaskWork(tRun));
        //    //    tRun.WorkThread.IsBackground = true;
        //    //    tRun.WorkThread.Start();
        //    //}
        //}


        ///// <summary>
        ///// RunTaskWork -- Invoked to run all plugin work associated with a task schedule.  A connection to the RDC database
        ///// is created and then each configured phase is invoked in turn.
        ///// </summary>
        ///// <returns></returns>
        //public int RunTaskWork(TaskRunner tRun)
        //{
        //    int phaseIndex = 0;

        //    if (tRun.TRStatus != TaskWorkerStatus.Starting)
        //        throw new ApplicationException("TaskContext not in Starting state when started");
        //    tRun.TRStatus = TaskWorkerStatus.Running;

        //    //  
        //    //  Build the initial InfoListName
        //    //
        //    //InfoList defInfoList = InfoList.CreateInfoList(_mc, tCtx.Name, tCtx.InfoListName);
        //    //lock (_mc.MCDbConn.RepDbLock)
        //    //{
        //    //    defInfoList.FillValueCollection(_mc.MCDbConn);
        //    //}     


        //    VcTask = new DvrGroupList("Task", taskInfo, taskInfo.Keys.ToList());


        //    //  Now invoke the individual phase worker
        //    //
        //    using (TaskPhaseWorker pWorker = new TaskPhaseWorker())
        //    {
        //        try
        //        {
        //            for (phaseIndex = 0; phaseIndex < tRun.MyTaskWork.Phases.Count; phaseIndex++)
        //            {
        //                tRun.CurrentPhase = tRun.MyTaskWork.Phases[phaseIndex];
        //                //pWorker.ExecutePhase(tCtx, tCtx.CurrentPhase, tCtx.StartTime, defInfoList.ValueCollection);
        //                pWorker.ExecutePhase(tRun, tRun.CurrentPhase, tRun.StartTime);
        //            }
        //        }
        //        catch (Exception ex)
        //        {
        //            tRun.Exception = ex;
        //        }
        //    }

        //    if (tRun.Status != TaskWorkerStatus.Running)
        //        throw new ApplicationException("TaskContext not in Running state at work complete");
       
        //    tRun.EndTime = DateTime.Now;
        //    tRun.Status = TaskWorkerStatus.Stopping;
        //    return 0;
        //}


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