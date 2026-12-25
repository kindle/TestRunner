using System.Globalization;
using System.Text.RegularExpressions;
using SslCom.Helper;

namespace ccc.test
{
    [TestClass]
    public sealed class Test_Regression
    {

        /// <summary>
        /// Verifies SELF qualifier chain bond FID 4799 stop updating since 11 DEC 2026
        /// Issue: spike value not excluded as standard deviattion max value changed due to 4799 not updating
        /// https://jira.refinitiv.com/browse/APX10-9188
        /// </summary>
        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies SELF qualifier chain bond FID 4799 stop updating since 11 DEC 2026")]
        public void RegressionTest_SELF_QualifierChain_4799_Cause_Outlier_Not_Excluded_Prod()
        {
            //CCC RIC: UVN5YUSAX=R

            //sample bonds:
            string[] rics = new[] { "UVN5YUSAX=R", "UVN1YUSAX=R" };
            string previousWorkingDayDate = DateUtils.GetPreviousWorkingDayDate();

            foreach (string ric in rics)
            {
                Dictionary<int, string> values = RTC.GetRicFids(ric, new[] { 4799 }, RTC.Prod);

                Assert.AreEqual(previousWorkingDayDate, values[4799].Trim(),
                    "SELF Qualifier Chain BOND FID 4799 is not updated" + ric);
            }
        }


        /// <summary>
        /// Verifies SELF qualifier chain bond FID 4799 stop updating since 11 DEC 2026
        /// Issue: output value is 0. 
        /// https://jira.refinitiv.com/browse/APX10-9198
        /// </summary>
        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies SELF qualifier chain bond FID 4799 stop updating since 11 DEC 2026")]
        public void RegressionTest_SELF_QualifierChain_4799_Cause_6M1Y_Zero_Prod()
        {
            //CCC RIC: 0#BBAUTCDBMK=  6M 1Y
            //Qualifier chain: 0#BBAUT6MCDC=R 0#BBAUT1YCDC=R

            //sample bonds:
            string[] rics = ["GEEB6MEUAM=R", "GEEB1YEUAM=R"];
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
            string RIC = "CCCCPD";
            string today = DateTime.UtcNow.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture);
            string previousWorkingDayDate = DateUtils.GetPreviousWorkingDayDate("MM/dd/yyyy");
            Dictionary<int, string> values = RTC.GetRicFids(RIC, [315, 316], RTC.Prod);

            Assert.IsTrue(DateTime.TryParseExact(values[315].Split(' ')[0], "M/d/yyyy",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime statusDate),
                "CCCCPD FID 315 must start with a valid date.");
            Assert.AreEqual(today, statusDate.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture),
                "CCCCPD FID 315 must start with today's UTC date.");

            const string timePattern = @"(?:0?[1-9]|1[0-2]):[0-5][0-9]:[0-5][0-9] [AP]M";
            string todayPattern = Regex.Replace(Regex.Escape(today), @"\b0(?=\d/)", "0?");
            string previousWorkingDayPattern = Regex.Replace(Regex.Escape(previousWorkingDayDate), @"\b0(?=\d/)", "0?");
            string statusPattern = @"\ACDSEODCONTROL=R updated: " + todayPattern + " " + timePattern
                + " Value:" + previousWorkingDayPattern + " Next:" + timePattern + @"\z";
            StringAssert.Matches(values[316].TrimEnd(), new Regex(statusPattern),
                "CCCCPD FID 316 must show today's UTC update date and Value:" + previousWorkingDayDate + ".");
        }
    }
}
