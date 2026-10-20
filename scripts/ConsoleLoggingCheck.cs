// Compile as an x86 console application and pass the built TestRunner executable path.
using System;
using System.CodeDom.Compiler;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows;
using Microsoft.CSharp;

internal static class ConsoleLoggingCheck
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args[0] == "--host") return RunHost(args);

        string directory = Path.Combine(Path.GetTempPath(), "ConsoleLoggingCheck_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            string runnerPath = Path.GetFullPath(args[0]);
            CheckGuiLogging(runnerPath);
            string fixturePath = Path.Combine(directory, "ConsoleFixture.exe");
            CompileFixture(fixturePath);
            string configPath = Path.Combine(directory, "config.ini");
            File.WriteAllText(configPath, "[Settings]\r\nTestBitFolder=" + directory +
                "\r\nTestResultOutputFolder=" + directory + "\r\n[RunSettings]\r\nAutoSendEmail=false\r\nAutoRerunTimes=0\r\n");

            var output = new StringBuilder();
            var errors = new StringBuilder();
            bool liveOutput = false;
            using (var process = new Process())
            {
                process.StartInfo = new ProcessStartInfo(Assembly.GetExecutingAssembly().Location,
                    "--host \"" + runnerPath + "\" \"" + configPath + "\" \"" + fixturePath + "\"")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                process.OutputDataReceived += (sender, e) =>
                {
                    if (e.Data == null) return;
                    lock (output)
                    {
                        output.AppendLine(e.Data);
                        if (e.Data == "LIVE-FIXTURE-OUTPUT")
                        {
                            liveOutput = output.ToString().Contains("Running Fixture.Tests.LiveTest [LocalMachine].") &&
                                !File.Exists(Path.Combine(directory, "finished"));
                            File.WriteAllText(Path.Combine(directory, "release"), "continue");
                        }
                    }
                };
                process.ErrorDataReceived += (sender, e) =>
                {
                    if (e.Data != null) lock (errors) errors.AppendLine(e.Data);
                };
                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                if (!process.WaitForExit(30000))
                {
                    process.Kill();
                    throw new InvalidOperationException("CLI run timed out.");
                }

                process.WaitForExit();
                Assert(process.ExitCode == 0, "CLI exit code: " + process.ExitCode + "\n" + output + errors);
            }

            string log = output.ToString();
            Assert(liveOutput, "Case-start log and child output must arrive before the test finishes.");
            Assert(errors.ToString().Contains("LIVE-FIXTURE-ERROR"), "Child stderr is forwarded.");
            Assert(log.Contains("LiveTest Passed [LocalMachine]."), "Case result is logged to the console.");
            Assert(log.Contains("Automatic report email was not sent"), "Application logs are forwarded.");
            Assert(log.Contains("Local run completed: 1 test(s), 1 passed, 0 not passed."), "Final summary is preserved.");
            Assert(log.Split(new[] { "LiveTest Passed [LocalMachine]." }, StringSplitOptions.None).Length == 2,
                "Application log is not duplicated.");
            Console.WriteLine("PASS: GUI logging stays silent; CLI case-start, live stdout/stderr, result, and application logs are visible.");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    private static int RunHost(string[] args)
    {
        // Exercise the CLI execution path without conflicting with a user's running GUI instance.
        Assembly runner = Assembly.LoadFrom(args[1]);
        typeof(Application).GetField("_resourceAssembly", BindingFlags.Static | BindingFlags.NonPublic)
            .SetValue(null, runner);
        runner.GetType("TestRunner.Utilities.SettingsHelper").GetMethod("SetConfigFilePath")
            .Invoke(null, new object[] { args[2] });
        runner.GetType("TestRunner.ViewModels.LoggerViewModel")
            .GetProperty("LogToConsole", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, true, null);
        var app = (Application)Activator.CreateInstance(runner.GetType("TestRunner.App"));
        var window = (Window)Activator.CreateInstance(runner.GetType("TestRunner.Views.MainWindow"));
        window.ShowInTaskbar = false;
        window.WindowState = WindowState.Minimized;
        window.GetType().GetEvent("CommandLineRunCompleted").AddEventHandler(window,
            new Action<int>(exitCode => app.Shutdown(exitCode)));
        window.Loaded += (sender, e) =>
        {
            window.Hide();
            window.GetType().GetMethod("RunFromCommandLine").Invoke(window, new object[] { args[3] });
        };
        return app.Run(window);
    }

    private static void CheckGuiLogging(string runnerPath)
    {
        Type logger = Assembly.LoadFrom(runnerPath).GetType("TestRunner.ViewModels.LoggerViewModel", true);
        Activator.CreateInstance(logger);
        TextWriter original = Console.Out;
        var captured = new StringWriter();
        try
        {
            Console.SetOut(captured);
            logger.GetMethod("Log", new[] { typeof(string) }).Invoke(null, new object[] { "GUI-only log" });
            Assert(captured.ToString().Length == 0, "GUI logs must not be written to the console.");
        }
        finally
        {
            Console.SetOut(original);
        }
    }

    private static void CompileFixture(string path)
    {
        // Stand-in attributes/host avoid external test packages, services, or email.
        string source = @"
using System;
using System.IO;
using System.Threading;
namespace Microsoft.VisualStudio.TestTools.UnitTesting
{
    public class TestClassAttribute : Attribute { }
    public class TestMethodAttribute : Attribute { }
}
namespace Fixture
{
    [Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class Tests
    {
        [Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void LiveTest() { }
    }
    public static class Host
    {
        public static int Main(string[] args)
        {
            Console.WriteLine(""LIVE-FIXTURE-OUTPUT"");
            Console.Out.Flush();
            Console.Error.WriteLine(""LIVE-FIXTURE-ERROR"");
            if (!SpinWait.SpinUntil(() => File.Exists(""release""), 15000)) return 1;
            string resultFile = args[Array.IndexOf(args, ""--report-trx-filename"") + 1];
            File.WriteAllText(resultFile, ""<TestRun><Results><UnitTestResult testName='LiveTest' outcome='Passed' /></Results></TestRun>"");
            File.WriteAllText(""finished"", ""done"");
            return 0;
        }
    }
}";
        using (var provider = new CSharpCodeProvider())
        {
            var parameters = new CompilerParameters(new[] { "System.dll", "System.Core.dll" }, path)
            {
                GenerateExecutable = true,
                CompilerOptions = "/platform:x86"
            };
            CompilerResults result = provider.CompileAssemblyFromSource(parameters, source);
            Assert(!result.Errors.HasErrors, "Fixture compilation failed: " + string.Join("\n", GetErrors(result)));
        }
    }

    private static string[] GetErrors(CompilerResults result)
    {
        var errors = new string[result.Errors.Count];
        for (int i = 0; i < errors.Length; i++) errors[i] = result.Errors[i].ToString();
        return errors;
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}