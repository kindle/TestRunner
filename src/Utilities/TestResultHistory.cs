namespace TestRunner.Utilities
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Xml.Linq;
    using TestRunner.Models;

    internal static class TestResultHistory
    {
        private static readonly object SyncRoot = new object();
        internal static string HistoryPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "TestRunner", "ResultHistory.xml");

        internal static void Record(TestCase test)
        {
            if (!IsCompleted(test)) return;

            lock (SyncRoot)
            {
                try
                {
                    XDocument document = Load();
                    XElement entry = FindTest(document, test.ID);
                    if (entry == null)
                    {
                        entry = new XElement("Test", new XAttribute("id", test.ID));
                        document.Root.Add(entry);
                    }

                    MergeResult(entry, test);
                    Directory.CreateDirectory(Path.GetDirectoryName(HistoryPath));
                    document.Save(HistoryPath);
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        internal static List<TestCaseState> GetResults(TestCase test)
        {
            lock (SyncRoot)
            {
                XElement entry = FindTest(Load(), test.ID) ?? new XElement("Test");
                if (IsCompleted(test)) MergeResult(entry, test);
                return entry.Elements("Result").Select(result =>
                {
                    TestCaseState state;
                    return Enum.TryParse((string)result.Attribute("state"), out state)
                        ? state
                        : (bool)result.Attribute("passed") ? TestCaseState.Passed : TestCaseState.Failed;
                }).ToList();
            }
        }

        internal static List<DateTime> GetResultEndTimes(TestCase test)
        {
            lock (SyncRoot)
            {
                XElement entry = FindTest(Load(), test.ID) ?? new XElement("Test");
                if (IsCompleted(test)) MergeResult(entry, test);
                return entry.Elements("Result")
                    .Select(result => new DateTime((long)result.Attribute("end"), DateTimeKind.Utc))
                    .ToList();
            }
        }

        internal static List<string> GetResultErrors(TestCase test)
        {
            lock (SyncRoot)
            {
                XElement entry = FindTest(Load(), test.ID) ?? new XElement("Test");
                if (IsCompleted(test)) MergeResult(entry, test);
                return entry.Elements("Result").Select(result => (string)result.Attribute("error") ?? string.Empty).ToList();
            }
        }

        private static bool IsCompleted(TestCase test)
        {
            return !string.IsNullOrEmpty(test.ID) && test.EndTime.HasValue &&
                test.State != TestCaseState.Pending && test.State != TestCaseState.Running &&
                test.State != TestCaseState.NotSet;
        }

        private static XDocument Load()
        {
            try
            {
                if (File.Exists(HistoryPath)) return XDocument.Load(HistoryPath);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (System.Xml.XmlException) { }
            return new XDocument(new XElement("History"));
        }

        private static XElement FindTest(XDocument document, string id)
        {
            return document.Root.Elements("Test").FirstOrDefault(entry => (string)entry.Attribute("id") == id);
        }

        private static void MergeResult(XElement entry, TestCase test)
        {
            string end = test.EndTime.Value.ToUniversalTime().Ticks.ToString(CultureInfo.InvariantCulture);
            XElement existing = entry.Elements("Result").FirstOrDefault(result => (string)result.Attribute("end") == end);
            if (existing != null) existing.Remove();
            entry.Add(new XElement("Result", new XAttribute("end", end),
                new XAttribute("passed", test.State == TestCaseState.Passed),
                new XAttribute("state", test.State),
                new XAttribute("error", test.State == TestCaseState.Passed ? string.Empty : test.BriefErrorMessage ?? string.Empty)));
            List<XElement> results = entry.Elements("Result")
                .OrderBy(result => (long)result.Attribute("end")).ToList();
            entry.RemoveNodes();
            entry.Add(results.Skip(Math.Max(0, results.Count - 6)));
        }
    }
}