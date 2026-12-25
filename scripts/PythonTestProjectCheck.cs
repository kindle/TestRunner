// Compile as a console application referencing WindowsBase into the folder of the built TestRunner executable, and pass
// the paths of that executable and samples\python.test\pytest.ini. Python with pytest must be on PATH.
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Threading;

internal static class PythonTestProjectCheck
{
    private const BindingFlags InstanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private const BindingFlags StaticFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    private const string EdgeCases = @"
import pytest

@pytest.mark.owner('Class owner')
@pytest.mark.custom_property('Area', 'Class')
class TestFirst:
    def test_same_name(self):
        print('[TPMS-LOG] caf\u00e9 \u20ac \x1b[31mred')

    @pytest.mark.owner('Test owner')
    @pytest.mark.custom_property('Area', 'Test')
    def test_override(self):
        pass

class TestSecond:
    def test_same_name(self):
        assert False, 'second class'

@pytest.mark.parametrize('value', ['a ""b"" $1.5 \\'])
def test_parameter(value):
    assert value == 'a ""b"" $1.5 \\'

def test_runtime_skip():
    pytest.skip('not today')

@pytest.fixture
def broken_teardown():
    yield
    raise RuntimeError('teardown failed')

def test_teardown(broken_teardown):
    pass
";

    // Has a test ID ending like one in EdgeCases, and fails when it is imported to run a test of another file.
    private const string OtherFile = @"
import os
assert not os.environ.get('TPMS_TEST_ID')

def test_teardown():
    pass
";

    private static Type type;
    private static object viewModel;

    [STAThread]
    private static int Main(string[] args)
    {
        string directory = Path.Combine(Path.GetTempPath(), "PythonTestProjectCheck " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        string originalDirectory = Environment.CurrentDirectory;
        try
        {
            string sample = Path.GetFullPath(args[1]);
            Assembly runner = Assembly.LoadFrom(Path.GetFullPath(args[0]));
            runner.GetType("TestRunner.Utilities.TestResultHistory", true).GetField("HistoryPath", StaticFlags)
                .SetValue(null, Path.Combine(directory, "ResultHistory.xml"));

            type = runner.GetType("TestRunner.ViewModels.TestCasesViewModel", true);
            Activator.CreateInstance(runner.GetType("TestRunner.ViewModels.LoggerViewModel", true));
            viewModel = Activator.CreateInstance(type, true);
            type.GetProperty("TestResultOutputFolder", StaticFlags).SetValue(null, directory, null);
            type.GetField("AutoSendEmail", StaticFlags).SetValue(null, (bool?)false);

            object[] tests = Load(sample);
            Assert(tests.Length == 7, "Expected 7 tests, found " + tests.Length);
            object passing = Find(tests, "test_functional.TestFunctional.test_addition_returns_sum");
            Assert((string)Property(passing, "Name") == "test_addition_returns_sum", "Name");
            Assert((string)Property(passing, "Owner") == "Bailin", "Owner");
            Assert((int)Property(passing, "Priority") == 0, "Priority");
            Assert((string)Property(passing, "Description") == "Tests that integer addition returns the expected sum.", "Description");
            Assert(!(bool)Property(passing, "Ignore"), "Not ignored");
            Assert((bool)Property(Find(tests, "test_functional.TestFunctional.test_ignored"), "Ignore"), "Ignored");
            Assert((string)Property(Find(tests, "data.test_data.TestData.test_bid_is_not_higher_than_ask"), "Custom1") == "Quality",
                "Subfolder test and custom property");
            object failing = Find(tests, "test_functional.TestFunctional.test_intentional_failure_returns_failure");
            Assert((int)Property(failing, "Priority") == 2, "Attributes belong to their own test");

            Run(sample, passing, "Passed", null);
            Run(sample, failing, "Failed", "assert (2 + 2) == 5");
            Run(sample, Find(tests, "data.test_data.TestData.test_price_file_contains_expected_rics"), "Passed", null);

            string edgeCases = Path.Combine(directory, "pytest.ini");
            File.WriteAllText(edgeCases, "[pytest]");
            Directory.CreateDirectory(Path.Combine(directory, "sub", "deep"));
            File.WriteAllText(Path.Combine(directory, "sub", "deep", "test_edge.py"), EdgeCases);
            File.WriteAllText(Path.Combine(directory, "test_other.py"), OtherFile);
            tests = Load(edgeCases);
            Find(tests, "test_other.test_teardown");
            object first = Find(tests, "sub.deep.test_edge.TestFirst.test_same_name");
            Assert((string)Property(first, "Owner") == "Class owner", "Class marker");
            Assert((string)Property(Find(tests, "sub.deep.test_edge.TestFirst.test_override"), "Owner") == "Test owner", "Overridden marker");
            Assert((string)Property(Find(tests, "sub.deep.test_edge.TestFirst.test_override"), "Custom2") == "Test", "Overridden property");
            Run(edgeCases, first, "Passed", null);
            Assert(((string)Property(first, "StdOut")).Contains("caf\u00e9 \u20ac ?[31mred"), "Output: " + Property(first, "StdOut"));
            Run(edgeCases, Find(tests, "sub.deep.test_edge.TestSecond.test_same_name"), "Failed", "second class");
            Run(edgeCases, tests.Single(test => ((string)Property(test, "Name")).StartsWith("test_parameter")), "Passed", null);
            Run(edgeCases, Find(tests, "sub.deep.test_edge.test_runtime_skip"), "NotExecuted", "not today");
            Run(edgeCases, Find(tests, "sub.deep.test_edge.test_teardown"), "Failed", "teardown failed");

            string invalid = Path.Combine(directory, "test_invalid.py");
            File.WriteAllText(invalid, "import missing_module_for_check");
            AssertLoadFails(invalid, "missing_module_for_check");

            // A single file loads without the rest of its folder.
            Assert(Load(Path.Combine(directory, "test_other.py")).Length == 1, "Single file");

            string noTests = Path.Combine(directory, "helper.py");
            File.WriteAllText(noTests, "value = 1");
            Assert(Load(noTests).Length == 0, "A file without tests loads as empty");

            Environment.SetEnvironmentVariable("PATH", Environment.SystemDirectory);
            AssertLoadFails(sample, "Python was not found on PATH");

            Console.WriteLine("PASS: Python discovery, markers, test runs, and load errors.");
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

    private static object[] Load(string path)
    {
        type.GetProperty("LocalTestDllUrl", StaticFlags).SetValue(null, path, null);
        type.GetMethod("LoadAssembly", InstanceFlags).Invoke(viewModel, null);
        type.GetMethod("LoadTests", InstanceFlags).Invoke(viewModel, new object[] { "Category", "Area", "" });
        return ((IEnumerable)type.GetProperty("TestCasesModel", InstanceFlags).GetValue(viewModel, null)).Cast<object>().ToArray();
    }

    private static void AssertLoadFails(string path, string expectedMessage)
    {
        try
        {
            Load(path);
        }
        catch (TargetInvocationException exception)
        {
            Assert(exception.InnerException is InvalidOperationException && exception.InnerException.Message.Contains(expectedMessage),
                "Load error: " + exception.InnerException);
            return;
        }

        throw new InvalidOperationException("Expected loading to fail: " + path);
    }

    private static object Find(object[] tests, string id)
    {
        object found = tests.SingleOrDefault(test => (string)Property(test, "ID") == id);
        Assert(found != null, "Test not found: " + id);
        return found;
    }

    private static void Run(string path, object test, string expectedState, string expectedMessage)
    {
        type.GetMethod("RunTestByID", InstanceFlags).Invoke(viewModel, new[] { path, test });
        DateTime deadline = DateTime.Now.AddMinutes(1);
        while (Property(test, "BriefErrorMessage") == null || Property(test, "State").ToString() == "Running")
        {
            Assert(DateTime.Now < deadline, "Timed out waiting for " + Property(test, "ID"));
            // The runner logs through this thread's dispatcher.
            Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(delegate { }));
            Thread.Sleep(100);
        }

        string message = (string)Property(test, "ErrorMessage");
        Assert(Property(test, "State").ToString() == expectedState && (expectedMessage == null || message.Contains(expectedMessage)),
            Property(test, "ID") + ": " + Property(test, "State") + " " + message);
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
