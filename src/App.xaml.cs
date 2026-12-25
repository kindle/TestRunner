//-------------------------------------------------------------------------------------------------
// <copyright file="App.xaml.cs" company="Microsoft" author="Bailin Wei">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------

namespace TestRunner
{
    using System;
    using System.IO;
    using System.Runtime.InteropServices;
    using System.Text;
    using System.Threading;
    using System.Windows;

    using TestRunner.Utilities;
    using TestRunner.Views;

    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        /// <summary>
        /// Mutex name 
        /// </summary>
        private const string MutexName = "Microsoft.Bailin.TPMS";

        /// <summary>
        /// Main function
        /// </summary>
        [STAThread]
        public static int Main(string[] args)
        {
            string configPath = null;
            string testBitsPath = null;
            if (args.Length > 0)
            {
                EnsureConsole();
                TestRunner.ViewModels.LoggerViewModel.LogToConsole = true;
                PrintBanner();
                if (IsHelpRequested(args))
                {
                    PrintHelp();
                    return 0;
                }

                string error;
                if (!TryParseCommandLine(args, out configPath, out testBitsPath, out error))
                {
                    Console.Error.WriteLine("Error: " + error);
                    PrintHelp();
                    return 2;
                }

                if (!File.Exists(configPath))
                {
                    Console.Error.WriteLine("Error: config file not found: " + configPath);
                    return 2;
                }

                if (!File.Exists(testBitsPath))
                {
                    Console.Error.WriteLine("Error: test assembly not found: " + testBitsPath);
                    return 2;
                }

                SettingsHelper.SetConfigFilePath(configPath);
                Console.WriteLine("Running locally: " + testBitsPath);
            }

            bool isNew;

            using (new Mutex(false, MutexName, out isNew))
            {
                if (isNew)
                {
                    try
                    {
                        var app = new App();
                        var mainWindow = new MainWindow();
                        if (args.Length > 0)
                        {
                            mainWindow.ShowInTaskbar = false;
                            mainWindow.WindowState = WindowState.Minimized;
                            mainWindow.CommandLineRunCompleted += exitCode => app.Shutdown(exitCode);
                            mainWindow.Loaded += (sender, eventArgs) =>
                            {
                                mainWindow.Hide();
                                mainWindow.RunFromCommandLine(testBitsPath);
                            };
                        }

                        return app.Run(mainWindow);
                    }
                    catch (Exception ex)
                    {
                        if (args.Length > 0)
                        {
                            Console.Error.WriteLine(ex);
                            return 1;
                        }

                        MessageBox.Show(ex.ToString());
                    }
                }
                else if (args.Length > 0)
                {
                    Console.Error.WriteLine("Error: TestRunner is already running; the command-line run was not started.");
                    return 1;
                }
            }

            return 0;
        }  

        private static bool IsHelpRequested(string[] args)
        {
            foreach (string arg in args)
            {
                if (arg == "?" || arg == "-?" || arg == "--help" || arg == "/?")
                {
                    return true;
                }
            }

            return false;
        }

        private static bool TryParseCommandLine(string[] args, out string configPath, out string testBitsPath, out string error)
        {
            configPath = null;
            testBitsPath = null;
            error = null;

            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                string option;
                string value;

                int equalsIndex = arg.IndexOf('=');
                if (equalsIndex > 0 && (arg.StartsWith("--", StringComparison.Ordinal) || arg.StartsWith("-c:", StringComparison.OrdinalIgnoreCase) || arg.StartsWith("-t:", StringComparison.OrdinalIgnoreCase)))
                {
                    option = arg.Substring(0, equalsIndex);
                    value = arg.Substring(equalsIndex + 1);
                }
                else if (arg.StartsWith("c:", StringComparison.OrdinalIgnoreCase) || arg.StartsWith("t:", StringComparison.OrdinalIgnoreCase))
                {
                    option = arg.Substring(0, 1);
                    value = arg.Substring(2);
                }
                else if (arg.StartsWith("-c:", StringComparison.OrdinalIgnoreCase) || arg.StartsWith("-t:", StringComparison.OrdinalIgnoreCase))
                {
                    option = arg.Substring(0, 2);
                    value = arg.Substring(3);
                }
                else
                {
                    option = arg;
                    value = null;
                }

                bool isConfig = option.Equals("--config", StringComparison.OrdinalIgnoreCase) || option.Equals("-c", StringComparison.OrdinalIgnoreCase) || option.Equals("c", StringComparison.OrdinalIgnoreCase);
                bool isTestBits = option.Equals("--test-bits", StringComparison.OrdinalIgnoreCase) || option.Equals("-t", StringComparison.OrdinalIgnoreCase) || option.Equals("t", StringComparison.OrdinalIgnoreCase);
                if (!isConfig && !isTestBits)
                {
                    error = "unknown argument: " + arg;
                    return false;
                }

                if (string.IsNullOrWhiteSpace(value))
                {
                    if (i + 1 >= args.Length)
                    {
                        error = "missing path after " + arg;
                        return false;
                    }

                    value = args[++i];
                }

                try
                {
                    value = Path.GetFullPath(value);
                }
                catch (ArgumentException)
                {
                    error = "invalid path: " + value;
                    return false;
                }
                catch (NotSupportedException)
                {
                    error = "invalid path: " + value;
                    return false;
                }
                catch (PathTooLongException)
                {
                    error = "path is too long: " + value;
                    return false;
                }
                if (isConfig)
                {
                    if (configPath != null)
                    {
                        error = "config was specified more than once";
                        return false;
                    }

                    configPath = value;
                }
                else
                {
                    if (testBitsPath != null)
                    {
                        error = "test bits were specified more than once";
                        return false;
                    }

                    testBitsPath = value;
                }
            }

            if (configPath == null || testBitsPath == null)
            {
                error = "both --config and --test-bits are required for a local run";
                return false;
            }

            return true;
        }

        private static void PrintHelp()
        {
            Console.WriteLine("Usage: TestRunner.exe --config <config.ini> --test-bits <test-assembly.dll | pytest.ini>");
            Console.WriteLine();
            Console.WriteLine("Run all non-ignored tests from one assembly locally. Option order does not matter.");
            Console.WriteLine("  --config, -c <path>       INI file; [RunSettings] AutoSendEmail controls report email.");
            Console.WriteLine("  --test-bits, -t <path>    Test assembly or Python project path (for example, ccc.test.dll or pytest.ini).");
            Console.WriteLine("  c:<path> and t:<path>     Short aliases are also supported.");
            Console.WriteLine("  ?, --help                 Show this help.");
            Console.WriteLine();
            Console.WriteLine("Examples:");
            Console.WriteLine("  TestRunner.exe --test-bits \"C:\\tests\\ccc.test.dll\" --config \"C:\\tests\\config.ini\"");
            Console.WriteLine("  TestRunner.exe c:\"C:\\tests\\config.ini\" t:\"C:\\tests\\ccc.test.dll\"");
        }

        private static void PrintBanner()
        {
            ConsoleColor originalColor = Console.ForegroundColor;
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine();
            Console.WriteLine("::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::");
            Console.WriteLine("::  Unleash The Tests!                                        ::");
            Console.WriteLine("::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::");
            Console.WriteLine(":::::::::: :::::::::: ::::::::: ::::::::::");
            Console.WriteLine("    ::     ::          ::            ::");
            Console.WriteLine("    ::     ::          ::            ::");
            Console.WriteLine("    ::     :::::::     :::::::       ::");
            Console.WriteLine("    ::     ::               ::       ::");
            Console.WriteLine("    ::     ::               ::       ::");
            Console.WriteLine("    ::     ::          :::  ::       ::");
            Console.WriteLine("    ::     ::::::::::   ::::::       ::");
            Console.WriteLine();
            Console.WriteLine("::::::::   ::    ::  ::    ::  ::    ::  ::::::::::  :::::::: ");
            Console.WriteLine("::     ::  ::    ::  :::   ::  :::   ::  ::          ::     ::");
            Console.WriteLine("::::::::   ::    ::  :: :  ::  :: :  ::  :::::::     :::::::: ");
            Console.WriteLine("::  ::     ::    ::  ::  : ::  ::  : ::  ::          ::  ::");
            Console.WriteLine("::   :::    ::::::   ::   :::  ::   :::  ::::::::::  ::   :::");
            Console.WriteLine();
            Console.WriteLine("::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::");
            Console.WriteLine("::  Test Runner V {0,-43} ::", typeof(App).Assembly.GetName().Version.ToString(3));
            Console.WriteLine("::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::::");
            Console.WriteLine();
            Console.ForegroundColor = originalColor;
        }

        private static void EnsureConsole()
        {
            if (!AttachConsole(-1))
            {
                AllocConsole();
            }

            Console.OutputEncoding = Encoding.UTF8;
            Console.SetOut(new StreamWriter(Console.OpenStandardOutput(), Console.OutputEncoding) { AutoFlush = true });
            Console.SetError(new StreamWriter(Console.OpenStandardError(), Console.OutputEncoding) { AutoFlush = true });
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool AttachConsole(int processId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool AllocConsole();
    }
}
