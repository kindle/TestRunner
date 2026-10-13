//-------------------------------------------------------------------------------------------------
// <copyright file="SettingsHelper.cs" company="Microsoft" author="Bailin Wei">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;

namespace TestRunner.Utilities
{
    using System.IO;
    using System.IO.IsolatedStorage;
    using System.Linq;
    using System.Net;
    
    using TestRunner.ViewModels;

    /// <summary>
    /// Settings helper
    /// </summary>
    public static class SettingsHelper
    {
        /// <summary>
        /// Isolated file name for settings
        /// </summary>
        private const string IsolatedFileNameForSettings = "FooStudioSettings";
        private const string IsolatedFileNameForRunSettings = "FooStudioRunSettings";
        private const string IsolatedFileNameForRecentTestBits = "FooStudioRecentTestBits";

        public const string DefaultServerPort = "14623";
        public const string DefaultSmtpHost = "corprelay.int.refinitiv.com";
        public const string DefaultSmtpPort = "25";

        public static void LoadRunSettings()
        {
            using (IsolatedStorageFile isf = IsolatedStorageFile.GetUserStoreForDomain())
            {
                if (!isf.FileExists(IsolatedFileNameForRunSettings))
                {
                    TestCasesViewModel.AutoSendEmail = true;
                    TestCasesViewModel.AutoRerunTimes = 0;
                    TestCasesViewModel.EmailTo = OfficeHelper.GetLocalAccount();
                    TestCasesViewModel.EmailCc = OfficeHelper.GetLocalAccount();
                    TestCasesViewModel.EmailSubject = "[{0}]::TestRunner: Automation - Test Report";
                    TestCasesViewModel.EmailSignature = "Real-time Application(RTA) Team";
                    return;
                }

                using (IsolatedStorageFileStream rawStream = isf.OpenFile(IsolatedFileNameForRunSettings, FileMode.Open))
                using (var reader = new StreamReader(rawStream))
                {
                    bool autoSendEmail;
                    int autoRerunTimes;
                    string savedAutoSendEmail = reader.ReadLine();
                    string savedAutoRerunTimes = reader.ReadLine();
                    TestCasesViewModel.AutoSendEmail = bool.TryParse(savedAutoSendEmail, out autoSendEmail) ? autoSendEmail : true;
                    TestCasesViewModel.AutoRerunTimes = int.TryParse(savedAutoRerunTimes, out autoRerunTimes) ? autoRerunTimes : 0;
                    TestCasesViewModel.EmailTo = reader.ReadLine() ?? OfficeHelper.GetLocalAccount();
                    TestCasesViewModel.EmailCc = reader.ReadLine() ?? OfficeHelper.GetLocalAccount();
                    TestCasesViewModel.EmailSubject = reader.ReadLine() ?? "[{0}]::TestRunner: Automation - Test Report";
                    TestCasesViewModel.EmailSignature = reader.ReadLine() ?? "Real-time Application(RTA) Team";
                }
            }
        }

        public static void SaveRunSettings()
        {
            using (IsolatedStorageFile isf = IsolatedStorageFile.GetUserStoreForDomain())
            using (IsolatedStorageFileStream rawStream = isf.CreateFile(IsolatedFileNameForRunSettings))
            using (var writer = new StreamWriter(rawStream))
            {
                writer.WriteLine(TestCasesViewModel.AutoSendEmail);
                writer.WriteLine(TestCasesViewModel.AutoRerunTimes);
                writer.WriteLine(TestCasesViewModel.EmailTo);
                writer.WriteLine(TestCasesViewModel.EmailCc);
                writer.WriteLine(TestCasesViewModel.EmailSubject);
                writer.WriteLine(TestCasesViewModel.EmailSignature);
            }
        }

        public static List<string> LoadRecentTestBitPaths()
        {
            var paths = new List<string>();
            using (IsolatedStorageFile isf = IsolatedStorageFile.GetUserStoreForDomain())
            {
                if (!isf.FileExists(IsolatedFileNameForRecentTestBits))
                {
                    return paths;
                }

                using (IsolatedStorageFileStream rawStream = isf.OpenFile(IsolatedFileNameForRecentTestBits, FileMode.Open))
                using (var reader = new StreamReader(rawStream))
                {
                    string encodedPath;
                    while ((encodedPath = reader.ReadLine()) != null)
                    {
                        try
                        {
                            string path = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(encodedPath));
                            if (!string.IsNullOrWhiteSpace(path))
                            {
                                paths.Add(path);
                            }
                        }
                        catch (FormatException)
                        {
                            // Ignore invalid entries and keep the remaining recent paths.
                        }
                    }
                }
            }

            return paths;
        }

        public static void SaveRecentTestBitPaths(IEnumerable<string> paths)
        {
            using (IsolatedStorageFile isf = IsolatedStorageFile.GetUserStoreForDomain())
            using (IsolatedStorageFileStream rawStream = isf.CreateFile(IsolatedFileNameForRecentTestBits))
            using (var writer = new StreamWriter(rawStream))
            {
                foreach (string path in paths)
                {
                    writer.WriteLine(Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(path)));
                }
            }
        }

        /// <summary>
        /// Save settings
        /// </summary>
        /// <param name="testBitPath">Test Bit path</param>
        /// <param name="testResultOutputPath">Test result output path</param>
        /// <param name="serverIP">Server IP</param>
        /// <param name="serverPort">Server port</param>
        /// <param name="smtpHost">SMTP host</param>
        /// <param name="smtpPort">SMTP port</param>
        /// <param name="testSettings">TestSettings file path</param>
        public static void SaveSettings(string testBitPath, string testResultOutputPath, string serverIP, string serverPort, string smtpHost, string smtpPort, string testSettings)
        {
            using (IsolatedStorageFile isf = IsolatedStorageFile.GetUserStoreForDomain())
            {
                using (IsolatedStorageFileStream rawStream = isf.CreateFile(IsolatedFileNameForSettings))
                {
                    var writer = new StreamWriter(rawStream);
                    writer.WriteLine(testBitPath);
                    writer.WriteLine(testResultOutputPath);
                    writer.WriteLine(serverIP);
                    writer.WriteLine(serverPort);
                    writer.WriteLine(testSettings);
                    writer.WriteLine(smtpHost);
                    writer.WriteLine(smtpPort);
                    writer.Close();
                }
            }
        }

        /// <summary>
        /// Load settings
        /// </summary>
        public static void LoadSettings()
        {
            using (IsolatedStorageFile isf = IsolatedStorageFile.GetUserStoreForDomain())
            {
                if (isf.FileExists(IsolatedFileNameForSettings))
                {
                    using (IsolatedStorageFileStream rawStream = isf.OpenFile(IsolatedFileNameForSettings, FileMode.Open))
                    {
                        var reader = new StreamReader(rawStream);

                        // Test Bits
                        var savedTestBitsFolder = reader.ReadLine();
                        TestCasesViewModel.TestBitFolder = GetDefaultTestBitsFolder(savedTestBitsFolder);
                        Environment.CurrentDirectory = TestCasesViewModel.TestBitFolder;
                        
                        // Test Resuts
                        var savedTestResultOutputFolder = reader.ReadLine();
                        TestCasesViewModel.TestResultOutputFolder = GetDefaultTestResultFolder(savedTestResultOutputFolder);
                        
                        // IP, Port and TestSettings
                        TestCasesViewModel.ServerIPAddress = reader.ReadLine();
                        string savedServerPort = reader.ReadLine();
                        TestCasesViewModel.ServerPort = string.IsNullOrWhiteSpace(savedServerPort) ? DefaultServerPort : savedServerPort;
                        TestCasesViewModel.SourceTestSettingsUrl = reader.ReadLine();
                        string savedSmtpHost = reader.ReadLine();
                        TestCasesViewModel.SmtpHost = string.IsNullOrWhiteSpace(savedSmtpHost) ? DefaultSmtpHost : savedSmtpHost;
                        string savedSmtpPort = reader.ReadLine();
                        TestCasesViewModel.SmtpPort = string.IsNullOrWhiteSpace(savedSmtpPort) ? DefaultSmtpPort : savedSmtpPort;
                        reader.Close();
                    }
                }
                else
                {
                    // default values
                    SaveSettings(GetDefaultTestBitsFolder(), GetDefaultTestResultFolder(), "", DefaultServerPort, DefaultSmtpHost, DefaultSmtpPort, "");
                    LoadSettings();
                }
            }
        }

        /// <summary>
        /// Delete settings
        /// </summary>
        public static void DeleteSettings()
        {
            using (IsolatedStorageFile isf = IsolatedStorageFile.GetUserStoreForDomain())
            {
                if (isf.FileExists(IsolatedFileNameForSettings))
                {
                    isf.DeleteFile(IsolatedFileNameForSettings);
                }
            }
        }

        public static IPAddress GetLocalIPAddress()
        {
            if (!System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable())
            {
                return null;
            }

            IPHostEntry host = Dns.GetHostEntry(Dns.GetHostName()); 
            return host.AddressList.FirstOrDefault(ip => ip.AddressFamily.ToString() == "InterNetwork");
        }

        public static string GetDefaultTestResultFolder(string outputFolder = null)
        {
            return GetDefaultFolder(outputFolder, "TestResult");
        }

        public static string GetDefaultTestBitsFolder(string testBitsFolder = null)
        {
            return GetDefaultFolder(testBitsFolder, "TestBits");
        }

        private static string GetDefaultFolder(string folderName, string subFolderName)
        {
            var isLegacyDefault = !string.IsNullOrEmpty(folderName)
                && (string.Equals(subFolderName, "TestBits", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(subFolderName, "TestResult", StringComparison.OrdinalIgnoreCase))
                && (string.Equals(Path.GetFileName(folderName), subFolderName, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(Path.GetFileName(folderName), "TestBit", StringComparison.OrdinalIgnoreCase))
                && string.Equals(
                    Path.GetFileName(Path.GetDirectoryName(folderName)),
                    "TestRunner",
                    StringComparison.OrdinalIgnoreCase);

            var folder = string.IsNullOrEmpty(folderName) || isLegacyDefault
                ? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, subFolderName)
                : folderName;
            
            if (!Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }

            return folder;
        }
    }
}
