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
    using System.Net.NetworkInformation;
    using System.Net.Sockets;
    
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
        private const string SettingsSection = "Settings";
        private const string RunSettingsSection = "RunSettings";
        private static string configFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.ini");
        private static bool persistSettingsOnLoad = true;

        private static string ConfigFilePath
        {
            get { return configFilePath; }
        }

        public const string DefaultServerPort = "14623";
        public const string DefaultSmtpHost = "corprelay.int.refinitiv.com";
        public const string DefaultSmtpPort = "25";

        public static void SetConfigFilePath(string path)
        {
            configFilePath = Path.GetFullPath(path);
            persistSettingsOnLoad = false;
        }

        public static void LoadRunSettings()
        {
            var config = ReadConfig();
            Dictionary<string, string> values;
            if (!config.ContainsKey(RunSettingsSection) && TryLoadLegacyRunSettings(out values))
            {
                ApplyRunSettings(values);
                if (persistSettingsOnLoad)
                {
                    SaveRunSettings();
                }

                return;
            }

            values = GetSection(config, RunSettingsSection);
            ApplyRunSettings(values);
            if (persistSettingsOnLoad)
            {
                SaveRunSettings();
            }
        }

        public static void SaveRunSettings()
        {
            var config = ReadConfig();
            var values = GetOrCreateSection(config, RunSettingsSection);
            values["AutoSendEmail"] = TestCasesViewModel.AutoSendEmail.ToString();
            values["AutoRerunTimes"] = TestCasesViewModel.AutoRerunTimes.ToString();
            values["EmailTo"] = TestCasesViewModel.EmailTo ?? string.Empty;
            values["EmailCc"] = TestCasesViewModel.EmailCc ?? string.Empty;
            values["EmailSubject"] = TestCasesViewModel.EmailSubject ?? string.Empty;
            values["EmailSignature"] = TestCasesViewModel.EmailSignature ?? string.Empty;
            WriteConfig(config);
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
            var config = ReadConfig();
            var values = GetOrCreateSection(config, SettingsSection);
            values["TestBitFolder"] = testBitPath ?? string.Empty;
            values["TestResultOutputFolder"] = testResultOutputPath ?? string.Empty;
            values["ServerIPAddress"] = serverIP ?? string.Empty;
            values["ServerPort"] = serverPort ?? string.Empty;
            values["TestSettings"] = testSettings ?? string.Empty;
            values["SmtpHost"] = smtpHost ?? string.Empty;
            values["SmtpPort"] = smtpPort ?? string.Empty;
            WriteConfig(config);
        }

        /// <summary>
        /// Load settings
        /// </summary>
        public static void LoadSettings()
        {
            var config = ReadConfig();
            Dictionary<string, string> values;
            if (!config.ContainsKey(SettingsSection) && TryLoadLegacySettings(out values))
            {
                ApplySettings(values);
                if (persistSettingsOnLoad)
                {
                    SaveCurrentSettings();
                }

                return;
            }

            values = GetSection(config, SettingsSection);
            ApplySettings(values);
            if (persistSettingsOnLoad)
            {
                SaveCurrentSettings();
            }
        }

        /// <summary>
        /// Delete settings
        /// </summary>
        public static void DeleteSettings()
        {
            var config = ReadConfig();
            config.Remove(SettingsSection);
            WriteConfig(config);

            using (IsolatedStorageFile isf = IsolatedStorageFile.GetUserStoreForDomain())
            {
                if (isf.FileExists(IsolatedFileNameForSettings))
                {
                    isf.DeleteFile(IsolatedFileNameForSettings);
                }
            }
        }

        private static void ApplySettings(Dictionary<string, string> values)
        {
            TestCasesViewModel.TestBitFolder = GetDefaultTestBitsFolder(GetValue(values, "TestBitFolder", null));
            Environment.CurrentDirectory = TestCasesViewModel.TestBitFolder;
            TestCasesViewModel.TestResultOutputFolder = GetDefaultTestResultFolder(GetValue(values, "TestResultOutputFolder", null));
            TestCasesViewModel.ServerIPAddress = GetValue(values, "ServerIPAddress", string.Empty);
            string serverPort = GetValue(values, "ServerPort", DefaultServerPort);
            TestCasesViewModel.ServerPort = string.IsNullOrWhiteSpace(serverPort) ? DefaultServerPort : serverPort;
            TestCasesViewModel.SourceTestSettingsUrl = GetValue(values, "TestSettings", string.Empty);
            string smtpHost = GetValue(values, "SmtpHost", DefaultSmtpHost);
            TestCasesViewModel.SmtpHost = string.IsNullOrWhiteSpace(smtpHost) ? DefaultSmtpHost : smtpHost;
            string smtpPort = GetValue(values, "SmtpPort", DefaultSmtpPort);
            TestCasesViewModel.SmtpPort = string.IsNullOrWhiteSpace(smtpPort) ? DefaultSmtpPort : smtpPort;
        }

        private static void ApplyRunSettings(Dictionary<string, string> values)
        {
            bool autoSendEmail;
            int autoRerunTimes;
            TestCasesViewModel.AutoSendEmail = bool.TryParse(GetValue(values, "AutoSendEmail", "true"), out autoSendEmail) ? autoSendEmail : true;
            TestCasesViewModel.AutoRerunTimes = int.TryParse(GetValue(values, "AutoRerunTimes", "0"), out autoRerunTimes) ? autoRerunTimes : 0;
            TestCasesViewModel.EmailTo = GetValue(values, "EmailTo", OfficeHelper.GetLocalAccount());
            TestCasesViewModel.EmailCc = GetValue(values, "EmailCc", OfficeHelper.GetLocalAccount());
            TestCasesViewModel.EmailSubject = GetValue(values, "EmailSubject", "[{0}]::TestRunner: Automation - Test Report");
            TestCasesViewModel.EmailSignature = GetValue(values, "EmailSignature", "Real-time Application(RTA) Team");
        }

        private static void SaveCurrentSettings()
        {
            SaveSettings(
                TestCasesViewModel.TestBitFolder,
                TestCasesViewModel.TestResultOutputFolder,
                TestCasesViewModel.ServerIPAddress,
                TestCasesViewModel.ServerPort,
                TestCasesViewModel.SmtpHost,
                TestCasesViewModel.SmtpPort,
                TestCasesViewModel.SourceTestSettingsUrl);
        }

        private static bool TryLoadLegacySettings(out Dictionary<string, string> values)
        {
            values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            using (IsolatedStorageFile isf = IsolatedStorageFile.GetUserStoreForDomain())
            {
                if (!isf.FileExists(IsolatedFileNameForSettings))
                {
                    return false;
                }

                using (IsolatedStorageFileStream rawStream = isf.OpenFile(IsolatedFileNameForSettings, FileMode.Open))
                using (var reader = new StreamReader(rawStream))
                {
                    values["TestBitFolder"] = reader.ReadLine() ?? string.Empty;
                    values["TestResultOutputFolder"] = reader.ReadLine() ?? string.Empty;
                    values["ServerIPAddress"] = reader.ReadLine() ?? string.Empty;
                    values["ServerPort"] = reader.ReadLine() ?? string.Empty;
                    values["TestSettings"] = reader.ReadLine() ?? string.Empty;
                    values["SmtpHost"] = reader.ReadLine() ?? string.Empty;
                    values["SmtpPort"] = reader.ReadLine() ?? string.Empty;
                }
            }

            return true;
        }

        private static bool TryLoadLegacyRunSettings(out Dictionary<string, string> values)
        {
            values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            using (IsolatedStorageFile isf = IsolatedStorageFile.GetUserStoreForDomain())
            {
                if (!isf.FileExists(IsolatedFileNameForRunSettings))
                {
                    return false;
                }

                using (IsolatedStorageFileStream rawStream = isf.OpenFile(IsolatedFileNameForRunSettings, FileMode.Open))
                using (var reader = new StreamReader(rawStream))
                {
                    values["AutoSendEmail"] = reader.ReadLine() ?? "true";
                    values["AutoRerunTimes"] = reader.ReadLine() ?? "0";
                    values["EmailTo"] = reader.ReadLine() ?? OfficeHelper.GetLocalAccount();
                    values["EmailCc"] = reader.ReadLine() ?? OfficeHelper.GetLocalAccount();
                    values["EmailSubject"] = reader.ReadLine() ?? "[{0}]::TestRunner: Automation - Test Report";
                    values["EmailSignature"] = reader.ReadLine() ?? "Real-time Application(RTA) Team";
                }
            }

            return true;
        }

        private static Dictionary<string, Dictionary<string, string>> ReadConfig()
        {
            var config = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
            if (!File.Exists(ConfigFilePath))
            {
                return config;
            }

            string currentSection = string.Empty;
            foreach (string line in File.ReadAllLines(ConfigFilePath))
            {
                string trimmedLine = line.Trim();
                if (trimmedLine.Length == 0 || trimmedLine.StartsWith(";", StringComparison.Ordinal) || trimmedLine.StartsWith("#", StringComparison.Ordinal))
                {
                    continue;
                }

                if (trimmedLine.StartsWith("[", StringComparison.Ordinal) && trimmedLine.EndsWith("]", StringComparison.Ordinal))
                {
                    currentSection = trimmedLine.Substring(1, trimmedLine.Length - 2).Trim();
                    GetOrCreateSection(config, currentSection);
                    continue;
                }

                int separatorIndex = line.IndexOf('=');
                if (separatorIndex > 0 && currentSection.Length > 0)
                {
                    GetOrCreateSection(config, currentSection)[line.Substring(0, separatorIndex).Trim()] = Unescape(line.Substring(separatorIndex + 1));
                }
            }

            return config;
        }

        private static void WriteConfig(Dictionary<string, Dictionary<string, string>> config)
        {
            var lines = new List<string>();
            foreach (var section in config)
            {
                if (lines.Count > 0)
                {
                    lines.Add(string.Empty);
                }

                lines.Add("[" + section.Key + "]");
                foreach (var value in section.Value)
                {
                    lines.Add(value.Key + "=" + Escape(value.Value));
                }
            }

            File.WriteAllLines(ConfigFilePath, lines);
        }

        private static Dictionary<string, string> GetSection(Dictionary<string, Dictionary<string, string>> config, string sectionName)
        {
            Dictionary<string, string> values;
            return config.TryGetValue(sectionName, out values)
                ? values
                : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        private static Dictionary<string, string> GetOrCreateSection(Dictionary<string, Dictionary<string, string>> config, string sectionName)
        {
            Dictionary<string, string> values;
            if (!config.TryGetValue(sectionName, out values))
            {
                values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                config[sectionName] = values;
            }

            return values;
        }

        private static string GetValue(Dictionary<string, string> values, string key, string defaultValue)
        {
            string value;
            return values.TryGetValue(key, out value) ? value : defaultValue;
        }

        private static string Escape(string value)
        {
            return (value ?? string.Empty).Replace("\\", "\\\\").Replace("\r", "\\r").Replace("\n", "\\n");
        }

        private static string Unescape(string value)
        {
            var result = new System.Text.StringBuilder();
            for (int i = 0; i < value.Length; i++)
            {
                if (value[i] == '\\' && i + 1 < value.Length)
                {
                    char next = value[++i];
                    if (next == 'n')
                    {
                        result.Append('\n');
                    }
                    else if (next == 'r')
                    {
                        result.Append('\r');
                    }
                    else if (next == '\\')
                    {
                        result.Append('\\');
                    }
                    else
                    {
                        result.Append('\\');
                        result.Append(next);
                    }
                }
                else
                {
                    result.Append(value[i]);
                }
            }

            return result.ToString();
        }

        public static IPAddress GetLocalIPAddress()
        {
            if (!NetworkInterface.GetIsNetworkAvailable())
            {
                return null;
            }

            var managementAddress = NetworkInterface.GetAllNetworkInterfaces()
                .Where(adapter => string.Equals(adapter.Name, "MGMT", StringComparison.OrdinalIgnoreCase)
                    && adapter.OperationalStatus == OperationalStatus.Up)
                .SelectMany(adapter => adapter.GetIPProperties().UnicastAddresses)
                .Select(address => address.Address)
                .FirstOrDefault(address => address.AddressFamily == AddressFamily.InterNetwork);
            if (managementAddress != null)
            {
                return managementAddress;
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
