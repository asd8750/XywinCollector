using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace CollectorCore
{

    /// <summary>
    /// The TargetConnectionBase holds all objects needed for a worker thread to contact the Target and submit queries.
    /// While the TargetBase class contains Target information of use to the workers, the objects providing the actual
    /// connection, connection state and query submission are contained in the TargetConnectionBase derived object.
    /// Each derived TargetBase class must provide a derived class from the TargetConnectionBase.
    /// </summary>
    public class TargetConnectionBase : IDisposable
    {
        public TargetBase Target { get; private set; } // Reference to the parent Target object
        public Exception LastException = null;  // Last exception captured during any target operation


        /// <summary>
        /// Return the provider specific repopsitory connection status.  (Read-only)
        /// </summary>
        public virtual bool IsOpen => throw new NotImplementedException();


        /// <summary>
        /// Open a connection to the target information source.  
        /// </summary>
        /// <returns></returns>
        public virtual TReqReturnStatus Open()
        {
            DateTime openStart = DateTime.Now; //  Time last Open attempted
            DateTime openEnd = DateTime.Parse("1900-01-01"); // Time Last open completed
            bool _status = false;  // Open status

            try
            {
                _status = false;
                LastException = null;
                if (!Target.IsTargetUnreachable)
                    _status = OpenImplSpecific(); // Invoke the derived Target specific open logic
                else
                    LastException = new ApplicationException(
                        string.Format("{0} \"{1}\" Skipped: Target is set unreachable", GetType().Name, Target.Name));
                if (_status)
                {
                    lock (Target.TargetLock)
                    {
                        Target.OpenFailures = 0; // Open has worked, clear fail count
                        Target.IsTargetUnreachable = false; // We reached it
                    }
                }
            }

            catch (Exception openException)
            {
                LastException = openException; // Save the exception
                lock (Target.TargetLock)
                {
                    Target.OpenFailures++;
                    if (Target.OpenFailures >= Target.MaxOpenAttempts)
                    {
                        Target.IsTargetUnreachable = true;
                        LastException = new ApplicationException(
                            string.Format("{0} \"{1}\" Skipped: Too many Open failures -- Now set unreachable", GetType().Name, Target.Name),
                            LastException);
                    }
                }
            }

            finally
            {
                openEnd = DateTime.Now;
                Target.UpdateStatus(this, openStart, openEnd);
            }

            return (_status)
                ? TReqReturnStatus.Success
                : (TReqReturnStatus.Failure | ((Target.IsTargetUnreachable) ? TReqReturnStatus.DisposeQueuedRequests : 0));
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


        public virtual TReqReturnStatus ExecuteTargetRequest(TargetRequest tReq)
        {
            throw new NotImplementedException();
        }


        public virtual void SubmitQuery(TargetRequest tReq)
        {
            throw new NotImplementedException();
        }


        //
        //  Constructors
        //
        public TargetConnectionBase(TargetBase target)
        {
            Target = target;
        }

        public void Dispose() { }
    }


}
