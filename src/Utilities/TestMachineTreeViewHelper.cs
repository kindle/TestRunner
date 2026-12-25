//-------------------------------------------------------------------------------------------------
// <copyright file="TestMachineTreeViewHelper.cs" company="Microsoft" author="Bailin Wei">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------

namespace TestRunner.Utilities
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.IO.IsolatedStorage;
    using System.Security.Cryptography;
    using System.Text;
    using TestRunner.ViewModels;
    
    /// <summary>
    /// Test Machine Tree View helper
    /// </summary>
    public static class TestMachineTreeViewHelper
    {
        /// <summary>
        /// Isolated file name for test machine list
        /// </summary>
        private const string IsolatedFileNameForTestMachineTreeView = "TestMachineTreeView";

        /// <summary>
        /// Isolated file name for machine display names, one "name\tdisplayName" per line
        /// </summary>
        private const string IsolatedFileNameForDisplayNames = "TestMachineDisplayNames";

        private const string IsolatedFileNameForIPAddresses = "TestMachineIPAddresses";

        /// <summary>
        /// Isolated file name for remote desktop settings, one "name\tdomain\tuser\tport\tprotectedPassword" per line
        /// </summary>
        private const string IsolatedFileNameForConnectionSettings = "TestMachineConnectionSettings";

        /// <summary>
        /// Load display names keyed by machine name
        /// </summary>
        public static Dictionary<string, string> LoadDisplayNames()
        {
            var result = new Dictionary<string, string>();

            using (IsolatedStorageFile isf = IsolatedStorageFile.GetUserStoreForDomain())
            {
                if (isf.FileExists(IsolatedFileNameForDisplayNames))
                {
                    using (IsolatedStorageFileStream rawStream = isf.OpenFile(IsolatedFileNameForDisplayNames, FileMode.Open))
                    using (var reader = new StreamReader(rawStream))
                    {
                        string line;
                        while ((line = reader.ReadLine()) != null)
                        {
                            int separator = line.IndexOf('\t');
                            if (separator > 0)
                            {
                                result[line.Substring(0, separator)] = line.Substring(separator + 1);
                            }
                        }
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// Save display name for a machine
        /// </summary>
        /// <param name="machineName">Machine name</param>
        /// <param name="displayName">Display name, empty to clear</param>
        public static void SaveDisplayName(string machineName, string displayName)
        {
            var displayNames = LoadDisplayNames();
            displayName = (displayName ?? string.Empty).Replace("\r", string.Empty).Replace("\n", string.Empty);

            if (displayName.Length == 0)
            {
                displayNames.Remove(machineName);
            }
            else
            {
                displayNames[machineName] = displayName;
            }

            using (IsolatedStorageFile isf = IsolatedStorageFile.GetUserStoreForDomain())
            {
                using (IsolatedStorageFileStream rawStream = isf.CreateFile(IsolatedFileNameForDisplayNames))
                using (var writer = new StreamWriter(rawStream))
                {
                    foreach (var pair in displayNames)
                    {
                        writer.WriteLine(pair.Key + "\t" + pair.Value);
                    }
                }
            }
        }

        public static Dictionary<string, string> LoadIPAddresses()
        {
            var result = new Dictionary<string, string>();

            using (IsolatedStorageFile isf = IsolatedStorageFile.GetUserStoreForDomain())
            {
                if (isf.FileExists(IsolatedFileNameForIPAddresses))
                {
                    using (IsolatedStorageFileStream rawStream = isf.OpenFile(IsolatedFileNameForIPAddresses, FileMode.Open))
                    using (var reader = new StreamReader(rawStream))
                    {
                        string line;
                        while ((line = reader.ReadLine()) != null)
                        {
                            int separator = line.IndexOf('\t');
                            if (separator > 0)
                            {
                                result[line.Substring(0, separator)] = line.Substring(separator + 1);
                            }
                        }
                    }
                }
            }

            return result;
        }

        public static void SaveIPAddress(string machineName, string ipAddress)
        {
            var ipAddresses = LoadIPAddresses();
            if (string.IsNullOrEmpty(ipAddress))
            {
                ipAddresses.Remove(machineName);
            }
            else
            {
                ipAddresses[machineName] = ipAddress;
            }

            using (IsolatedStorageFile isf = IsolatedStorageFile.GetUserStoreForDomain())
            using (IsolatedStorageFileStream rawStream = isf.CreateFile(IsolatedFileNameForIPAddresses))
            using (var writer = new StreamWriter(rawStream))
            {
                foreach (var pair in ipAddresses)
                {
                    writer.WriteLine(pair.Key + "\t" + pair.Value);
                }
            }
        }

        /// <summary>
        /// Load remote desktop settings keyed by machine name, as [domain, user name, port, password]
        /// </summary>
        public static Dictionary<string, string[]> LoadConnectionSettings()
        {
            var result = new Dictionary<string, string[]>();
            foreach (var pair in LoadConnectionLines())
            {
                result[pair.Key] = new[] { pair.Value[0], pair.Value[1], pair.Value[2], UnprotectPassword(pair.Value[3]) };
            }

            return result;
        }

        /// <summary>
        /// Save remote desktop settings for a machine, the password is stored encrypted for the current Windows user
        /// </summary>
        public static void SaveConnectionSettings(string machineName, string domain, string userName, string port, string password)
        {
            var lines = LoadConnectionLines();
            domain = CleanValue(domain);
            userName = CleanValue(userName);
            port = CleanValue(port);
            password = password ?? string.Empty;

            if (domain.Length == 0 && userName.Length == 0 && port.Length == 0 && password.Length == 0)
            {
                lines.Remove(machineName);
            }
            else
            {
                lines[machineName] = new[] { domain, userName, port, ProtectPassword(password) };
            }

            using (IsolatedStorageFile isf = IsolatedStorageFile.GetUserStoreForDomain())
            using (IsolatedStorageFileStream rawStream = isf.CreateFile(IsolatedFileNameForConnectionSettings))
            using (var writer = new StreamWriter(rawStream))
            {
                foreach (var pair in lines)
                {
                    writer.WriteLine(pair.Key + "\t" + string.Join("\t", pair.Value));
                }
            }
        }

        private static Dictionary<string, string[]> LoadConnectionLines()
        {
            var result = new Dictionary<string, string[]>();

            using (IsolatedStorageFile isf = IsolatedStorageFile.GetUserStoreForDomain())
            {
                if (isf.FileExists(IsolatedFileNameForConnectionSettings))
                {
                    using (IsolatedStorageFileStream rawStream = isf.OpenFile(IsolatedFileNameForConnectionSettings, FileMode.Open))
                    using (var reader = new StreamReader(rawStream))
                    {
                        string line;
                        while ((line = reader.ReadLine()) != null)
                        {
                            var parts = line.Split('\t');
                            if (parts.Length == 5 && parts[0].Length > 0)
                            {
                                result[parts[0]] = new[] { parts[1], parts[2], parts[3], parts[4] };
                            }
                        }
                    }
                }
            }

            return result;
        }

        private static string CleanValue(string value)
        {
            return (value ?? string.Empty).Replace("\t", string.Empty).Replace("\r", string.Empty).Replace("\n", string.Empty).Trim();
        }

        private static string ProtectPassword(string password)
        {
            if (password.Length == 0)
            {
                return string.Empty;
            }

            byte[] protectedBytes = ProtectedData.Protect(Encoding.UTF8.GetBytes(password), null, DataProtectionScope.CurrentUser);
            return Convert.ToBase64String(protectedBytes);
        }

        private static string UnprotectPassword(string protectedPassword)
        {
            if (protectedPassword.Length == 0)
            {
                return string.Empty;
            }

            try
            {
                return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(protectedPassword), null, DataProtectionScope.CurrentUser));
            }
            catch (Exception ex)
            {
                // Stored by another Windows user or corrupted: the user has to enter it again.
                if (ex is CryptographicException || ex is FormatException)
                {
                    return string.Empty;
                }

                throw;
            }
        }

        /// <summary>
        /// Save 
        /// </summary>
        public static void SaveSettings()
        {
            List<string> machineNameList = LoadSettings();

            foreach (var machine in TestMachinesViewModel.ClientsModel)
            {
                if(!machineNameList.Contains(machine.Name))
                {
                    machineNameList.Add(machine.Name);
                }
            }

            using (IsolatedStorageFile isf = IsolatedStorageFile.GetUserStoreForDomain())
            {
                using (IsolatedStorageFileStream rawStream = isf.CreateFile(IsolatedFileNameForTestMachineTreeView))
                {
                    var writer = new StreamWriter(rawStream);
                    foreach (var machineName in machineNameList)
                    {
                        writer.WriteLine(machineName);
                    }
                    writer.Close();
                }
            }
        }

        /// <summary>
        /// Load 
        /// </summary>
        public static List<string> LoadSettings()
        {
            List<string> temp = new List<string>();

            using (IsolatedStorageFile isf = IsolatedStorageFile.GetUserStoreForDomain())
            {
                if (isf.FileExists(IsolatedFileNameForTestMachineTreeView))
                {
                    using (IsolatedStorageFileStream rawStream = isf.OpenFile(IsolatedFileNameForTestMachineTreeView, FileMode.Open))
                    {
                        var reader = new StreamReader(rawStream);
                        string machineName;
                        while((machineName = reader.ReadLine()) != null)
                        {
                            temp.Add(machineName);
                        }
                        reader.Close();
                    }
                }
            }

            return temp;
        }

        /// <summary>
        /// Remove a machine and its display name from local storage
        /// </summary>
        /// <param name="machineName">Machine name</param>
        public static void RemoveMachine(string machineName)
        {
            List<string> machineNameList = LoadSettings();
            machineNameList.Remove(machineName);

            using (IsolatedStorageFile isf = IsolatedStorageFile.GetUserStoreForDomain())
            {
                using (IsolatedStorageFileStream rawStream = isf.CreateFile(IsolatedFileNameForTestMachineTreeView))
                using (var writer = new StreamWriter(rawStream))
                {
                    foreach (var name in machineNameList)
                    {
                        writer.WriteLine(name);
                    }
                }
            }

            SaveDisplayName(machineName, string.Empty);
            SaveConnectionSettings(machineName, string.Empty, string.Empty, string.Empty, string.Empty);
        }

        /// <summary>
        /// Delete 
        /// </summary>
        public static void DeleteSettings()
        {
            using (IsolatedStorageFile isf = IsolatedStorageFile.GetUserStoreForDomain())
            {
                if (isf.FileExists(IsolatedFileNameForTestMachineTreeView))
                {
                    isf.DeleteFile(IsolatedFileNameForTestMachineTreeView);
                }
            }
        }
    }
}
