using System;
using System.Data;
using System.Threading;

namespace CollectorCore
{
    public enum TargetRequestState
    {
        //  Make sure the steps are kept in chronological order
        //
        Prepare = 0,
        InTargetQueue,
        Executing,
        InPersistQueue,
        Persisting,
        Complete,
        MoveToNextState = 999
    }


    public class TargetRequest : IDisposable
    {
        //  Query environmental information
        //
        public TargetRequestState Status { get; set; }

        public TaskUnit RequestingTU { get; private set; }  // TaskUnit that submited this request
        public TargetBase Target; // Reference to target that will handle this request

        //  Query definition
        //
        public string QSrcText; // Final version of the query text to be submitted to the target
        public string CurrentQueryText = ""; // Current query text being executed
        public DateTime CaptureTime; // Requestor supplied time/date of information capture

        //  Information returned by the query
        //
        public ResultSignature ResultSignature = null; // Result signature of all returned tables
        public DataTable ResultTable = null;
        public Int64 RowsReturned = 0; // Number of data 
        public bool WasSuccessful = false; // True if the query perormed successfully

        public Exception CaughtException = null;  // Most recent exception caught by Target

        //public IDataReader ReqDataRdr = null;

        //  Query performance information
        //
        public DateTime TimeQueued; // When initially placed on target queue
        public DateTime TimeStart; // Time stamp for query length
        public DateTime TimeEnd;

        public object SingleResult = -1;
        public int RequeueCount = 0; // Incremented each time the request is requeued


        //
        //  Methods
        //
        public void CompleteRequest()
        {
            bool wasSuccessful = (this.CaughtException == null); // Set true if query is successful
            Int64 rowsReturned = (Int64) (ResultTable?.Rows.Count ?? 0); // Number of rows returned

            if (this.CaughtException != null) RepCache.StoreLoggingRequestException(this); // Store any captured exceptions to the logging table
            
            if (RequestingTU == null)
                throw new Exception("No RequestingTU found at request completion");
            RequestingTU.Counts.CountRequestCompletion(wasSuccessful, rowsReturned);  // log a request as completed
            RequestingTU.TaskUnitRequestCompleted();

            Dispose(); // Explicit Dispose to free up memory faster
        }


        //  Object disposal
        //
        public void Dispose()
        {
            if (ResultTable != null) // Dispose of any resulting DataTable
            {
                ResultTable.Clear();
                ResultTable.Dispose();
                ResultTable = null;
            }
            RequestingTU = null; // Clear any references to common objects
            Target = null;
            ResultSignature = null;
        }


        //
        //  Constructors
        //
        public TargetRequest(TaskUnit tskU, TargetBase target, string qrySrcStr, DateTime? captureTime = null)
            : this()
        {
            RequestingTU = tskU;
            Target = target;
            QSrcText = qrySrcStr;
            TimeStart = DateTime.Now; // Start the timer when the object is created
            CaptureTime = (DateTime) (captureTime ?? DateTime.Now);  //TODO: Fix starttime
        }

        public TargetRequest()
        {
            Status = TargetRequestState.Prepare;
        }
    }

}
