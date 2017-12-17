using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using AlgerSoftwareDesigns.AlgerLib;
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
        public static void PreloadTargetTypeCodes()
        {
            TargetTypeCodes = new ConcurrentDictionary<string, int>(StringComparer.CurrentCultureIgnoreCase);
            List<Inventory_CodeList> allTrgtCodes = RepCache.LoadInventoryCodelists(typeof(TargetBase).Name);
            foreach (Inventory_CodeList icl in allTrgtCodes)
                TargetTypeCodes.TryAdd(icl.ItemName,
                    icl.ItemCode);
        }


        public static TargetBase GetTarget(MonitorControl mc, Type derivedTargetType, List<DvrGroupRow> trgtGrpRows, string[] colNames)
        {
            if (derivedTargetType.Name == typeof(TargetBase).Name)
                throw new ApplicationException("Trying to directly instatiate a TargetBase");

            //  Preload the Target type list the first time through this method
            //
            //if (TargetTypeCodes == null) //  PreloadTargetTypeCodes();
            //{
            //    TargetTypeCodes = new ConcurrentDictionary<string, int>(StringComparer.CurrentCultureIgnoreCase);
            //    List<Inventory_CodeList> allTrgtCodes = RepCache.LoadInventoryCodelists(typeof(TargetBase).Name);
            //    foreach (Inventory_CodeList icl in allTrgtCodes)
            //        TargetTypeCodes.TryAdd(icl.ItemName,
            //            icl.ItemCode);
            //}

            string targetName = (string) trgtGrpRows[0][0]; // The first column is the target name

            TargetBase newTarget = null;

            //  Obtain the globally used TargetBase object of this specific Target.  Instantiate one if not in cache.
            //
            newTarget =
                (TargetBase) mc.GetCachedObject(derivedTargetType.Name,
                    targetName,
                    // Anonymous function to instantiate the needed Target.  
                    () => (TargetBase) Activator.CreateInstance(derivedTargetType,
                        new object[]{
                            targetName,
                            trgtGrpRows,
                            colNames
                        })); // Instantiate the QueryBase derived object                  

            return newTarget; // return a copy of the cached object            
        }



        //public static TargetBase GetTarget(MonitorControl mc, string providerName, string targetName, ALCredential cred = null)
        //{
        //    //  Preload the Target type list the first time through this method
        //    //
        //    if (TargetTypeCodes == null)  //  PreloadTargetTypeCodes();
        //    {
        //        TargetTypeCodes = new ConcurrentDictionary<string, int>(StringComparer.CurrentCultureIgnoreCase);
        //        List<Inventory_CodeList> allTrgtCodes = RepCache.LoadInventoryCodelists(typeof(TargetBase).Name);
        //        foreach (Inventory_CodeList icl in allTrgtCodes)
        //            TargetTypeCodes.TryAdd(icl.ItemName,
        //                icl.ItemCode);
        //    }

        //    //  Now search for an existing object for this target/type.  Return if found, else instantiate a new object
        //    //
        //    Type derivedType = mc.ModMgr.GetDerivedClassType("TargetBase", providerName);
        //    if (derivedType == null)
        //        throw new ApplicationException(string.Format("Unknown TargetBase type -> {0}", providerName));

        //    TargetBase newTarget = null;
        //    int maxOpenAttempts = mc.MConfig.MaxOpenAttempts; // Get configuration setting for max open attempts

        //    //  Obtain the globally used TargetBase object of this specific Target.  Instantiate one if not in cache.
        //    //
        //    newTarget =
        //        (TargetBase)mc.GetCachedObject(derivedType.Name,
        //            targetName,
        //            // Anonymous function to instantiate the needed Target.  
        //            () => (TargetBase)Activator.CreateInstance(derivedType,
        //                new object[]{
        //                    targetName,
        //                    cred,
        //                    maxOpenAttempts
        //                })); // Instantiate the QueryBase derived object                  

        //    return newTarget; // return a copy of the cached object
        //}


        // ======================================================================================================
        //
        //  TargetBase -- Instance defnition
        //
        // ======================================================================================================
        //
        //  Public properties
        //
        public string Name { get; protected set; } // Target name
        public int Code { get; protected set; } // Target specific code number
        public TargetState Status = TargetState.Idle; // Target status
        //public ALCredential Credential { get; protected set; } // Target credentials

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
        public int TypeCode // Target class type code
        {
            get
            {
                if (!TargetTypeCodes.ContainsKey(this.GetType().Name))
                    throw new ApplicationException(string.Format("No TargetTypeCode defined for '{0}'", this.GetType().Name));
                return TargetTypeCodes[this.GetType().Name];
            }
        }

        //
        //  Virtual Properties
        //
        public virtual bool IsOpen { get; protected set; }


        // ======================================================================================================
        //
        //  Methods
        //
        // ======================================================================================================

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
                        GetType().Name, Name));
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
                        GetType().Name, Name),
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


        /// <summary>
        /// OpenImplSpecific performs any target implementation specific tasks required when opening this target
        /// </summary>
        /// <returns>boolean true value is successful</returns>
        protected virtual bool OpenImplSpecific()
        {
            throw new NotImplementedException();
        }

        public virtual void Close()
        {
            //OpenFailures = 0;
        }

        //public TargetBase Copy()
        //{
        //    return (TargetBase) this.MemberwiseClone();
        //}

        public virtual void SubmitQuery(TargetRequest tReq)
        {
            //TODO: tReq.RequestingTU.WorkQueueCtl.EnqueueRequest(tReq);
        }

        public virtual TQueueTaskCompletionStatus ExecuteTargetRequest(TargetRequest tReq)
        {
            throw new NotImplementedException();
        }

        // ==========================================================================================================
        //
        //  Constructors
        //
        // ==========================================================================================================
        public TargetBase(string targetName, List<DvrGroupRow> trgtGrpRows, string[] colNames = null)
        //public TargetBase(string name, ALCredential credential, int maxOpenAttempts)
            : base()
        {
            Name = targetName;
            //Credential = credential;
            //_maxOpenAttempts = maxOpenAttempts;

            IsOpen = false;

            int trgtTypeCode = 0;

            //  Ensure that we have a list of all Target types
            //
            if (!TargetTypeCodes.TryGetValue(this.GetType().Name, out trgtTypeCode))
            {
                List<Inventory_CodeList> clTargetSql = RepCache.LoadInventoryCodelists(this.GetType().BaseType.Name,
                    this.GetType().Name);
                if (clTargetSql.Count != 1)
                    throw new ApplicationException(string.Format("Cannot load CodeList for [{0}] {1}", this.GetType().BaseType.Name,
                        this.GetType().Name));
                TargetTypeCodes.TryAdd(this.GetType().Name,
                    trgtTypeCode); // Add the new type code to our operational list
            }

            //  Does this target already exist in our inventory?  If not, create a new one
            //
            Inventory_Target iTrgt = RepCache.GetInventoryTarget(targetName, trgtTypeCode);
            //List<Inventory_Target> ivTargets = RepCache.LoadInventoryTargets(targetName,
            //    trgtTypeCode);
            //if (ivTargets.Count == 0)
            if (iTrgt == null)
            {
                iTrgt = RepCache.CreateInventoryTarget(targetName, trgtTypeCode);
            }

            Code = iTrgt.ID;
        }

        public TargetBase()
        {
            Code = 0;
            IsOpen = false;
        }

    }
}
