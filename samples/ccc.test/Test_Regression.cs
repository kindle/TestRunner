using System.Globalization;
using System.Text.RegularExpressions;
using SslCom.Helper;

namespace ccc.test
{
    [TestClass]
    public sealed class Test_Regression
    {
        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies SELF qualifier chain bond FID 4799 is updated to the previous working day on the production feed.")]
        public void RegressionTest_SELF_QualifierChain_4799_Prod()
        {
            //CCC RIC: ASOV1YCD=R
            //Qualifier chain: 0#ASOV1YCDQ=R

            //sample bonds:
            string[] rics = ["CLGV1YUSAC=R", "LVGV1YUSAC=R"];
            string previousWorkingDayDate = DateUtils.GetPreviousWorkingDayDate();

            foreach (string ric in rics)
            {
                Dictionary<int, string> values = RTC.GetRicFids(ric, [4799], RTC.Prod);

                Assert.AreEqual(previousWorkingDayDate, values[4799].Trim(),
                    "SELF Qualifier Chain BOND FID 4799 is not updated" + ric);
            }
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the CCC status page update date and previous working day value on the production feed.")]
        public void RegressionTest_StatusPage_Prod()
        {
            string today = DateTime.UtcNow.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture);
            string previousWorkingDayDate = DateUtils.GetPreviousWorkingDayDate("MM/dd/yyyy");
            Dictionary<int, string> values = RTC.GetRicFids("CCCCPD", [315, 316], RTC.Prod);

            StringAssert.StartsWith(values[315], today, "CCCCPD FID 315 must start with today's UTC date.");

            const string timePattern = @"(?:0?[1-9]|1[0-2]):[0-5][0-9]:[0-5][0-9] [AP]M";
            string statusPattern = @"\ACDSEODCONTROL=R updated: " + Regex.Escape(today) + " " + timePattern
                + " Value:" + Regex.Escape(previousWorkingDayDate) + " Next:" + timePattern + @"\z";
            StringAssert.Matches(values[316].TrimEnd(), new Regex(statusPattern),
                "CCCCPD FID 316 must show today's UTC update date and Value:" + previousWorkingDayDate + ".");
        }
    }
}
