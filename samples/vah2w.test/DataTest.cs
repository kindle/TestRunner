namespace vah2w
{
    [TestClass]
    public sealed class DataTest
    {
        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verify SPS RIC exists.")]
        public void DataTest_SPS_RIC_Verify()
        {
            RTC.VerifyRicFid(".[SPSEVAIVAH08-P1", 6469, "QLN2VAH08FF1VAH08NG", RTC.Sit);
        }
    }
}
