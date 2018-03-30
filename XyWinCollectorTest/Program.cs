/*============================================================================
 * File:     Program.cs
 * 
 * Summary:  Main Test program for the datacollector program
 * Version:  .Net 4.0
 * ------------------------------------------------------------------------------
 * Written by Fred A. LaForest
 * 
 * (c) 2015, Alger Software Designs LLC. All rights reserved.
 * 
 * You may alter this code for your own *non-commercial* purposes. You may
 * republish altered code as long as you include this copyright and give due
 * credit, but you must obtain prior permission before blogging this code.
 * 
 * THIS CODE AND INFORMATION ARE PROVIDED "AS IS" WITHOUT WARRANTY OF 
 * ANY KIND, EITHER EXPRESSED OR IMPLIED, INCLUDING BUT NOT LIMITED 
 * TO THE IMPLIED WARRANTIES OF MERCHANTABILITY AND/OR FITNESS FOR A
 * PARTICULAR PURPOSE
 * ============================================================================*/

using System;
using System.IO;
using System.Reflection;

using CollectorCore;

namespace MonitorTest
{
    class Program
    {
        private static void Main(string[] args)
        {
            int paramNum = 0;
            //bool flgDiscover = false;
            //bool flgCollect = false;

            string configFilePath = "";
            string strDefaultDir = Path.GetDirectoryName(Assembly.GetEntryAssembly().Location); // Default config dir is in the assembly folder

            // Spin through the command line options
            //
            if (args.GetUpperBound(0) < 0)
            {
                Console.WriteLine("usage: MainDataCollector -discover -collect");
                return;
            }
            else
            {
                for (int idx = 0; idx <= args.GetUpperBound(0); idx++)
                {
                    string argName = args[idx].ToLower();
                    if (argName.Substring(0, 1) == "-")
                        switch (argName)
                        {
                            case "-discover":
                                //flgDiscover = true; // Set the discover flag
                                break;

                            case "-collect":
                                //flgCollect = true; // Set collect data flag
                                break;

                            case "-xmlDir":
                                strDefaultDir = args[++idx];
                                if (!Directory.Exists(strDefaultDir))
                                    throw new ApplicationException(string.Format("Directory '{0}' does not exist", strDefaultDir));
                                break;

                            default:
                                Console.WriteLine("usage: MainDataCollector -discover -collect");
                                return;
                        }

                    else
                    {
                        switch (paramNum++)
                        {
                            case 0:
                                configFilePath = args[idx++]; // Get the path
                                if (!File.Exists(configFilePath))
                                    throw new ApplicationException(
                                        string.Format(
                                            "Cannot find data collector XML configuration file: {0}",
                                            configFilePath));

                                break;
                        }
                    }
                }
            }

            //  
            //  Initialize the Monitor Control object
            //
            MonitorControl MC = new MonitorControl(configFilePath, (!string.IsNullOrEmpty(strDefaultDir) ? strDefaultDir : new FileInfo(configFilePath).Directory.FullName));
            MC.ScheduleWork();
        }
    }
}
 