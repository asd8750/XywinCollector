using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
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
    /// The TargetBase class and derived classes hold the non-changing, common information needed by all TargetConnection
    /// objects that are employed by the individual worker threads to actually contact and interact with the read target
    /// sources of information. 
    /// There is only one TargetBase derived instance per information target.  There are as many TargetConnectionBase derived 
    /// instances as there are concurrent connections to the target.  The TargetConnectionBase deived instances all refer back
    /// to the single common TargetBase derived root instance for the specific target.
    /// 
    /// </summary>
    public class TargetBase
    {
        //
        //  Public properties
        //
        public string Name { get; protected set; } // Target name

        public int Code { get; protected set; } // Target specific code number
        public int TypeCode = 0; // Type code for the specific 
        public int MaxOpenAttempts { get; private set; } // Max number of open attempts

        public Dictionary<string, string> PersistedProperties = new Dictionary<string, string>(); // Persisted target properties -- format per inherited class

        //  Global target state information
        //
        public object TargetLock = new object();  // Lock used when updating Target status information

        public int OpenFailures { get; set; }  // Count of consecutive Open failures
        public bool IsTargetUnreachable = false;  // Set false if future opens are to be avoided
        public Exception LastException = null; // Last exception caught during an open attempt

        protected Inventory_Target InventoryTarget = null;  // Reference to the repository Inventory.Target record
        protected Logging_TargetOpen OpenStatusRecord = null;


        // ==========================================================================================================
        //
        //  Static Methods
        //
        // ==========================================================================================================

        public static TargetBase GetTarget(MonitorControl mc, Type derivedTargetType, string targetName, Dictionary<string, string> extraProps = null)
        {
            TargetBase newTarget = null;

            if (derivedTargetType == typeof(TargetBase))
                throw new ApplicationException("Trying to directly instantiate a TargetBase"); // Do NOT instantiate the base TargetBase class

            Inventory_CodeList cl = RepCache.GetInventoryCodelists("TargetBase", derivedTargetType.Name).FirstOrDefault();

            if (cl == null)
                throw new ApplicationException(string.Format("GetTarget: Unknown target type - '{0}'", derivedTargetType.Name));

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
        //  TargetBase -- Methods
        //
        // ======================================================================================================
        public virtual TargetConnectionBase CreateTargetConnection()
        {
            throw new NotImplementedException();    
        }


        public void UpdateStatus(TargetConnectionBase tcb, DateTime openStart, DateTime openEnd)
        {
            lock (TargetLock)
            {
                OpenStatusRecord = RepCache.LogTargetOpenStatus(this,
                    openStart,
                    openEnd,
                    (tcb.IsOpen) ? 0 : 1,
                    OpenFailures,
                    tcb.LastException);
                RepCache.SubmitChanges();
            }
        }


        // ======================================================================================================
        //
        //  TargetBase -- Data Translation Methods
        //
        // ======================================================================================================

        /// <summary>
        /// Return a string with the Repository datatype specification of the specified target data column
        /// </summary>
        /// <param name="rCol">Reference to the ResultSigntureCol of the data table</param>
        /// <returns>string containing text data type specification</returns>
        public virtual string GetPersistSpec(ResultSignatureCol rCol)
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// Rturn a string with the name of the CLR datatype that corresponds and will hold the data from the target data table column
        /// </summary>
        /// <param name="rCol">Reference to the ResultSigntureCol of the data table</param>
        /// <returns>String with the .Net CLR datatype that will internally hold the source data column</returns>
        public virtual string GetClrType(ResultSignatureCol rCol)
        {
            throw new NotImplementedException();
        }

        public virtual DataTable LoadTable(TargetRequest tReq)
        {
            throw new NotImplementedException();
        }

        public virtual ResultSignature GenerateResultSignature(SqlDataReader rdrSig, DataTable schTab)
        {
            throw new NotImplementedException();
        }




        // ==========================================================================================================
        //
        //  TargetBase Constructors
        //
        // ==========================================================================================================
        protected TargetBase(MonitorControl mc, string targetName, int targetTypeCode, Dictionary<string, string> extraProps, object invObj)
        {
            Name = targetName;  // Save the target full name
            TypeCode = targetTypeCode;

            InventoryTarget = invObj as Inventory_Target; // Save the reference to the associated data row from [Inventory].[Target] table
            if (InventoryTarget == null)
                throw new ApplicationException("Null Inventory_Target reference");

            Code = InventoryTarget.ID; // Target code unique to this target

            MaxOpenAttempts = 1; //TODO: Hook into global maximum config settings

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

        }

    }
}
