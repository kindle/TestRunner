using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using System.Text;

namespace syc.analysis
{
    [TestClass]
    public sealed class DataTest
    {
        private static readonly string[] Tiles = { "ZSYCSOURCE1", "ZSYCSOURCE2", "ZSYCSOURCE3", "XSYCTESTTILE" };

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
        [Description("Walks the SYC tile pages, master curves, X control pages and profile pages on PROD and writes syc-curves-yyyy-MM-dd_HH_mm_ss.json.")]
        public void DataTest_SYC_Analysis()
        {
            string directory = Path.GetDirectoryName(typeof(DataTest).Assembly.Location)!;
            Report report = new Analyzer(RTC.Prod, SycConfig.Load(directory), Log).Run(Tiles);
            WriteReport("syc-curves", report);

            string[] missingTiles = report.Tiles.Where(tile => !tile.Found).Select(tile => tile.Name).ToArray();
            Assert.AreEqual(0, missingTiles.Length, "Tiles not loaded: " + string.Join(", ", missingTiles));
            Assert.IsTrue(report.MasterCurveCount > 0, "No master curves were found on the tile pages.");
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Walks the SOVYC tile ZSOVYCSOURCE, its SOVYCCRV pages and their target, source and zero curve chains on PROD and writes sovyc-curves-yyyy-MM-dd_HH_mm_ss.json.")]
        public void DataTest_SOVYC_Analysis()
        {
            string directory = Path.GetDirectoryName(typeof(DataTest).Assembly.Location)!;
            SovycReport report = new Analyzer(RTC.Prod, SycConfig.Load(directory), Log).RunSovyc("ZSOVYCSOURCE");
            WriteReport("sovyc-curves", report);

            Assert.IsNull(report.TileError, "Tile ZSOVYCSOURCE not loaded: " + report.TileError);
            Assert.IsTrue(report.CurveCount > 0, "No curves were found on the SOVYCCRV pages.");
        }
    }
}
