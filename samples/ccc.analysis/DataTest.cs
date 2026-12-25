using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System.Text;

namespace ccc.analysis
{
    [TestClass]
    public sealed class DataTest
    {
        private static readonly SourceChain[] Sources =
        {
            new SourceChain("0#CDSCURVES", "XCDSCURVES"),
            new SourceChain("0#CDS2CURVES", "XCDS2CURVES")
        };

        public TestContext TestContext { get; set; } = null!;

        private void Log(string message)
        {
            ProgressLog.Info(message);
            TestContext.WriteLine(message);
        }

        private void WriteReport(string prefix, object report)
        {
            // The runner deletes its Deploy_* folder after the run, so write next to it in the TestResult root.
            DirectoryInfo? resultDirectory = new DirectoryInfo(TestContext.TestResultsDirectory ?? Directory.GetCurrentDirectory());
            while (resultDirectory?.Parent != null && !resultDirectory.Name.StartsWith("Deploy_", StringComparison.OrdinalIgnoreCase))
            {
                resultDirectory = resultDirectory.Parent;
            }
            string output = Path.Combine(
                resultDirectory?.Parent?.FullName ?? TestContext.TestResultsDirectory ?? Directory.GetCurrentDirectory(),
                prefix + "-" + DateTime.Now.ToString("yyyy-MM-dd_HH_mm_ss") + ".json");
            Directory.CreateDirectory(Path.GetDirectoryName(output)!);
            var settings = new JsonSerializerSettings
            {
                Formatting = Formatting.Indented,
                NullValueHandling = NullValueHandling.Ignore,
                ContractResolver = new DefaultContractResolver
                {
                    NamingStrategy = new CamelCaseNamingStrategy { ProcessDictionaryKeys = false }
                }
            };
            File.WriteAllText(output, JsonConvert.SerializeObject(report, settings), new UTF8Encoding(false));
            TestContext.AddResultFile(output);
            Log("Written " + output);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Walks the CCC source chains 0#CDSCURVES and 0#CDS2CURVES, their X config pages and each curve's output chain on PROD and writes ccc-curves-yyyy-MM-dd_HH_mm_ss.json.")]
        public void DataTest_CCC_Analysis()
        {
            CccReport report = new Analyzer(RTC.Prod, Log).Run(Sources);
            WriteReport("ccc-curves", report);

            Assert.IsTrue(report.CurveCount > 0, "No curves were found on the CCC source chains.");
            string[] emptyChains = report.Chains.Where(chain => chain.CurveCount == 0).Select(chain => chain.Name).ToArray();
            Assert.AreEqual(0, emptyChains.Length, "Source chains not loaded: " + string.Join(", ", emptyChains));
        }
    }
}
