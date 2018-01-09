using System;

namespace CollectorCore
{

    /// <summary>
    /// Task Counters  -- Used at both the task unit and task unit controller level 
    /// </summary>
    public class TUCounters
    {
        protected object CLock = new object(); // Object lock

        public bool IsOpen { get; set; } // If true, these counters are still updateable

        public int CountTargets = 0; // Number of Targets 
        public int CountSubmitted = 0; // Total queries submitted
        public int CountCompleted = 0; // Total queries completed (success or fail)
        public int CountErrored = 0; // Number of queries that returned errors
        public int CountEmpty = 0; // Number of queries that did not return data
        public Int64 CountRows = 0; // Number of rows returned

        public bool IsCompleted
        {
            get { return (!IsOpen) && (CountCompleted >= CountSubmitted); } // Return true is closed and all submitted requests are completed
        }

        public void CountNewTargets()
        {
            if (!IsOpen)
                throw new ApplicationException("Cannot queue new target - Counter block is closed");
            else
                lock (CLock)
                {
                    ++CountTargets; // Increment target count
                }
        }

        public void CountNewRequest()
        {
            lock (CLock)
            {
                ++CountSubmitted; // Increment open request count
            }
        }

        public void CountRequestCompletion(bool wasSuccessful, Int64 rowsReturned)
        {
            lock (CLock)
            {
                if (CountCompleted >= CountSubmitted)
                    throw new ApplicationException("CountComplete already equals CountSubmitted");

                if (!wasSuccessful) ++CountErrored; // Count as error if the request was not successful
                if (rowsReturned == 0)
                    ++CountEmpty; // If no rows returned, increment empty request counter
                else
                    CountRows += rowsReturned; // Add to total rows returned count
                ++CountCompleted; // Add to request completion count
            }
        }

        public void CombineCounters(TUCounters newCounters)
        {
            if (newCounters.IsOpen)
                throw new ApplicationException("Counter block being combined is still open");
            if (newCounters.CountSubmitted != newCounters.CountCompleted)
                throw new ApplicationException("CountSubmitted not equal to CountCompleted");

            lock (CLock)
            {
                CountSubmitted += newCounters.CountSubmitted;  // Combine our request's counters with the task's counters
                CountCompleted += newCounters.CountCompleted;
                CountErrored += newCounters.CountErrored;
                CountEmpty += newCounters.CountEmpty;
                CountRows += newCounters.CountRows;
            }
        }

        public void Close()
        {
            IsOpen = false; // Mark this counter closed
        }

        public TUCounters()
        {
            IsOpen = true;
        }
    }

}
