using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace CollectorCore
{

    /// <summary>
    /// Life cycle steps for a TaskUnit
    /// </summary>
    public enum TaskUnitState
    {
        Pending = 0, // Waiting for preceding steps to be completed
        Ready, // TaskUnit is queued and ready to execute
        Running, // Activities being queued
        Draining, // Activity queuing completed, Let the work drain out
        Stopping, // TaskUnit activities have completed, cleaning up before passing control to the next task unit
        Final, // Performing the final tasks
        Completed, // Task completed
        Errored // Task completed but with an error, follow on tasks do not get scheduled        
    }


    /// <summary>
    /// TaskUnit is the basic task block that will be scheduled and executed by the TaskScheduler.
    /// </summary>
    public class TaskUnit
    {

        private static int NextRunningSeq = 1; // The next "runningSeq' value to assign

        //  Properties
        //
        protected object TULock = new object(); // Object lock

        public string Name { get; protected set; } // Task unit name
        public int CompileSeq { get; private set; } // Sequence # set when this TaskUnit is compiled, used to facilitate task compilation
        public int RunningSeq { get; private set; } // Sequence # set when this gate/work unit when execution starts.  Used to prioritize work in TQueue

        public TaskRunner TRun { get; protected set; } // Reference to the main TaskUnit control instance managing this task
        public TaskDefinitionStep TDStep { get; protected set; } // Reference to the associated TaskDefinitionStep or null for entry / exit gate

        public ConfigQuery CnfQry { get; private set; } // Direct reference to the base query

        public TableDef RepTableDef = null;  // Reference to the resulting TableDef
        public TableDef RepStagingTableDef = null;  // Reference to the staging TableDef


        //  Events
        //
        public QueuedTasksControl TUQueuedTasks = new QueuedTasksControl();

        //  Execution Properties
        //
        public TaskUnitState State { get; set; } // Current scheduling status of this task unit

        public readonly TUCounters Counts; // Counters for work accomplished by this TaskUnit

        public SortedList<int, TaskUnit> PrecedingGates = new SortedList<int, TaskUnit>(); // Indexes of preceeding gates -- index, task complete flag
        public SortedList<int, TaskUnit> SucceedingGates = new SortedList<int, TaskUnit>(); // Indexes of succeeding gates -- index

        public int PrecedingCompletionCount = 0; // Number of preceding tasks completed

        //  Methods
        //
        public void AddCompletionTask(QueuedTask qTask)
        {
            TUQueuedTasks.AddCompletionTask(qTask);  // Add a new queued task
        }


        public void TaskUnitToQueue()
        {
            //  Make a note that the preceding TaskUnit has completed
            //
            lock (TRun.TRLock)
            {
                if (State != TaskUnitState.Pending)
                    throw new ApplicationException("TaskUnit:TaskUnitExecute - Not in Pending state");

                State = TaskUnitState.Ready; // Mark this task as starting
                TRun.EnqueueTU(this); //  All preceding tasks are complete, queue this TaskUnit for immediate execution
            }
        }


        public void TaskUnitExecute()
        {
            lock (TRun.TRLock)
            {
                if (State != TaskUnitState.Ready)
                    throw new ApplicationException("TaskUnit:TaskUnitExecute - Not in Queued state");
                State = TaskUnitState.Running;

                RunningSeq = NextRunningSeq++; // Assign the execuion seq number used for queue ordering
            }

            TRun.MC.AddErrorMsg(string.Format("--TaskUnit Started: {0} [{1}]", TRun.Name, this.CompileSeq));
            Interlocked.Increment(ref TRun.ActiveTUCount); // Increment active count

            if (TDStep != null)
            {
                //  Setup the initial data collections needed by TextSubstitution
                //
                List<PreLoadValueCollectionItem> preLoadedValues = new List<PreLoadValueCollectionItem>(){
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
                        string targetName = (string) trgtGrpRows[0][0]; // The first column of the first row has the target name
                        TargetBase curTrgt = curQry.GetTarget(targetName); // Request the Target object
                        if (curTrgt != null)
                        {
                            Counts.CountNewTargets();
                            preLoadedValues.Add(new PreLoadValueCollectionItem(){ Name = "[Target]", RowList = trgtGrpRows });

                            using (TextSubstitution tsubQuery = new TextSubstitution(this, curQry.CnfQuery.QueryText, null, preLoadedValues))
                            {
                                tsubQuery.Generate((qryStr) =>
                                                       {
                                                       TargetRequest tReq = new TargetRequest(this, curTrgt, qryStr, TRun.CaptureDateTime);
                                                       Counts.CountNewRequest();
                                                       TRun.RequestPath.SubmitRequest(tReq, 0); // Send to first path step
                                                       });
                            }

                            preLoadedValues.RemoveAt(preLoadedValues.Count - 1); // Remove the last entry "[Target]"

                        }
                    }
                }

            }

            Counts.Close(); // Close - No more requests can be submitted
            State = TaskUnitState.Draining; // Set to Draining state - Only existing queued work needs to complete at this point

            TaskUnitRequestCompleted(); // Perform initial check for all work completed, especially if no TDStep defined
        }


        /// <summary>
        /// This method is invoked when all processing of this TargetRequest object is complete
        /// </summary>
        public void TaskUnitRequestCompleted()
        {
            lock (TULock)
            {
                if (Counts.IsCompleted)
                {
                    State = TaskUnitState.Stopping; // Mark this TaskUnit as in final completion state
                    TRun.EnqueueTU(this); // If all requests are completed, queue for final work             
                    Interlocked.Decrement(ref TRun.ActiveTUCount); // Decrement the active TaskUnit Count
                }
            }
        }


        /// <summary>
        /// This method is invoked when all TargetRequests submitted by this TaskUnit have finished processing
        /// </summary>
        public void TaskUnitCompleted()
        {
            if (State != TaskUnitState.Stopping)
                throw new ApplicationException("TaskUnit:TaskUnitExecute - Not in Stopping state");
            State = TaskUnitState.Final; // 

            //  Record this tasks results
            //
            TRun.TotalCounts.CombineCounters(Counts); // Add our counts to the full TaskRunner

            //  After executing our associated query, queue up all succeeding TaskUnits
            //
            foreach (TaskUnit nxtTU in SucceedingGates.Values)
            {
                if (nxtTU.PrecedingGates.ContainsKey(CompileSeq))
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

            //  Perform any completion events
            //
            TUQueuedTasks.InvokeQueuedTasks();  // Run all the completion tasks

            State = TaskUnitState.Completed; // TaskUnit - DONE!
            TRun.MC.AddErrorMsg(string.Format("--TaskUnit Completed: {0} [{1}]", TRun.Name, this.CompileSeq));

        }



        /// <summary>
        /// Generate the repository table name based on the given TaskUnit and any optional persist type.
        /// </summary>
        /// <param name="tUnit">TaskUNit associated with this query table</param>
        /// <param name="persistType">(Optional) Override persistance scopr</param>
        /// <returns>Returns a Dictionary with "SchemaName', "TableName" and "FullTableName"</returns>
        public Dictionary<string, string> TableNameParts(TaskUnit tUnit, TableDefPersistScope? persistType = null)
        {
            string schemaName = ""; // Returned schema name
            string tableName = ""; // Returned table nameVi

            TableDefPersistScope pType = persistType ?? tUnit.CnfQry.PersistScope; // Get the query's specified persist scope
            switch (pType) // Use supplied persistScope over query configured value
            {
                case TableDefPersistScope.Global:
                    schemaName = "Global";
                    tableName = tUnit.CnfQry.TableName;
                    break;

                case TableDefPersistScope.Site:
                    schemaName = tUnit.TRun.MC.Site; // Get the site name
                    tableName = tUnit.CnfQry.TableName;
                    break;

                case TableDefPersistScope.Session:
                    schemaName = tUnit.TRun.MC.Site; // Get the site name
                    tableName = string.Format("{0}@Session_{1}",
                        tUnit.CnfQry.TableName,
                        DateTime.Now.ToShortDateString());
                    break; //TODO: Replace with session ID

                case TableDefPersistScope.Staging:
                case TableDefPersistScope.Task:
                case TableDefPersistScope.Phase:
                    schemaName = tUnit.TRun.MC.Site; // Get the site name
                    tableName = string.Format("{0}@{1}_{2}",
                        tUnit.CnfQry.TableName,
                        pType.ToString(),
                        tUnit.TRun.Seq);
                    break;

                default:
                    throw new ApplicationException("Unknown TableDefPersistScope given");
            }

            return new Dictionary<string, string>{
                { "SchemaName", schemaName },
                { "TableName", tableName },
                { "FullTableName", string.Format("[{0}].[{1}]", schemaName, tableName) }
            }; // Return a list of table name parts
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
            CompileSeq = seq; // Sequence not set until actual execution begins
            State = TaskUnitState.Pending;
            Counts = new TUCounters();
            RunningSeq = 0; // Set non-zero when it is selected for processing

            //  tdStep will be non-null for configured tasks, null for overhead TaskUnits
            //
            if (tdStep != null)
            {
                //  Determine the repository table name
                //
                TableDefPersistScope pType = tdStep.TCnfQuery.PersistScope; // Get the query's specified persist scope
                Dictionary<string, string> nameParts = TableNameParts(this, pType);
                RepTableDef = TableDef.GetTableDef(TRun.MC, nameParts["SchemaName"], nameParts["TableName"], tdStep.TCnfQuery);  // Request the TableDef object

                //  Set any end of processing tasks for this table
                //
                switch (pType)
                {
                    case TableDefPersistScope.Global:
                    case TableDefPersistScope.Site:
                        nameParts = TableNameParts(this, TableDefPersistScope.Staging);
                        RepStagingTableDef = TableDef.GetTableDef(TRun.MC, nameParts["SchemaName"], nameParts["TableName"], tdStep.TCnfQuery);  // Request the TableDef object
                        TUQueuedTasks.AddCompletionTask(new QueuedTask(RepStagingTableDef.Completion_StagingTable, RepTableDef, RepStagingTableDef, this));
                        break;

                    case TableDefPersistScope.Task:
                        TUQueuedTasks.AddCompletionTask(new QueuedTask(RepTableDef.CompletionDropTable, RepTableDef));
                        break;
                }


                //  Check for the need of a staging import table
                //
                //if ((pType == TableDefPersistScope.Global) || (pType == TableDefPersistScope.Site))
                //{
                //}

                //  Initialize the TaskUnit preceeding/succeeding TaskUnit chaining
                //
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
