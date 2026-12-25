using SslCom.Helper;
using System.Globalization;

namespace syc.test
{
    [TestClass]
    public sealed class Test_Data
    {
        [TestInitialize]
        public void SkipWeekends()
        {
            EnsureWeekday(DateTime.UtcNow);
        }

        internal static void EnsureWeekday(DateTime utcNow)
        {
            if (utcNow.DayOfWeek == DayOfWeek.Saturday || utcNow.DayOfWeek == DayOfWeek.Sunday)
            {
                Assert.Inconclusive("Ignored: SYC data tests do not run on weekends (GMT).");
            }
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(1)]
        [Description("Verifies AAAUSDBMK FID 316 contains the successful curve update message with the expected date based on the 11:30 GMT opening time.")]
        public void DataTest_Verify_AAAUSDBMK_Update_Status_PROD()
        {
            //USDBONDS    I:USDSROIS PL:13 TC:D:Y:D M:12:00/22:00 R:11:30/21:30 MC:USA_FI DP:6
            DateTime utcNow = DateTime.UtcNow;
            if (utcNow.DayOfWeek == DayOfWeek.Monday && utcNow.TimeOfDay < TimeSpan.FromHours(12))
            {
                string message = "Ignored: AAAUSDBMK market opens at 12:00 GMT on Monday. Current GMT time: " + utcNow.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + ".";
                Console.WriteLine(message);
                Assert.Inconclusive(message);
            }

            string actual = RTC.GetRicFids("AAAUSDBMK", new[] { 316 }, RTC.Prod, "SYC")[316];
            string expectedDate = utcNow.TimeOfDay < TimeSpan.FromHours(11.5)
                ? DateUtils.GetPreviousWorkingDayDate()
                : utcNow.ToString("dd-MMM-yy", CultureInfo.InvariantCulture);
            string expected = "Curve updating successfully on " + expectedDate;
            StringAssert.Contains(actual, expected);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(1)]
        [Description("Verifies AAAEURBMK FID 316 contains the successful curve update message with the expected date based on the 06:30 GMT opening time.")]
        public void DataTest_Verify_AAAEURBMK_Update_Status_PROD()
        {
            //EURBONDS       I:EURAB6EIRS     PL:14 M:06:00/17:00 R:06:30/15:30 MC:EMU FI DP:6
            DateTime utcNow = DateTime.UtcNow;
            if (utcNow.DayOfWeek == DayOfWeek.Monday && utcNow.TimeOfDay < TimeSpan.FromHours(6))
            {
                string message = "Ignored: AAAEURBMK market opens at 06:00 GMT on Monday. Current GMT time: " + utcNow.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + ".";
                Console.WriteLine(message);
                Assert.Inconclusive(message);
            }

            string actual = RTC.GetRicFids("AAAEURBMK", new[] { 316 }, RTC.Prod, "SYC")[316];
            string expectedDate = utcNow.TimeOfDay < TimeSpan.FromHours(6.5)
                ? DateUtils.GetPreviousWorkingDayDate()
                : utcNow.ToString("dd-MMM-yy", CultureInfo.InvariantCulture);
            string expected = "Curve updating successfully on " + expectedDate;
            StringAssert.Contains(actual, expected);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(1)]
        [Description("Verifies AAJPYBMK FID 316 contains the successful curve update message with today's GMT date for the overnight session.")]
        public void DataTest_Verify_AAJPYBMK_Update_Status_PROD()
        {
            //JPYBONDS       I:JPYOIS          PL:8 M:23:45/16:00 R:23:00/06:02 MC:JAP_FI DP:6
            string actual = RTC.GetRicFids("AAJPYBMK", new[] { 316 }, RTC.Prod, "SYC")[316];
            DateTime utcNow = DateTime.UtcNow;
            // The session crosses midnight, so updates after midnight carry today's GMT date.
            string expectedDate = utcNow.ToString("dd-MMM-yy", CultureInfo.InvariantCulture);
            string expected = "Curve updating successfully on " + expectedDate;
            StringAssert.Contains(actual, expected);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(1)]
        [Description("Verifies ACNYBMK FID 316 contains the successful curve update message with the expected date based on the 00:30 GMT opening time.")]
        public void DataTest_Verify_ACNYBMK_Update_Status_PROD()
        {
            //CNYBONDS       I:CNYQM7RIRS      PL:4 M:01:00/11:00 R:00:30/10:30 MC:CHN_FI DP:6
            string actual = RTC.GetRicFids("ACNYBMK", new[] { 316 }, RTC.Prod, "SYC")[316];
            DateTime utcNow = DateTime.UtcNow;
            string expectedDate = utcNow.TimeOfDay < TimeSpan.FromHours(0.5)
                ? DateUtils.GetPreviousWorkingDayDate()
                : utcNow.ToString("dd-MMM-yy", CultureInfo.InvariantCulture);
            string expected = "Curve updating successfully on " + expectedDate;
            StringAssert.Contains(actual, expected);
        }
    }
}
