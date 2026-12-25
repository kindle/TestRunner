using System.Globalization;
using SslCom.Helper;

namespace ccc.test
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
                Assert.Inconclusive("Ignored: CCC data tests do not run on weekends (GMT).");
            }
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(1)]
        [Description("Compares FID 875 for B20YCD=R between the SIT and production feeds.")]
        public void DataTest_Compare_Prod_SIT_Values_B20YCD_R()
        {
            RTC.CompareRicFids("B20YCD=R", [393, 875]);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(1)]
        [Description("Compares FID 875 for AREI7YCD=R between the SIT and production feeds.")]
        public void DataTest_Compare_Prod_SIT_Values_AREI7YCD_R()
        {
            RTC.CompareRicFids("AREI7YCD=R", [393, 875]);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(1)]
        [Description("Compares FID 875 for IGWTEL5YCD=R between the SIT and production feeds.")]
        public void DataTest_Compare_Prod_SIT_Values_IGWTEL5YCD_R()
        {
            RTC.CompareRicFids("IGWTEL5YCD=R", [393, 875]);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(1)]
        [Description("Compares FID 875 for ABAN5YCD=R between the SIT and production feeds.")]
        public void DataTest_Compare_Prod_SIT_Values_ABAN5YCD_R()
        {
            RTC.CompareRicFids("ABAN5YCD=R", [393, 875]);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(1)]
        [Description("Compares FID 875 for BBBBAN20YCD=R between the SIT and production feeds.")]
        public void DataTest_Compare_Prod_SIT_Values_BBBBAN20YCD_R()
        {
            RTC.CompareRicFids("BBBBAN20YCD=R", [393, 875]);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(1)]
        [Description("Verify FID 875 for a sample CCC RIC in SIT feeds.")]
        public void DataTest_Verify_SIT_Values_CCC_Sample_RICs()
        {
            DateTime utcNow = DateTime.UtcNow;
            if (utcNow.TimeOfDay < TimeSpan.FromHours(3))
            {
                string message = "Ignored: data calculation has not completed yet. This test only runs after 03:00 GMT. Current GMT time: " + utcNow.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + ".";
                Console.WriteLine(message);
                Assert.Inconclusive(message);
            }

            string previousWorkingDayDate = DateUtils.GetPreviousWorkingDayDate();
            RTC.VerifyRicFid("B20YCD=R", 875, previousWorkingDayDate, RTC.Sit);
            RTC.VerifyRicFid("AREI7YCD=R", 875, previousWorkingDayDate, RTC.Sit);
            RTC.VerifyRicFid("IGWTEL5YCD=R", 875, previousWorkingDayDate, RTC.Sit);
            RTC.VerifyRicFid("IGWTEL5YCD=R", 875, previousWorkingDayDate, RTC.Sit);
            RTC.VerifyRicFid("ABAN5YCD=R", 875, previousWorkingDayDate, RTC.Sit);
            RTC.VerifyRicFid("BBBBAN20YCD=R", 875, previousWorkingDayDate, RTC.Sit);
        }

    }
}
