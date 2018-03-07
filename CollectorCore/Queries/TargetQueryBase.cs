using System;
using System.Collections.Generic;

namespace CollectorCore
{
    // ================================================================================================================
    //
    //  Enumerations
    //
    // ================================================================================================================

    public enum TargetQueryPersistScope
    {
        Unknown = 0,
        Phase = 5, // Temporary - Visible only during this task phase
        Task = 4, // Temporary - Visible only to this task

        Site = 2, // Permanent - Visible to only this site
        Global = 1 // Permanent - Visible to all sites
    }


    public class TargetQueryBase
    {
        // ================================================================================================================
        //
        //  Properties
        //
        // ================================================================================================================

        //
        //  Query Properties
        //
        public MonitorControl MC { get; protected set; }

        public ConfigQuery CnfQuery { get; private set; }

        protected virtual Type TargetType
        {
            get { throw new NotImplementedException(); } // Return the type of TargetBase variant that is associated with this TargetQuery
        }

        // ================================================================================================================
        //
        //  Static Methods
        //
        // ================================================================================================================
        //

        public static TargetQueryBase CreateTargetQuery(MonitorControl mc, ConfigQuery cnfQuery)
        {
            //
            //  Determine the query type provider
            //
            Type derivedType = mc.ModMgr.GetDerivedClassType("TargetQueryBase", cnfQuery.ProviderName);
            if (derivedType == null)
                throw new ApplicationException(string.Format("Unknown TargetQuery type -> {0}", cnfQuery.ProviderName));

            //
            //  Now create the TargetQuery object
            //
            TargetQueryBase newTrgtQry = (TargetQueryBase) Activator.CreateInstance(derivedType,
                new object[]{
                    mc,
                    cnfQuery
                }); // Instantiate the QueryBase derived object

            return newTrgtQry;
        }


        // ================================================================================================================
        //
        //  Methods 
        //
        // ================================================================================================================

        /// <summary>
        /// Obtain the TargetBase derived object that correspnds to the targetName given and of the type
        /// requires by this TargetQueryBase derived class.
        /// </summary>
        /// <param name="targetName">string with the full target name</param>
        /// <returns>Reference to the obtained Target object</returns>
        public virtual TargetBase GetTarget(string targetName)
        {
            TargetBase trgt = TargetBase.GetTarget(MC, TargetType, targetName);
            return trgt;
        }

        //public virtual void SubmitRequest(TargetRequest tReq, TargetBase trgt = null)
        //{
        //    tReq.Target.SubmitQuery(tReq);
        //}


        // ===================================================================================
        //
        //  Constructors
        //
        public TargetQueryBase(MonitorControl mc, ConfigQuery cnfQry)
        {
            CnfQuery = cnfQry; // Save the ref to the parsed query config info
            MC = mc;
        }

        public TargetQueryBase() { }
    }

}
