// Compile as an x86 console application referencing WindowsBase, and pass the built TestRunner executable and cplus.test.dll paths.
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Threading;

internal static class NativeTestAssemblyCheck
{
    private const BindingFlags InstanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private const BindingFlags StaticFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    [STAThread]
    private static int Main(string[] args)
    {
        string directory = Path.Combine(Path.GetTempPath(), "NativeTestAssemblyCheck_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        string originalDirectory = Environment.CurrentDirectory;
        try
        {
            string testDll = Path.GetFullPath(args[1]);
            Assembly runner = Assembly.LoadFrom(Path.GetFullPath(args[0]));
            runner.GetType("TestRunner.Utilities.TestResultHistory", true).GetField("HistoryPath", StaticFlags)
                .SetValue(null, Path.Combine(directory, "ResultHistory.xml"));

            Type type = runner.GetType("TestRunner.ViewModels.TestCasesViewModel", true);
            Activator.CreateInstance(runner.GetType("TestRunner.ViewModels.LoggerViewModel", true));
            object viewModel = Activator.CreateInstance(type, true);
            type.GetProperty("LocalTestDllUrl", StaticFlags).SetValue(null, testDll, null);
            type.GetProperty("TestResultOutputFolder", StaticFlags).SetValue(null, directory, null);
            type.GetField("AutoSendEmail", StaticFlags).SetValue(null, (bool?)false);
            type.GetMethod("LoadAssembly", InstanceFlags).Invoke(viewModel, null);
            type.GetMethod("LoadTests", InstanceFlags).Invoke(viewModel, new object[] { "", "", "" });

            object[] tests = ((IEnumerable)type.GetProperty("TestCasesModel", InstanceFlags).GetValue(viewModel, null))
                .Cast<object>().ToArray();
            Assert(tests.Length == 7, "Expected 7 tests, found " + tests.Length);

            object passing = tests.Single(test => (string)Property(test, "Name") == "Addition_ReturnsSum");
            Assert((string)Property(passing, "ID") == "cplustest.Test_Functional.Addition_ReturnsSum", "ID");
            Assert((string)Property(passing, "Owner") == "Bailin", "Owner");
            Assert((int)Property(passing, "Priority") == 0, "Priority");
            Assert((string)Property(passing, "Description") == "Tests that integer addition returns the expected sum.", "Description");

            object failing = tests.Single(test => (string)Property(test, "Name") == "IntentionalFailure_ReturnsFailure");
            Assert((int)Property(failing, "Priority") == 2, "Attributes belong to their own test");

            Run(type, viewModel, testDll, passing);
            Assert(Property(passing, "State").ToString() == "Passed", "Passing test: " + Property(passing, "ErrorMessage"));
            Run(type, viewModel, testDll, failing);
            Assert(Property(failing, "State").ToString() == "Failed", "Failing test state");
            Assert(((string)Property(failing, "ErrorMessage")).Contains("Expected:<5> Actual:<4>"),
                "Failure message: " + Property(failing, "ErrorMessage"));

            Console.WriteLine("PASS: native discovery, metadata, passing run, and failing run.");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
        finally
        {
            Environment.CurrentDirectory = originalDirectory;
            Directory.Delete(directory, true);
        }
    }

    private static void Run(Type type, object viewModel, string testDll, object test)
    {
        type.GetMethod("RunTestByID", InstanceFlags).Invoke(viewModel, new[] { testDll, test });
        DateTime deadline = DateTime.Now.AddMinutes(1);
        while (Property(test, "BriefErrorMessage") == null || Property(test, "State").ToString() == "Running")
        {
            Assert(DateTime.Now < deadline, "Timed out waiting for " + Property(test, "ID"));
            // The runner logs through this thread's dispatcher.
            Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(delegate { }));
            Thread.Sleep(100);
        }
    }

    private static object Property(object instance, string name)
    {
        return instance.GetType().GetProperty(name).GetValue(instance, null);
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
