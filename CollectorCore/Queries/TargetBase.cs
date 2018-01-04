using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using CollectorCore.Repository;

namespace CollectorCore
{
    public enum TargetState
    {
        Idle = 0,
        Waiting,
        Running
    }

    public class TargetBase
    {
        //
        //  Static Target Global Data
        //  
        public static ConcurrentDictionary<string, int> TargetTypeCodes = null;

        // ==========================================================================================================
        //
        //  Static Methods
        //
        // ==========================================================================================================

        public static TargetBase GetTarget(MonitorControl mc, Type derivedTargetType, List<DvrGroupRow> trgtGrpRows,
                                           string[] colNames)
        {
            string targetName;
            TargetBase newTarget = null;
            DvrGroupRow targetInfo = trgtGrpRows[0]; // Get the first data row from the row list

            if (derivedTargetType.Name == typeof(TargetBase).Name)
                throw new ApplicationException("Trying to directly instatiate a TargetBase");

            if ((colNames != null) && (colNames.GetUpperBound(0) >= 0) && (trgtGrpRows[0].ContainsColumnName(colNames[0])))
                targetName = (string) targetInfo[colNames[0]]; // Get target name with named column
            else
                targetName = (string) targetInfo[0]; // Assume the first data column is the target name

            //  Obtain the globally used TargetBase object of this specific Target.  Instantiate one if not in cache.
            //
            newTarget =
                (TargetBase) mc.GetCachedObject(derivedTargetType.Name,
                    targetName,
                    // Anonymous function to instantiate the needed Target.  
                    () => (TargetBase) Activator.CreateInstance(derivedTargetType,
                        new object[] {
                            mc,
                            targetName,
                            targetInfo,
                            colNames
                        })); // Instantiate the QueryBase derived object                  

            return newTarget; // return a copy of the cached object            
        }


        // ======================================================================================================
        //
        //  TargetBase -- Instance definition
        //
        // ======================================================================================================
        //
        //  Public properties
        //
        public string Name { get; protected set; } // Target name

        public int Code { get; protected set; } // Target specific code number
        public int TypeCode = 0; // Type code for the specific 
        public TargetState Status = TargetState.Idle; // Target status

        public Dictionary<string,string> PersistedProperties = new Dictionary<string, string>(); // Persisted target properties -- format per inherited class

        protected Inventory_Target myTarget = null;

        //  Target Status
        //
        public int OpenFailures { get; protected set; }

        public bool IsTargetUnreachable = false;
        public Exception LastException = null;

        //  Private properties
        //
        private int _maxOpenAttempts = 1; // Max number of open attempts

        protected Logging_TargetOpen OpenStatusRecord = null;

        //
        //  Virtual Properties
        //
        public virtual bool IsOpen { get; protected set; }


        // ======================================================================================================
        //
        //  Methods
        //
        // ======================================================================================================

        /// <summary>
        /// OpenImplSpecific performs any target implementation specific tasks required when opening this target
        /// </summary>
        /// <returns>boolean true value is successful</returns>
        protected virtual bool OpenImplSpecific()
        {
            throw new NotImplementedException();
        }

        public virtual void Close() { }

        public virtual void SubmitQuery(TargetRequest tReq)
        {
            throw new NotImplementedException();
        }


        public virtual TQueueTaskCompletionStatus Open()
        {
            DateTime openStart = DateTime.Now;
            DateTime openEnd = DateTime.Parse("1900-01-01");

            try
            {
                IsOpen = false;
                LastException = null;
                if (!IsTargetUnreachable)
                    IsOpen = OpenImplSpecific(); // Invoke the derived Target specific open logic
                else
                    LastException = new ApplicationException(string.Format("{0} \"{1}\" unreachable",
                        GetType().Name,
                        Name));
                if (IsOpen)
                    OpenFailures = 0; // Open has worked, clear fail count
            }

            catch (Exception openException)
            {
                LastException = openException; // Save the exception
                OpenFailures++;
                if (OpenFailures >= _maxOpenAttempts)
                {
                    IsTargetUnreachable = true;
                    LastException = new ApplicationException(string.Format("{0} \"{1}\" now unreachable",
                            GetType().Name,
                            Name),
                        LastException);
                }
            }

            finally
            {
                openEnd = DateTime.Now;
                OpenStatusRecord = RepCache.LogTargetOpenStatus(this,
                    openStart,
                    openEnd,
                    (IsOpen) ? 0 : 1,
                    OpenFailures,
                    (IsOpen) ? null : LastException);
                RepCache.SubmitChanges();
            }

            return (IsOpen)
                ? TQueueTaskCompletionStatus.Success
                : (TQueueTaskCompletionStatus.Failure |
                   ((IsTargetUnreachable) ? TQueueTaskCompletionStatus.DisposeQueuedRequests : 0));
        }


        public virtual TQueueTaskCompletionStatus ExecuteTargetRequest(TargetRequest tReq)
        {
            throw new NotImplementedException();
        }


        // ==========================================================================================================
        //
        //  TargetBase Constructors
        //
        // ==========================================================================================================
        protected TargetBase(MonitorControl mc, string targetName, DvrGroupRow trgtInfo, string[] colNames = null)
            : this()
        {
            int tCode = 0;

            Name = targetName; // save the target name     
            IsOpen = false; // Perform common object initialiizations

            tCode = RepCache.GetInventoryCodelists("TargetBase", GetType().Name).FirstOrDefault().ItemCode;

            //  Does this target already exist in our inventory?  If not, create a new one
            //
            myTarget = RepCache.GetInventoryTarget(targetName, tCode);
            if (myTarget == null)
                myTarget = RepCache.CreateInventoryTarget(targetName, tCode);

            TypeCode = myTarget.Type; // Target type
            Code = myTarget.ID; // Target code unique to this target

            //  Decode the JSON information in PersistedProperties into a Dictionary
            //
            List<List<string>> exPropsB = new List<List<string>>();
            MemoryStream msB = new MemoryStream(Encoding.UTF8.GetBytes(myTarget.ExtendedProperties));
            DataContractJsonSerializer jSerB = new DataContractJsonSerializer(exPropsB.GetType());
            exPropsB = jSerB.ReadObject(msB) as List<List<string>>;
            msB.Close();

            PersistedProperties = exPropsB.Select(ll => new { Key = ll[0], Value = ll[1] }).ToDictionary(td => td.Key, td => td.Value);           
        }

        protected TargetBase()
        {
            IsOpen = false;          
        }

    }
}
