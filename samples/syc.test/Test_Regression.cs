using SslCom.Helper;

namespace syc.test
{
    [TestClass]
    public sealed class Test_Regression
    {
        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies sample FID 800 values from the SIT feed.")]
        public void RegressionTest_Verify_Sample_RICs()
        {
            RTC.VerifyRicFid("0#EURBONDS", 800, "0#EURSECBONDS", RTC.Prod, "SYC");
            RTC.VerifyRicFid("0#EURMESBONDS", 800, "0#BBVAEURM", RTC.Prod, "SYC");
        }
    }
}