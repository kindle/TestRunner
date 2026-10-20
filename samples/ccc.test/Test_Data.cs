using System.Globalization;
using SslCom.Helper;

namespace ccc.test
{
    [TestClass]
    public sealed class Test_Data
    {
        [TestMethod]
        [Owner("Bailin")]
        [Priority(1)]
        [Description("Compares FID 875 for a sample CCC RIC between the SIT and production feeds.")]
        public void DataTest_Compare_Prod_SIT_Values_CCC_Sample_RICs()
        {
            //latest Spreads and Date
            RTC.CompareRicFids("B20YCD=R", [393,875]);
            RTC.CompareRicFids("AREI7YCD=R", [393, 875]);
            RTC.CompareRicFids("IGWTEL5YCD=R", [393, 875]);
            RTC.CompareRicFids("IGWTEL5YCD=R", [393, 875]);
            RTC.CompareRicFids("ABAN5YCD=R", [393, 875]);
            RTC.CompareRicFids("BBBBAN20YCD=R", [393, 875]);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(1)]
        [Description("Verify FID 875 for a sample CCC RIC in SIT feeds.")]
        public void DataTest_Verify_SIT_Values_CCC_Sample_RICs()
        {
            DateTime utcNow = DateTime.UtcNow;
            if (utcNow.TimeOfDay < TimeSpan.FromHours(3.5))
            {
                string message = "Ignored: data calculation has not completed yet. This test only runs after 03:30 GMT. Current GMT time: " + utcNow.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + ".";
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
