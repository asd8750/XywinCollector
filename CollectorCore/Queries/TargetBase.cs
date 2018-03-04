using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;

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


    /// <summary>
    /// The TargetConnectionBase holds all objects needed for a worker thread to contact the Target and submit queries.
    /// While the TargetBase class contains Target information of use to the workers, the objects providing the actual
    /// connection, connection state and query submission are contained in the TargetConnectionBase derived object.
    /// Each derived TargetBase class must provide a derived class from the TargetConnectionBase.
    /// </summary>
    public class TargetConnectionBase : IDisposable
    {
        public TargetBase Target { get; private set; } // Reference to the parent Target object

        public virtual bool IsOpen
        {
            get => throw new NotImplementedException();
            protected set => throw new NotImplementedException();
        }


        public virtual TReqReturnStatus Open()
        {
            DateTime openStart = DateTime.Now; //  Time last Open attempted
            DateTime openEnd = DateTime.Parse("1900-01-01");  // Time Last open completed

            Exception LastException = null;  // Last exception captured during an open attempt


            try
            {
                IsOpen = false;
                LastException = null;
                if (!Target.IsTargetUnreachable)
                    IsOpen = OpenImplSpecific(); // Invoke the derived Target specific open logic
                else
                    LastException = new ApplicationException(
                        string.Format("{0} \"{1}\" unreachable", GetType().Name, Name));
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
                    LastException = new ApplicationException(
                        string.Format("{0} \"{1}\" too many Open failures", GetType().Name, Name),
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
                ? TReqReturnStatus.Success
                : (TReqReturnStatus.Failure |
                   ((IsTargetUnreachable) ? TReqReturnStatus.DisposeQueuedRequests : 0));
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
            throw new NotImplementedException();
        }

        public TargetConnectionBase(TargetBase target)
        {
            Target = target;
        }

        public void Dispose() { }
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

        //public static TargetBase GetTarget(MonitorControl mc, TargetQueryBase qry, string targetName, Dictionary<string, string> extraProps = null)
        //{
        //    return GetTarget(mc, qry.TargetType, targetName, extraProps);
        //}


        public static TargetBase GetTarget(MonitorControl mc, Type derivedTargetType, string targetName, Dictionary<string, string> extraProps = null)
        {
            TargetBase newTarget = null;

            if (derivedTargetType == typeof(TargetBase))
                throw new ApplicationException("Trying to directly instantiate a TargetBase"); // Do NOT instantiate the base TargetBase class

            Inventory_CodeList cl = RepCache.GetInventoryCodelists("TargetBase", derivedTargetType.Name).FirstOrDefault();

            if (cl == null)
                throw new ApplicationException(string.Format("GetTarget: Unknown target type - '{0}'", derivedTargetType.Name));

            //int newTargetTypeCode = cl.ItemCode;

            //Inventory_Target ivTarget = RepCache.GetInventoryTarget(targetName, derivedTargetType.Name);
            //if (ivTarget == null)
            //throw new ApplicationException(string.Format("GetTarget: No Inventory_Target '{0}':'{1}'", targetName, derivedTargetType.Name));

            //  Obtain the globally used TargetBase object of this specific Target.  Instantiate one if not in cache.
            //
            newTarget =
                (TargetBase) mc.GetCachedObject(derivedTargetType.Name,
                    targetName,
                    // Anonymous function to instantiate the needed Target.  
                    () =>
                        {
                        TargetBase nTrgt = null;
                        Inventory_Target ivTarget = RepCache.GetInventoryTarget(targetName, derivedTargetType.Name); // Query the repository inventory
                        if (ivTarget != null)
                        {
                            //throw new ApplicationException(string.Format("GetTarget: No Inventory_Target '{0}':'{1}'", targetName, derivedTargetType.Name));
                            nTrgt = (TargetBase) Activator.CreateInstance(derivedTargetType,
                                new object[]{
                                    mc,
                                    targetName,
                                    cl.ItemCode,
                                    extraProps,
                                    ivTarget
                                });
                        }
                        return nTrgt; // Return 
                        }); // Instantiate the QueryBase derived object                  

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

        public bool IsTargetUnreachable = false;  // Set false if future opens are to be avoided
        public int OpenFailures { get; protected set; }  // Count of consecutive Open failures
        public Exception LastException = null; // Last exception caught during an open attempt

        public Dictionary<string,string> PersistedProperties = new Dictionary<string, string>(); // Persisted target properties -- format per inherited class

        protected Inventory_Target InventoryTarget = null;  // Reference to the repository Inventory.Target record


        //  Private properties
        //
        private int _maxOpenAttempts = 1; // Max number of open attempts

        protected Logging_TargetOpen OpenStatusRecord = null;

        //
        //  Virtual Properties
        //
        //
        //public virtual bool IsOpen { get; protected set; }


        // ======================================================================================================
        //
        //  Methods
        //
        // ======================================================================================================

        /// <summary>
        /// OpenImplSpecific performs any target implementation specific tasks required when opening this target
        /// </summary>
        /// <returns>boolean true value is successful</returns>
        //protected virtual bool OpenImplSpecific()
        //{
        //    throw new NotImplementedException();
        //}

        //public virtual void Close() { }

        public virtual void SubmitQuery(TargetRequest tReq)
        {
            throw new NotImplementedException();
        }


        //public virtual TReqReturnStatus Open()
        //{
        //    DateTime openStart = DateTime.Now;
        //    DateTime openEnd = DateTime.Parse("1900-01-01");

        //    try
        //    {
        //        IsOpen = false;
        //        LastException = null;
        //        if (!IsTargetUnreachable)
        //            IsOpen = OpenImplSpecific(); // Invoke the derived Target specific open logic
        //        else
        //            LastException = new ApplicationException(
        //                string.Format("{0} \"{1}\" unreachable", GetType().Name, Name));
        //        if (IsOpen)
        //            OpenFailures = 0; // Open has worked, clear fail count
        //    }

        //    catch (Exception openException)
        //    {
        //        LastException = openException; // Save the exception
        //        OpenFailures++;
        //        if (OpenFailures >= _maxOpenAttempts)
        //        {
        //            IsTargetUnreachable = true;
        //            LastException = new ApplicationException(
        //                string.Format("{0} \"{1}\" too many Open failures", GetType().Name, Name),
        //                LastException);
        //        }
        //    }

        //    finally
        //    {
        //        openEnd = DateTime.Now;
        //        OpenStatusRecord = RepCache.LogTargetOpenStatus(this,
        //            openStart,
        //            openEnd,
        //            (IsOpen) ? 0 : 1,
        //            OpenFailures,
        //            (IsOpen) ? null : LastException);
        //        RepCache.SubmitChanges();
        //    }

        //    return (IsOpen)
        //        ? TReqReturnStatus.Success
        //        : (TReqReturnStatus.Failure |
        //           ((IsTargetUnreachable) ? TReqReturnStatus.DisposeQueuedRequests : 0));
        //}


        public virtual TReqReturnStatus ExecuteTargetRequest(TargetRequest tReq)
        {
            throw new NotImplementedException();
        }


        // ==========================================================================================================
        //
        //  TargetBase Constructors
        //
        // ==========================================================================================================
        protected TargetBase(MonitorControl mc, string targetName, int targetTypeCode, Dictionary<string, string> extraProps, object invObj)
        //    : this()
        {
            Name = targetName;  // Save the target full name
            TypeCode = targetTypeCode;

            InventoryTarget = invObj as Inventory_Target; // Save the reference to the associated data row from [Inventory].[Target] table
 
            if (InventoryTarget == null)
                throw new ApplicationException("Null Inventory_Target reference");

            Code = InventoryTarget.ID; // Target code unique to this target

            //  Decode the JSON information in PersistedProperties, if present, into a Dictionary
            //
            if (!string.IsNullOrEmpty(InventoryTarget.ExtendedProperties))
            {
                List<List<string>> exPropsB = new List<List<string>>();
                MemoryStream msB = new MemoryStream(Encoding.UTF8.GetBytes(InventoryTarget.ExtendedProperties));
                DataContractJsonSerializer jSerB = new DataContractJsonSerializer(exPropsB.GetType());
                exPropsB = jSerB.ReadObject(msB) as List<List<string>>;
                msB.Close();

                PersistedProperties = exPropsB.Select(ll => new { Key = ll[0], Value = ll[1] }).ToDictionary(td => td.Key, td => td.Value);    
            }

            //  Decode any additional supplied properties for new values and overrides
            //
            //TODO: Decode 'extraProps'
            //
        }

        //protected TargetBase()
        //{
        //    IsOpen = false;          
        //}

    }
}
