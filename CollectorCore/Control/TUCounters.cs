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

        public int TotalActiveCount
        {
            get { return CountSubmitted - CountCompleted; } // Number of active submissions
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

        public void CountNewSubmit()
        {
            lock (CLock)
            {
                ++CountSubmitted; // Increment open request count
            }
        }

        public bool CountCompletion(bool isSuccessful, Int64 rowsReturned)
        {
            lock (CLock)
            {
                if (CountCompleted >= CountSubmitted)
                    throw new ApplicationException("CountComplete already equals CountSubmitted");
                if (!isSuccessful) ++CountErrored; // Count as error if not successful
                if (rowsReturned == 0) ++CountEmpty; // Add to empty count if no rows returned
                CountRows += rowsReturned; // Add to total row count
                ++CountCompleted; // Add to completion count
                return (CountCompleted >= CountSubmitted);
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
                CountSubmitted += newCounters.CountSubmitted;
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
