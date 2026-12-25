using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Text.RegularExpressions;
using System.Windows.Data;

internal static class EmailPerformanceHistoryCheck
{
    private static Type testType;
    private static Type stateType;
    private static Type historyType;
    private static Type officeType;

    [STAThread]
    private static int Main(string[] args)
    {
        string directory = Path.Combine(Path.GetTempPath(), "EmailHistoryCheck-" + Guid.NewGuid().ToString("N"));
        try
        {
            Assembly runner = Assembly.LoadFrom(args[0]);
            testType = runner.GetType("TestRunner.Models.TestCase", true);
            stateType = runner.GetType("TestRunner.Models.TestCaseState", true);
            historyType = runner.GetType("TestRunner.Utilities.TestResultHistory", true);
            officeType = runner.GetType("TestRunner.Utilities.OfficeHelper", true);
            string path = Path.Combine(directory, "history.xml");
            historyType.GetField("HistoryPath", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, path);
            DateTime start = new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);
            object test = CreateTest("Suite.One.Check", "Passed", start);

            Assert(Markers(test) == "_____P", "First run must have five blank cells and one P.");
            Assert(!File.Exists(path), "Generating an email must not save a new execution.");
            string firstTooltip = start.ToLocalTime().ToString("ddd_yyyy-MM-dd_HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);
            string firstAnchor = firstTooltip.Replace(" ", "\u00A0");
            Assert(Email(test).Contains("<a href=\"#" + firstAnchor + "\" name=\"" + firstAnchor + "\" title=\"" + firstTooltip + "\""),
                "A performance marker must show its weekday, date, and time in its title.");
            Record(test);
            string firstEmail = Email(test);
            Assert(firstEmail == Email(test) && Results(test).Count == 1, "Resending must not duplicate results.");

            string[] states = { "Failed", "Passed", "Timeout", "Passed", "Inconclusive", "Passed", "NotExecuted" };
            for (int index = 0; index < states.Length; index++)
            {
                test = CreateTest("Suite.One.Check", states[index], start.AddMinutes(index + 1));
                Record(test);
            }
            Assert(Markers(test) == "PNPNPN", "Keep only the latest six, oldest to newest, with skipped and inconclusive outcomes marked N.");
            string historyEmail = Email(test);
            for (int index = 1; index < states.Length; index++)
            {
                string expectedTitle = "title=\"" + start.AddMinutes(index + 1).ToLocalTime()
                    .ToString("ddd_yyyy-MM-dd_HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture) + "\"";
                Assert(historyEmail.Contains(expectedTitle), "Each retained performance marker must show its own execution weekday, date, and time.");
            }
            Assert(Email(test).Contains("color: #00B0F0;\">NotExecuted</td>"), "NotExecuted result text must be light blue.");
            Assert(Regex.IsMatch(Email(test), "background-color: #00B0F0; color:#FFFFFF;\"><a\\b[^>]*>N</a></td>"), "NotExecuted performance must be a blue N.");
            Record(test);
            Assert(Results(test).Count == 6, "Recording the same completion twice must not duplicate it.");

            object other = CreateTest("Suite.Two.Check", "Failed", start);
            Record(other);
            Assert(Markers(other) == "_____F", "Tests sharing a short name must have separate histories.");
            Assert(Regex.IsMatch(Email(other), "background-color: #FE5815; color:#FFFFFF;\"><a\\b[^>]*>F</a></td>"), "Failed performance must be a red F.");
            object errored = CreateTest("Suite.Three.Check", "Failed", start);
            testType.GetProperty("BriefErrorMessage").SetValue(errored, "Expected <1> but was <2>", null);
            Record(errored);
            Assert(Email(errored).Contains("&#10;Expected &lt;1&gt; but was &lt;2&gt;\""), "F tooltip must include the encoded error message after the date.");
            Assert(!Email(test).Contains("&#10;Expected"), "P tooltips must not include an error message.");
            object reloaded = CreateTest("Suite.One.Check", "NotSet", null);
            Assert(Markers(reloaded) == "PNPNPN", "A fresh test object must reload persisted history.");
            Assert(Regex.IsMatch(Email(reloaded), "background-color: #00B0F0; color:#FFFFFF;\"><a\\b[^>]*>N</a></td>"), "Persisted NotExecuted history must remain blue.");
            string saved = File.ReadAllText(path);
            File.Move(path, path + ".saved");
            Assert(Results(reloaded).Count == 0, "History must be read from disk, not a process-only cache.");
            File.WriteAllText(path, saved);
            Assert(Results(reloaded).Count == 6, "Restored history must reload from disk.");
            File.WriteAllText(path, "<History><Test id=\"Suite.Legacy.Check\"><Result end=\"1\" passed=\"true\"/><Result end=\"2\" passed=\"false\"/></Test></History>");
            object legacy = CreateTest("Suite.Legacy.Check", "NotSet", null);
            Assert(Markers(legacy) == "____PF", "Older pass/fail-only history must remain readable.");
            Assert(Regex.IsMatch(Email(legacy), "background-color: #FE5815; color:#FFFFFF;\"><a\\b[^>]*>F</a></td>"), "Legacy failures must show a red F.");
            File.WriteAllText(path, saved);

            object pending = CreateTest("Suite.New.Check", "Pending", start);
            Record(pending);
            Assert(Markers(pending) == "______", "Pending tests must not be recorded as failures.");
            object running = CreateTest("Suite.New.Check", "Running", start);
            Record(running);
            Assert(Results(running).Count == 0, "Running tests must not be recorded.");
            object unfinished = CreateTest("Suite.New.Check", "Passed", null);
            Record(unfinished);
            Assert(Results(unfinished).Count == 0, "A completion time is required.");

            File.WriteAllText(path, "<broken");
            Assert(Results(reloaded).Count == 0, "Damaged history must not prevent email generation.");
            Record(other);
            Assert(Markers(other) == "_____F", "Recording must recover from damaged history.");
            CheckRemoteDurations(runner, directory, start);
            CheckNotExecutedDetails(runner, start);
            if (args.Length > 1)
            {
                Type helper = runner.GetType("TestRunner.Utilities.MsTestHelper", true);
                string actualMessage = (string)helper.GetMethod("GetDiagnosticSkipMessage")
                    .Invoke(null, new object[] { args[1], "actual-skip" });
                Assert(actualMessage.StartsWith("Assert.Inconclusive failed. Ignored: AAAUSDBMK market opens at 12:00 GMT on Monday. Current GMT time: "),
                    "Actual SYC host diagnostic must supply the assertion message missing from TRX.");
                object actualTest = CreateTest("syc.test.Test_Data.DataTest_Verify_AAAUSDBMK_Update_Status_PROD", "NotExecuted", start);
                testType.GetProperty("ErrorMessage").SetValue(actualTest, actualMessage, null);
                testType.GetProperty("BriefErrorMessage").SetValue(actualTest, actualMessage, null);
                Assert(Email(actualTest).Contains(actualMessage), "Actual host assertion message must appear in email details.");
                Console.WriteLine("PASS: actual SYC skipped assertion recovered from diagnostic log: " + actualMessage);
            }
            Console.WriteLine("PASS: six-result retention/order, blue NotExecuted result and N cells, legacy history, blank padding, persistence, test isolation, resend deduplication, unfinished tests, and damaged-file recovery.");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }

    private static object CreateTest(string id, string state, DateTime? end)
    {
        object test = Activator.CreateInstance(testType, true);
        testType.GetProperty("ID").SetValue(test, id, null);
        testType.GetProperty("Name").SetValue(test, id, null);
        testType.GetProperty("State").SetValue(test, Enum.Parse(stateType, state), null);
        testType.GetProperty("EndTime").SetValue(test, end, null);
        return test;
    }

    private static void CheckRemoteDurations(Assembly runner, string directory, DateTime start)
    {
        Type loggerType = runner.GetType("TestRunner.ViewModels.LoggerViewModel", true);
        Activator.CreateInstance(loggerType);
        loggerType.GetField("logFile", BindingFlags.Static | BindingFlags.NonPublic)
            .SetValue(null, Path.Combine(directory, "remote-results.log"));
        Type serverType = runner.GetType("TestRunner.Utilities.TcpServerHelper", true);
        object server = FormatterServices.GetUninitializedObject(serverType);
        var tests = new ArrayList();
        serverType.GetField("_testCasesModelICollectionView", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(server, new ListCollectionView(tests));
        MethodInfo handleResult = serverType.GetMethod("DealWithMessage", BindingFlags.Instance | BindingFlags.NonPublic);
        object client = Activator.CreateInstance(handleResult.GetParameters()[1].ParameterType);
        string[] durations = { "00:00:01.2500000", "", "1.02:03:04.5000000" };
        for (int index = 0; index < 20; index++)
        {
            string name = "Remote" + index;
            object test = CreateTest("Suite." + name, "Pending", null);
            tests.Add(test);
            string duration = durations[index % durations.Length];
            string message = string.Format(
                "RUNTESTRESULT$<UnitTestResult testName=\"{0}\" outcome=\"Passed\" duration=\"{1}\" startTime=\"{2:o}\" endTime=\"{3:o}\" />",
                name, duration, start, start.AddDays(2));
            handleResult.Invoke(server, new[] { message, client });
            DateTime? actual = (DateTime?)testType.GetProperty("Duration").GetValue(test, null);
            long expectedTicks = duration == "" ? 0 : TimeSpan.Parse(duration, System.Globalization.CultureInfo.InvariantCulture).Ticks;
            Assert(actual.HasValue && actual.Value.Ticks == expectedTicks,
                "Remote duration must contain elapsed ticks only, including fractional seconds, empty values, and day components.");
            Assert(testType.GetProperty("State").GetValue(test, null).ToString() == "Passed", "Remote result parsing must succeed.");
        }
        string email = (string)officeType.GetMethod("GetTestResultMailGreen", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { new ListCollectionView(tests), -1L });
        TimeSpan total = TimeSpan.FromTicks(tests.Cast<object>().Sum(test =>
            ((DateTime?)testType.GetProperty("Duration").GetValue(test, null)).Value.Ticks));
        string expected = string.Format("<strong>{0} hour(s) {1} min(s) {2} sec(s)</strong>", total.Hours, total.Minutes, total.Seconds);
        Assert(email.Contains(expected), "Email for 20 remote results must show the correct total without overflowing.");
        Console.WriteLine("PASS: remote duration parsing and 20-result email generation without overflow.");
    }

    private static void CheckNotExecutedDetails(Assembly runner, DateTime start)
    {
        const string name = "SkippedCheck";
        const string assertion = "Assert.Inconclusive failed. Ignored: market has not opened.";
        Type helperType = runner.GetType("TestRunner.Utilities.MsTestHelper", true);
        string output = "skipped " + name + " (1ms)\r\n  " + assertion + "\r\n  Standard output\r\n    Ignored: market has not opened.\r\n";
        string message = (string)helperType.GetMethod("GetSkipMessage").Invoke(null, new object[] { output, name });
        Assert(message == assertion, "Skip message must preserve the full Assert.Inconclusive details.");
        Type xmlType = runner.GetType("TestRunner.Utilities.XmlHelper", true);
        string result = string.Format(
            "<UnitTestResult testName=\"{0}\" outcome=\"NotExecuted\" duration=\"00:00:00\" startTime=\"{1:o}\" endTime=\"{2:o}\" />",
            name, start, start.AddSeconds(1));
        result = (string)xmlType.GetMethod("AddErrorMessageToXml").Invoke(null, new object[] { result, message });
        object test = CreateTest("Suite." + name, "Pending", null);
        Type serverType = runner.GetType("TestRunner.Utilities.TcpServerHelper", true);
        object server = FormatterServices.GetUninitializedObject(serverType);
        serverType.GetField("_testCasesModelICollectionView", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(server, new ListCollectionView(new ArrayList { test }));
        MethodInfo handleResult = serverType.GetMethod("DealWithMessage", BindingFlags.Instance | BindingFlags.NonPublic);
        object client = Activator.CreateInstance(handleResult.GetParameters()[1].ParameterType);
        handleResult.Invoke(server, new[] { "RUNTESTRESULT$" + result, client });
        Assert(testType.GetProperty("State").GetValue(test, null).ToString() == "NotExecuted", "Skipped result must remain NotExecuted.");
        Assert((string)testType.GetProperty("BriefErrorMessage").GetValue(test, null) == assertion,
            "Remote result must retain the assertion details for email.");
        string email = Email(test);
        Assert(Regex.IsMatch(email, "<td class=\"rColErrorSecondStyle\"[^>]*>\\s*" + Regex.Escape(assertion) + "\\s*</td>"),
            "NotExecuted assertion details must appear in the same email details row used for failures.");
        Assert(email.Contains("color: #00B0F0;\">NotExecuted</td>"), "NotExecuted must remain light blue when details are present.");
        string stdoutResult = string.Format(
            "<UnitTestResult testName=\"{0}\" outcome=\"NotExecuted\" duration=\"00:00:00\" startTime=\"{1:o}\" endTime=\"{2:o}\"><Output><StdOut>Other console output\n{3}\n</StdOut></Output></UnitTestResult>",
            name, start, start.AddSeconds(2), assertion);
        handleResult.Invoke(server, new[] { "RUNTESTRESULT$" + stdoutResult, client });
        Assert((string)testType.GetProperty("ErrorMessage").GetValue(test, null) == assertion,
            "An assertion present only in standard output must be copied to ErrorMessage.");
        Assert((string)testType.GetProperty("BriefErrorMessage").GetValue(test, null) == assertion && Email(test).Contains(assertion),
            "Standard-output assertion details must be available to both the test monitor and email.");
        const string ignored = "Ignored: AAAUSDBMK market opens at 12:00 GMT on Monday. Current GMT time: 09:15:00.";
        const string ignoredAssertion = "Assert.Inconclusive failed. " + ignored;
        string ignoredResult = stdoutResult.Replace(assertion, ignored);
        handleResult.Invoke(server, new[] { "RUNTESTRESULT$" + ignoredResult, client });
        Assert((string)testType.GetProperty("ErrorMessage").GetValue(test, null) == ignoredAssertion,
            "Console.WriteLine's Ignored reason must populate the double-click details ErrorMessage.");
        Assert((string)testType.GetProperty("BriefErrorMessage").GetValue(test, null) == ignoredAssertion && Email(test).Contains(ignoredAssertion),
            "AAAUSDBMK market-opening reason must appear as Assert.Inconclusive in the monitor and email.");
        string existingResult = (string)xmlType.GetMethod("AddErrorMessageToXml")
            .Invoke(null, new object[] { stdoutResult, "Existing skip reason" });
        handleResult.Invoke(server, new[] { "RUNTESTRESULT$" + existingResult, client });
        Assert((string)testType.GetProperty("ErrorMessage").GetValue(test, null) == "Existing skip reason",
            "An existing error message must not be replaced by standard output.");
        Console.WriteLine("PASS: full Assert.Inconclusive message survives skip extraction, remote result handling, and email details rendering.");
    }

    private static void Record(object test)
    {
        historyType.GetMethod("Record", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new[] { test });
    }

    private static IList Results(object test)
    {
        return (IList)historyType.GetMethod("GetResults", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new[] { test });
    }

    private static string Email(object test)
    {
        return (string)officeType.GetMethod("GetTestResultMailGreen", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { new ListCollectionView(new ArrayList { test }), -1L });
    }

    private static string Markers(object test)
    {
            MatchCollection cells = Regex.Matches(Email(test), "<td[^>]*width: 34px[^>]*>(?:<a\\b[^>]*>)?(P|F|N|&nbsp;)(?:</a>)?</td>");
        Assert(cells.Count == 6, "Performance must contain exactly six cells per test case.");
        return string.Concat(cells.Cast<Match>().Select(cell => cell.Groups[1].Value == "&nbsp;" ? "_" : cell.Groups[1].Value));
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}