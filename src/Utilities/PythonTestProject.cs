namespace TestRunner.Utilities
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Xml.Linq;

    /// <summary>
    /// Python tests, opened by a project's pytest.ini or as a single .py file.
    /// pytest discovers and runs the tests, and Python\tpms_pytest_plugin.py reports them to the runner.
    /// </summary>
    internal static class PythonTestProject
    {
        private const string ProjectFileName = "pytest.ini";
        private const int PytestNoTestsCollected = 5;

        internal static bool IsPythonProject(string path)
        {
            return IsProjectFile(path) || string.Equals(Path.GetExtension(path), ".py", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Discover the tests and their markers by letting pytest import the test files
        /// </summary>
        /// <param name="path">Full pytest.ini or .py file path</param>
        /// <returns>Discovered tests; empty when there are none</returns>
        internal static List<DiscoveredTestMember> Discover(string path)
        {
            string discoveryFile = Path.GetTempFileName();
            try
            {
                var psi = new ProcessStartInfo
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                ConfigurePytest(psi, path, "--collect-only");
                psi.EnvironmentVariables["TPMS_DISCOVERY_FILE"] = discoveryFile;

                var output = new StringBuilder();
                DataReceivedEventHandler appendOutput = (sender, e) =>
                {
                    lock (output) output.AppendLine(e.Data);
                };
                using (var process = new Process { StartInfo = psi })
                {
                    process.OutputDataReceived += appendOutput;
                    process.ErrorDataReceived += appendOutput;
                    process.Start();
                    process.BeginOutputReadLine();
                    process.BeginErrorReadLine();
                    process.WaitForExit();
                    if (process.ExitCode == PytestNoTestsCollected)
                    {
                        return new List<DiscoveredTestMember>();
                    }

                    if (process.ExitCode != 0)
                    {
                        throw new InvalidOperationException(
                            "Could not load Python tests from " + path + ". Output: " + output.ToString().Trim());
                    }
                }

                return XDocument.Load(discoveryFile).Root.Elements("test").Select(ReadTest).ToList();
            }
            finally
            {
                File.Delete(discoveryFile);
            }
        }

        /// <summary>
        /// Set up the process that runs one test
        /// </summary>
        /// <param name="psi">Process start info</param>
        /// <param name="path">Full pytest.ini or .py file path</param>
        /// <param name="id">Test ID</param>
        /// <param name="resultFile">Full .trx file path</param>
        internal static void ConfigureRun(ProcessStartInfo psi, string path, string id, string resultFile)
        {
            ConfigurePytest(psi, path, string.Empty);
            // Parametrized test IDs can contain quotes and spaces, so they are not passed on the command line.
            psi.EnvironmentVariables["TPMS_TEST_ID"] = id;
            psi.EnvironmentVariables["TPMS_RESULT_FILE"] = resultFile;
        }

        private static bool IsProjectFile(string path)
        {
            return string.Equals(Path.GetFileName(path), ProjectFileName, StringComparison.OrdinalIgnoreCase);
        }

        private static void ConfigurePytest(ProcessStartInfo psi, string path, string options)
        {
            string pythonPath = FindPython();
            if (pythonPath == null)
            {
                // The process output becomes the error message of the load or of the test.
                psi.FileName = "cmd.exe";
                psi.Arguments = "/c echo Python was not found on PATH. Install Python and pytest, then restart TestRunner.& exit 1";
                return;
            }

            psi.FileName = pythonPath;
            // tee-sys records test output for the result and still streams it, which live log lines rely on.
            psi.Arguments = string.Format(
                "-m pytest -p tpms_pytest_plugin --capture=tee-sys {0} \"{1}\"", options, IsProjectFile(path) ? "." : Path.GetFileName(path));
            psi.WorkingDirectory = Path.GetDirectoryName(path);

            string pluginDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Python");
            string existingPythonPath = psi.EnvironmentVariables["PYTHONPATH"];
            psi.EnvironmentVariables["PYTHONPATH"] = string.IsNullOrEmpty(existingPythonPath)
                ? pluginDirectory
                : pluginDirectory + Path.PathSeparator + existingPythonPath;
            psi.EnvironmentVariables["PYTHONUNBUFFERED"] = "1";
            psi.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8:backslashreplace";
            psi.StandardOutputEncoding = Encoding.UTF8;
            psi.StandardErrorEncoding = Encoding.UTF8;
        }

        private static string FindPython()
        {
            string[] directories = (Environment.GetEnvironmentVariable("PATH") ?? string.Empty)
                .Split(Path.PathSeparator)
                .Select(directory => directory.Trim().Trim('"'))
                .Where(directory => directory.Length > 0 && directory.IndexOfAny(Path.GetInvalidPathChars()) < 0)
                .ToArray();

            // Zero-length files are Microsoft Store aliases, which may only be a prompt to install Python.
            return new[] { "python.exe", "py.exe" }
                .SelectMany(name => directories.Select(directory => Path.Combine(directory, name)))
                .Where(File.Exists)
                .OrderBy(file => new FileInfo(file).Length == 0)
                .FirstOrDefault();
        }

        private static DiscoveredTestMember ReadTest(XElement element)
        {
            int priority;
            return new DiscoveredTestMember
            {
                Name = (string)element.Attribute("name"),
                ID = (string)element.Attribute("id"),
                Priority = int.TryParse((string)element.Attribute("priority"), out priority) ? priority : (int?)null,
                Owner = (string)element.Attribute("owner"),
                Description = (string)element.Attribute("description"),
                Ignore = (bool)element.Attribute("ignore"),
                Properties = element.Elements("property").ToDictionary(
                    property => (string)property.Attribute("name"),
                    property => (string)property.Attribute("value"))
            };
        }
    }
}
