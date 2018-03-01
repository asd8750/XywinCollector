using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;

namespace CollectorCore
{

    public class WorkTimer
    {
        private TimerCallback _onCallback = null; // Reference to the callback method invoked  
        private Timer _wTimer = null;


        /// <summary>
        /// Create a recurring Windows timer 
        /// </summary>
        /// <param name="mc">Reference to </param>
        /// <param name="onTimer"></param>
        /// <param name="initDelayMs"></param>
        /// <param name="intervalMs"></param>
        public WorkTimer(MonitorControl mc, TimerCallback onTimer, int initDelayMs = 0, int intervalMs = 0)
        {
            _onCallback = onTimer;

            _wTimer =
                new System.Threading.Timer(_onCallback,
                    null,
                    (initDelayMs <= 0) ? mc.MConfig.TimerDelay : initDelayMs,
                    (intervalMs <= 0) ? mc.MConfig.TimerRepeat : intervalMs); // Create the Windows timer
        }


        public void Stop()
        {
            _wTimer.Change(int.MaxValue, int.MaxValue); // Close down thee timer

            _wTimer = null; // Null out the class refrences
            _onCallback = null;
        }

    }
}
