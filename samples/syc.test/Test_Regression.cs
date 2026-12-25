using SslCom.Helper;
using System.Globalization;

namespace syc.test
{
    [TestClass]
    public sealed class Test_Regression
    {
        /// <summary>
        /// https://jira.refinitiv.com/browse/APX10-9179
        /// SOVYC Due to SELF CDS source fid 970 empty, SOVYC output RIC publish 0 Asset SWAP Spread value
        /// Example DEGVCUSD5Y= is near 0.
        /// Source is ESGV5YUSAC=R, the fid 970 is empty at this time.
        /// </summary>
        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verify SOVYC SELF source is not empty")]
        public void RegressionTest_Verify_SOVYC_SELF_SOURCE_NOT_Empty()
        {
            string actual = RTC.GetRicFids("ESGV5YUSAC=R", new[] { 970 }, RTC.Prod, "SYC")[970];
            Assert.IsFalse(string.IsNullOrWhiteSpace(actual), "FID 970 for ESGV5YUSAC=R should not be empty.");
        }

        /// <summary>
        /// When the benchmark spread is zero, check the log for an Adfin error such as 'First column values must be sorted'.
        /// Benchmark chain RIC tenors must be in order when the app restarts daily and sources the chain event.
        /// https://lseg-prod.atlassian.net/wiki/spaces/~6022380/pages/606995951/2026-11-03+16545092+-+Benchmark+Spread+Showing+0+Value
        /// </summary>
        [TestMethod]
        [Owner("Bailin")]
        [Priority(2)]
        [Description("Verifies FID 3304 is greater than zero for the listed USD curve RICs on production.")]
        public void RegressionTest_Verify_USD_Curve_FID_3304_Is_Positive_PROD()
        {
            string[] rics = { "AAUSD4Y=", "AUSD6Y=", "BBBUSD8Y=", "BBUSD15Y=" };
            foreach (string ric in rics)
            {
                string actual = RTC.GetRicFids(ric, new[] { 3304 }, RTC.Prod, "SYC")[3304];
                Assert.IsTrue(
                    double.TryParse(actual, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) && value > 0,
                    "FID 3304 for " + ric + " should be greater than zero, but was '" + actual + "'. Check the benchmark RIC maturity date.");
            }
        }
    }
}