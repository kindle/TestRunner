//-------------------------------------------------------------------------------------------------
// <copyright file="MsTestHelper.cs" company="Microsoft" author="Bailin Wei">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------

using System.Linq;

namespace TestRunner.Utilities
{
    using System.Diagnostics;
    using System.IO;
    using System.Text;
    using System.Text.RegularExpressions;

    /// <summary>
    /// MsTest helper
    /// </summary>
    internal class MsTestHelper
    {
        /// <summary>
        /// Test host output lines starting with this prefix are shown live in the log viewer
        /// </summary>
        public const string LiveLogMarker = "[TPMS-LOG] ";

        /// <summary>
        /// Get the reason a test was skipped or inconclusive from the test host console output; the TRX does not record it
        /// </summary>
        /// <param name="output">Console output of the test host</param>
        /// <param name="testName">Test method name</param>
        /// <returns>Reason, or empty when not found</returns>
        public static string GetSkipMessage(string output, string testName)
        {
            var lines = (output ?? string.Empty).Split(new[] { "\r\n", "\n" }, System.StringSplitOptions.None);
            var message = new StringBuilder();
            for (int i = 0; i < lines.Length; i++)
            {
                if (!Regex.IsMatch(lines[i], @"^skipped\s+" + Regex.Escape(testName) + @"(\s|$)"))
                {
                    continue;
                }

                for (int j = i + 1; j < lines.Length && lines[j].Length > 0 && char.IsWhiteSpace(lines[j][0]); j++)
                {
                    string line = lines[j].Trim();
                    if (line == "Standard output" || line == "Error output")
                    {
                        break;
                    }

                    message.AppendLine(line);
                }

                break;
            }

            string reason = message.ToString().Trim();
            if (reason.Length == 0)
            {
                reason = Regex.Match(output ?? string.Empty, @"(?m)^[ \t]*(Assert\.\w+[^\r\n]*)").Groups[1].Value.Trim();
                if (reason.Length == 0)
                {
                    reason = Regex.Match(output ?? string.Empty, @"(?m)^[ \t]*(Ignored:[^\r\n]*)").Groups[1].Value.Trim();
                }
            }
            return reason.StartsWith("Ignored:", System.StringComparison.Ordinal)
                ? "Assert.Inconclusive failed. " + reason : reason;
        }

        public static string GetDiagnosticSkipMessage(string directory, string prefix)
        {
            try
            {
                foreach (string path in Directory.GetFiles(directory, prefix + "*.diag"))
                {
                    string message = Regex.Match(File.ReadAllText(path),
                        @"TrxExceptionProperty \{ Message = (.*?), StackTrace =", RegexOptions.Singleline).Groups[1].Value.Trim();
                    if (message.Length > 0) return message;
                }
            }
            catch (IOException) { }
            catch (System.UnauthorizedAccessException) { }
            return string.Empty;
        }

        /// <summary>
        /// Specify the bat in order to run mstest.exe in cmd
        /// </summary>
        /// <returns></returns>
        public static string GetCommandPromptPath()
        {
            string[] predefineFilePaths =
                {
                    //@"C:\Program Files (x86)\Microsoft Visual Studio 11.0\VC\vcvarsall.bat",
                    //@"C:\Program Files\Microsoft Visual Studio 11.0\VC\vcvarsall.bat",
                    @"C:\Program Files (x86)\Microsoft Visual Studio 10.0\VC\vcvarsall.bat",
                    @"C:\Program Files\Microsoft Visual Studio 10.0\VC\vcvarsall.bat"
                };

            foreach (var possibleFile in predefineFilePaths)
            {
                if (File.Exists(possibleFile))
                {
                    return possibleFile;
                }
            }

            throw new DirectoryNotFoundException("vcvarsall.bat was not found, can't run MSTest.exe");
        }

        /// <summary>
        /// Specify the mstest.exe file path
        /// </summary>
        /// <returns></returns>
        public static string GetMsTestPath()
        {
            var driveList = DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed && d.IsReady).ToList();

            string[] predefineFilePaths =
                {
                    @"{0}Program Files (x86)\Microsoft Visual Studio 11.0\Common7\IDE\mstest.exe",
                    @"{0}Program Files\Microsoft Visual Studio 11.0\Common7\IDE\mstest.exe"
                    //@"C:\Program Files (x86)\Microsoft Visual Studio 10.0\Common7\IDE\mstest.exe",
                    //@"C:\Program Files\Microsoft Visual Studio 10.0\Common7\IDE\mstest.exe"
                };

            foreach (var drive in driveList)
            {
                foreach (var possibleFile in predefineFilePaths)
                {
                    if (File.Exists(string.Format(possibleFile, drive.Name)))
                    {
                        return string.Format(possibleFile, drive.Name);
                    }
                }
            }

            throw new DirectoryNotFoundException("MSTest.exe was not found");
        }

        /// <summary>
        /// Find vstest.console.exe in the latest Visual Studio or Build Tools installation
        /// </summary>
        /// <returns>File path, or null when not installed</returns>
        public static string FindVsTestPath()
        {
            string vsWherePath = Path.Combine(
                System.Environment.GetFolderPath(System.Environment.SpecialFolder.ProgramFilesX86),
                @"Microsoft Visual Studio\Installer\vswhere.exe");
            if (!File.Exists(vsWherePath))
            {
                return null;
            }

            var psi = new ProcessStartInfo(vsWherePath,
                @"-latest -products * -utf8 -find Common7\IDE\Extensions\TestPlatform\vstest.console.exe")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                StandardOutputEncoding = Encoding.UTF8
            };
            using (Process process = Process.Start(psi))
            {
                string path = process.StandardOutput.ReadToEnd().Trim();
                return File.Exists(path) ? path : null;
            }
        }
    }
}
