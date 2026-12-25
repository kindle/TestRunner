//-------------------------------------------------------------------------------------------------
// <copyright file="LoggerViewModel.cs" company="Microsoft" author="Bailin Wei">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------

namespace TestRunner.ViewModels
{
    using System.IO;
    using System.Text;
    using System.Windows.Media;
    using System.Windows.Threading;

    using TestRunner.Models;
    using System.ComponentModel;
    using System.Windows.Data;
    using System;

    /// <summary>
    /// Logger view model
    /// </summary>
    public class LoggerViewModel
    {
        private static readonly object LogFileLock = new object();
        private static string logFile;
        private static Dispatcher uiDispatcher;

        internal static bool LogToConsole { get; set; }

        /// <summary>
        /// Initializes a new instance of the LoggerViewModel class
        /// </summary>
        public LoggerViewModel()
        {
            uiDispatcher = Dispatcher.CurrentDispatcher;
            LogsModel = new LogsModel();
            this.LogsModelICollectionView = CollectionViewSource.GetDefaultView(LogsModel);
        }

        /// <summary>
        /// Gets or sets observable log list
        /// </summary>
        private static LogsModel LogsModel { get; set; }
        
        /// <summary>
        /// Gets or sets the data source for logs
        /// </summary>
        public ICollectionView LogsModelICollectionView { get; set; }

        /// <summary>
        /// Log with black foreground
        /// </summary>
        /// <param name="text"></param>
        public static void Log(string text)
        {
            Log(text, Colors.Black);
        }

        /// <summary>
        /// Log with specific foreground
        /// </summary>
        /// <param name="text"></param>
        /// <param name="color"></param>
        public static void Log(string text, Color color)
        {
            try
            {
                DateTime timestamp = DateTime.Now;
                string message = timestamp.ToString("hh:mm:ss tt: ") + text.Trim();

                if (LogToConsole)
                {
                    try
                    {
                        string outcome = color == Colors.Green ? "Passed" : color == Colors.Red ? "Failed" : null;
                        int outcomeIndex = outcome == null ? -1 : message.LastIndexOf(" " + outcome + " [", StringComparison.Ordinal);
                        if (outcomeIndex < 0 || Console.IsOutputRedirected)
                        {
                            Console.WriteLine(message);
                        }
                        else
                        {
                            Console.Write(message.Substring(0, outcomeIndex + 1));
                            ConsoleColor originalColor = Console.ForegroundColor;
                            try
                            {
                                Console.ForegroundColor = outcome == "Passed" ? ConsoleColor.Green : ConsoleColor.Red;
                                Console.Write(outcome);
                            }
                            finally
                            {
                                Console.ForegroundColor = originalColor;
                            }

                            Console.WriteLine(message.Substring(outcomeIndex + 1 + outcome.Length));
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine("Failed to write TestRunner console log: " + ex.Message);
                    }
                }

                WriteToLogFile(timestamp, message);

                // Any thread can log, but only the UI thread may change the list.
                // Other threads wait for it, so they cannot log faster than the window shows.
                Action addToList = () => LogsModel.Add(new Log
                {
                    Message = message,
                    MessageColor = color
                });
                if (uiDispatcher.CheckAccess())
                {
                    addToList();
                }
                else
                {
                    uiDispatcher.Invoke(DispatcherPriority.DataBind, addToList);
                }
            }
            catch (Exception ex)
            {
                // Do not call Log here: a repeated failure would never end.
                WriteToLogFile(DateTime.Now, "Failed to log a message: " + ex.Message);
            }
        }

        /// <summary>
        /// Starts a new log file for a test run
        /// </summary>
        public static void BeginTestRun()
        {
            string logDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs");

            lock (LogFileLock)
            {
                Directory.CreateDirectory(logDirectory);
                logFile = Path.Combine(logDirectory, "TestRunner_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".log");
                File.WriteAllText(logFile, string.Empty, Encoding.UTF8);
            }
        }

        private static void WriteToLogFile(DateTime timestamp, string message)
        {
            try
            {
                string logDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs");

                lock (LogFileLock)
                {
                    Directory.CreateDirectory(logDirectory);
                    if (logFile == null)
                    {
                        logFile = Path.Combine(logDirectory, "TestRunner_" + timestamp.ToString("yyyyMMdd_HHmm") + ".log");
                    }

                    File.AppendAllText(logFile, message + Environment.NewLine, Encoding.UTF8);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Failed to write TestRunner log file: " + ex.Message);
            }
        }

        /// <summary>
        /// Remove all logs
        /// </summary>
        public static void Clear()
        {
            LogsModel.Clear();
        }
    }
}
