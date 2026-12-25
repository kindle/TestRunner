namespace zerocurve
{
    /// <summary>
    /// https://lseg-prod.atlassian.net/wiki/spaces/EH/pages/352213170/20260427+p4+9+10
    /// </summary>
    [TestClass]
    public sealed class DataTest_JP : DataTest
    {
        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on 1#ZEROSRC_P4.")]
        public void DataTest_JP_Bond_Derived_ZeroSrcP4_Verify()
        {
            const string ric = "1#ZEROSRC_P4";
            RTC.VerifyRicFid(ManglePrefix + ric, 805, " ZJPYESRCE", RTC.Sit);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [800,801,802,803,804,805,806,807,808,809,810,811,812,813,814]);
            RTC.VerifyRicFid(ManglePrefix + ric, 6480, ".[SPSEVAIVAH08-P4", RTC.Sit);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on ZJPYESRCE.")]
        public void DataTest_JP_Bond_Derived_ZJPYESRCE_Verify()
        {
            const string ric = "ZJPYESRCE";
            RTC.VerifyRicFid(ric, 800, "ZJPYEB1", RTC.Sit);
            RTC.VerifyRicFid(ric, 801, "ZJPYEB2", RTC.Sit);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on 0#JPXSOURCE.")]
        public void DataTest_JP_Bond_Derived_JPXSOURCE_Verify()
        {
            const string ric = "0#JPXSOURCE";
            RTC.VerifyRicFid(ManglePrefix + ric, 800, "0#JPXZ=R", RTC.Sit);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [800,801,802,803,804,805,806,807,808,809,810,811,812,813,814]);
            RTC.VerifyRicFid(ManglePrefix + ric, 6480, ".[SPSEVAIVAH08-P4", RTC.Sit);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on 0#JPXZ=R.")]
        public void DataTest_JP_Bond_Derived_JPXZ_Verify()
        {
            const string ric = "0#JPXZ=R";
            RTC.VerifyRicFid(ManglePrefix + ric, 800, "JPYZ=", RTC.Sit);
            RTC.VerifyRicFid(ManglePrefix + ric, 801, "ZERO/1", RTC.Sit);
            RTC.VerifyRicFid(ManglePrefix + ric, 802, "JPYZ=", RTC.Sit);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [800,801,802,803,804,805,806,807,808,809,810,811,812,813,814]);
            RTC.VerifyRicFid(ManglePrefix + ric, 6480, ".[SPSEVAIVAH08-P4", RTC.Sit);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on JPGOV1MZ=R.")]
        public void DataTest_JP_Bond_Derived_JPGOV1MZ_Verify()
        {
            const string ric = "JPGOV1MZ=R";
            RTC.CompareRicFids(ric, ManglePrefix + ric, [1028,68,1051]);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [275], CompareNumber, 0.0000001);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [393], CompareNumber, 0.00001);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on JPZRC.")]
        public void DataTest_JP_Bond_Derived_JPZRC_Verify()
        {
            const string ric = "JPZRC";
            RTC.VerifyRicFid(ManglePrefix + ric, 315, "JPZRC          JP ZERO CURVE", RTC.Sit);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [315]);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [316,317,336,337], CompareSecondNumber, 0.0001);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on 1#ZEROSRC_P9.")]
        public void DataTest_JP_SWAP_Derived_ZeroSrcP9_Verify()
        {
            const string ric = "1#ZEROSRC_P9";
            RTC.VerifyRicFid(ManglePrefix + ric, 807, "ZJPYESRCEF1", RTC.Sit);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [800,801,802,803,804,805,806,807,808,809,810,811,812,813,814]);
            RTC.VerifyRicFid(ManglePrefix + ric, 6480, ".[SPSEVAIVAH08-P9", RTC.Sit);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on 0#JPY1FRAZ=R.")]
        public void DataTest_JP_SWAP_Derived_JPY1FRAZ_Verify()
        {
            const string ric = "0#JPY1FRAZ=R";
            RTC.VerifyRicFid(ManglePrefix + ric, 800, "JPYZ=", RTC.Sit);
            RTC.VerifyRicFid(ManglePrefix + ric, 801, "ZERO/1", RTC.Sit);
            RTC.VerifyRicFid(ManglePrefix + ric, 802, "JPYZ=", RTC.Sit);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [800,801,802,803,804,805,806,807,808,809,810,811,812,813,814]);
            RTC.VerifyRicFid(ManglePrefix + ric, 6480, ".[SPSEVAIVAH08-P9", RTC.Sit);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on JPY1FRAONZ=R.")]
        public void DataTest_JP_SWAP_Derived_JPY1FRAONZ_Verify()
        {
            const string ric = "JPY1FRAONZ=R";
            RTC.CompareRicFids(ric, ManglePrefix + ric, [1028,68,1051]);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [275], CompareNumber, 0.0000001);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [393], CompareNumber, 0.00001);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on JPY1FRA00Z=R.")]
        public void DataTest_JP_SWAP_Derived_JPY1FRA00Z_Verify()
        {
            const string ric = "JPY1FRA00Z=R";
            RTC.CompareRicFids(ric, ManglePrefix + ric, [1028,68,1051]);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [275], CompareNumber, 0.0000001);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [393], CompareNumber, 0.00001);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [967]);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Ignore]
        [Description("Verifies the expected SIT value for FIDs on 0#JPY1FRASOURCE.")]
        public void DataTest_JP_SWAP_Derived_JPY1FRASOURCE_Verify()
        {
            const string ric = "0#JPY1FRASOURCE";
            RTC.VerifyRicFid(ManglePrefix + ric, 800, "0#JPY1FRAZ=R", RTC.Sit);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [800,801,802,803,804,805,806,807,808,809,810,811,812,813,814]);
            RTC.VerifyRicFid(ManglePrefix + ric, 6480, ".[SPSEVAIVAH08-P9", RTC.Sit);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on JPY1FRA01I=R.")]
        public void DataTest_JP_SWAP_Derived_JPY1FRA01I_Verify()
        {
            const string ric = "JPY1FRA01I=R";
            RTC.CompareRicFids(ric, ManglePrefix + ric, [68]);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [356], CompareNumber, 0.001);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [393], CompareNumber, 0.001);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [800,803,995,996,1000,1001,1028,1051,4402]);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on 3#ZEROSRC_P10.")]
        public void DataTest_JP_STUB_Derived_3ZEROSRC_P10_Verify()
        {
            const string ric = "3#ZEROSRC_P10";
            RTC.VerifyRicFid(ManglePrefix + ric, 801, "ZAUDESRCEF1", RTC.Sit);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [800,801,802,803,804,805,806,807,808,809,810,811,812,813,814]);
            RTC.VerifyRicFid(ManglePrefix + ric, 6480, ".[SPSEVAIVAH08-P10", RTC.Sit);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on USDEDSTUB=R.")]
        public void DataTest_JP_STUB_Derived_USDEDSTUB_Verify()
        {
            const string ric = "USDEDSTUB=R";
            RTC.CompareRicFids(ric, ManglePrefix + ric, [1028,68,1051]);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [393], CompareNumber, 0.0000001);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on CADBAXSTUB=R.")]
        public void DataTest_JP_STUB_Derived_CADBAXSTUB_Verify()
        {
            const string ric = "CADBAXSTUB=R";
            RTC.CompareRicFids(ric, ManglePrefix + ric, [1028,68,1051]);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [393], CompareNumber, 0.0000001);
        }


    }
}
