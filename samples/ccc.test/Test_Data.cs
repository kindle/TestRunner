namespace ccc.test
{
    [TestClass]
    public sealed class Test_Data
    {
        [TestMethod]
        [Owner("Bailin")]
        [Priority(1)]
        [Description("Compares FID 875 for a sample CCC RIC between the SIT and production feeds.")]
        public void DataTest_Verify_CCC_Sample_RICs()
        {
            //latest Spreads and Date
            RTC.CompareRicFids("B20YCD=R", [393,875]);
            RTC.CompareRicFids("AREI7YCD=R", [393, 875]);
            RTC.CompareRicFids("IGWTEL5YCD=R", [393, 875]);
            RTC.CompareRicFids("IGWTEL5YCD=R", [393, 875]);
            RTC.CompareRicFids("ABAN5YCD=R", [393, 875]);
            RTC.CompareRicFids("BBBBAN20YCD=R", [393, 875]);

            RTC.VerifyRicFid("0#EURBONDS", 800, "0#EURSECBONDS", RTC.Sit);
            RTC.VerifyRicFid("0#EURMESBONDS", 800, "0#BBVAEURM", RTC.Sit);
            //RTC.VerifyRicFid("B20YCD=R", 875, "02 OCT 2026", RTC.Sit);
            //RTC.VerifyRicFid("B20YCD=R", 875, "02 OCT 2026", RTC.Prod);
        }
    }
}
