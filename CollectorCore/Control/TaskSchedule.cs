using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;


namespace CollectorCore
{
    public class ScheduleWindow
    {
        public bool Enabled { get; private set; }
        public TimeSpan WindowStart { get; private set; }
        public TimeSpan WindowEnd { get; private set; }
        public TimeSpan Repeat { get; set; }

        public ScheduleWindow(TimeSpan? repeat = null, bool? enabled = true) : this(new TimeSpan(0), new TimeSpan(1, 0, 0, 0), repeat, enabled )
        { } 

        public ScheduleWindow(TimeSpan windowStart, TimeSpan? windowEnd = null, TimeSpan? repeat = null, bool? enabled = true)
        {
            Enabled = enabled ?? true;
            WindowStart = windowStart;  // Start at zero milliseconds past midnight
            WindowEnd = windowEnd ?? new TimeSpan(1,0,0,0); // End at midnight the next night
            Repeat = repeat ?? new TimeSpan(99999, 0, 0, 0);  // Don't repeat for a really long time
        }
    }



    /// <summary>
    /// The TaskSchedule class describes the overall schedule setttings and defaults.
    /// </summary>
    public class TaskSchedule
    {
        //private ScheduleWindow Default_Full_Day;
        private TimeSpan _repeat = new TimeSpan(99999, 0, 0, 0);

        //  Public Properties
        //
        public string Name { get; private set; } // Schedule name
        public bool Enabled { get; private set; } // 

        public TimeSpan InitDelay { get; set; } // Delay for the first time
        public TimeSpan NextTaskDelay { get; set; } // Gap in time required between executions of this Task

        public readonly List<ScheduleWindow> SWindows = new List<ScheduleWindow>();
            // Configured schedule windows

        public TimeSpan Repeat { get; private set; } // Default repeat delay for this schedule

        public bool IsSchedulable
        {
            get { return Enabled && CurrentSchedule.Enabled; } // Return true if task should be schedulable
        }

        public ScheduleWindow CurrentSchedule
        {
            get // True if current time is within the defined time window
            {
               return GetSchedule(DateTime.Now);
            }
        }

        public ScheduleWindow GetSchedule(DateTime startDTime)
        {
            TimeSpan sinceMidnight = startDTime.TimeOfDay;

            ScheduleWindow validWindow =
                SWindows.Where(w => (w.WindowStart <= sinceMidnight) && (w.WindowEnd > sinceMidnight))
                    .OrderBy(w => (w.WindowEnd - w.WindowStart).Ticks).FirstOrDefault();

            return validWindow;
        }

        public DateTime NextStartTime(DateTime? startDate = null)
        {
            DateTime curDTime = startDate ?? DateTime.Now;
            return curDTime + GetSchedule(curDTime).Repeat;
        }


        //  Constructors
        //
        public TaskSchedule(string name, List<ScheduleWindow> sWindows, bool enabled, TimeSpan? repeat)
            : this ()
        {
            //ScheduleWindow defSchedWindow;

            Name = name;
            Enabled = enabled;
            Repeat = repeat ?? new TimeSpan(99999, 0, 0, 0); // Default repeat time for this schedule

            if ((sWindows == null) || (sWindows.Count == 0))
            {
                SWindows.Add(new ScheduleWindow(new TimeSpan(0), new TimeSpan(1, 0, 0, 0), Repeat, enabled));
            }
            else
            {
                SWindows.AddRange(sWindows);
                SWindows.Add(new ScheduleWindow(new TimeSpan(0), new TimeSpan(1, 0, 0, 0), Repeat, false));
            }
        }

        public TaskSchedule()
        {
            InitDelay = new TimeSpan(0,0,0);  // No initial delay
            NextTaskDelay = new TimeSpan(0,0,0);  // No Inter task time delay
        }
    }
}
