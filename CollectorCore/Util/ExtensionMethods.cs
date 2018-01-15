using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;

namespace CollectorCore
{
    public static class StringExtensionMethods
    {
        static public string Replace(this string str, string oldValue, string newValue, StringComparison comparison = StringComparison.InvariantCultureIgnoreCase)
        {
            StringBuilder sb = new StringBuilder();
            int previousIndex = 0;
            ;
            for (int index = 0; (index = str.IndexOf(oldValue, previousIndex, comparison)) != -1; previousIndex = index + oldValue.Length)
            {
                sb.Append(str.Substring(previousIndex, index - previousIndex));
                sb.Append(newValue);
            }
            sb.Append(str.Substring(previousIndex));
            return sb.ToString();
        }
    }


    public static class SqlExtensions
    {
        /// <summary>
        /// Use a parallel thread to open a SQL connect AND timeout after a user specified amount of time.
        /// 
        /// Taken from : Mark S. Rasmussen in Development
        ///              http://improve.dk/archive/2008/03/10/controlling-sqlconnection-timeouts.aspx
        /// </summary>
        /// <param name="conn">SQL connection</param>
        /// <param name="timeout">Timeout in milliseconds</param>
        public static void QuickOpen(this SqlConnection conn, int timeout)
        {
            // We'll use a Stopwatch here for simplicity. A comparison to a stored DateTime.Now value could also be used        
            Stopwatch sw = new Stopwatch();
            bool connectSuccess = false;

            // Try to open the connection, if anything goes wrong, make sure we set connectSuccess = false        
            Thread t = new Thread(delegate()
            {
                try
                {
                    sw.Start();
                    conn.Open();
                    connectSuccess = true;
                }
                catch { }
            });

            // Make sure it's marked as a background thread so it'll get cleaned up automatically
            t.IsBackground = true;
            t.Start();

            // Keep trying to join the thread until we either succeed or the timeout value has been exceeded 
            while (timeout > sw.ElapsedMilliseconds)
                if (t.Join(1))
                    break;

            // If we didn't connect successfully, throw an exception 
            if (!connectSuccess)
                throw new ApplicationException("SqlCommand QuickOpen timed out while trying to connect.");
        }
    }


}
