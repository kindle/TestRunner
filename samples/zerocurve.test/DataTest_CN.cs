namespace zerocurve
{
    /// <summary>
    /// https://lseg-prod.atlassian.net/wiki/spaces/EH/pages/352213776/20260506+p1+8+10
    /// </summary>
    [TestClass]
    public sealed class DataTest_CN : DataTest
    {
        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on 0#ZEROSRC_P1.")]
        public void DataTest_CN_Bond_Derived_ZeroSrcP1_Verify()
        {
            const string ric = "0#ZEROSRC_P1";
            RTC.VerifyRicFid(ManglePrefix + ric, 800, "ZCNHESRCE4", RTC.Sit);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [800,801,802,803,804,805,806,807,808,809,810,811,812,813,814]);
            RTC.VerifyRicFid(ManglePrefix + ric, 6480, ".[SPSEVAIVAH08-P1", RTC.Sit);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on ZCNHESRCE4.")]
        public void DataTest_CN_Bond_Derived_ZCNHESRCE4_Verify()
        {
            const string ric = "ZCNHESRCE4";
            RTC.VerifyRicFid(ric, 800, "ZCNHEA1", RTC.Sit);
            RTC.VerifyRicFid(ric, 801, "ZCNHEA2", RTC.Sit);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on 0#CNXSOURCE.")]
        public void DataTest_CN_Bond_Derived_CNXSOURCE_Verify()
        {
            const string ric = "0#CNXSOURCE";
            RTC.VerifyRicFid(ManglePrefix + ric, 800, "0#CNXZ=R", RTC.Sit);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [800,801,802,803,804,805,806,807,808,809,810,811,812,813,814]);
            RTC.VerifyRicFid(ManglePrefix + ric, 6480, ".[SPSEVAIVAH08-P2", RTC.Sit);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on 0#CNXZ=R.")]
        public void DataTest_CN_Bond_Derived_CNXZ_Verify()
        {
            const string ric = "0#CNXZ=R";
            RTC.CompareRicFids(ric, ManglePrefix + ric, [800,801,802,803,804,805,806,807,808,809,810,811,812,813,814]);
            RTC.VerifyRicFid(ManglePrefix + ric, 6480, ".[SPSEVAIVAH08-P2", RTC.Sit);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on CNGOV1MZ=R.")]
        public void DataTest_CN_Bond_Derived_CNGOV1MZ_Verify()
        {
            const string ric = "CNGOV1MZ=R";
            RTC.CompareRicFids(ric, ManglePrefix + ric, [1028,68,1051]);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [275], CompareNumber, 0.000001);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [393], CompareNumber, 0.0001);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on CNZRC.")]
        public void DataTest_CN_Bond_Derived_CNZRC_Verify()
        {
            const string ric = "CNZRC";
            RTC.CompareRicFids(ric, ManglePrefix + ric, [315]);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [316,317], CompareSecondNumber, 0.0001);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on 2#ZEROSRC_P8.")]
        public void DataTest_CN_SWAP_Derived_ZeroSrcP8_Verify()
        {
            const string ric = "2#ZEROSRC_P8";
            RTC.VerifyRicFid(ManglePrefix + ric, 800, "ZTHBESRCE1", RTC.Sit);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [800,801,802,803,804,805,806,807,808,809,810,811,812,813,814]);
            RTC.VerifyRicFid(ManglePrefix + ric, 6480, ".[SPSEVAIVAH08-P8", RTC.Sit);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on 0#THBSBSTZ=R.")]
        public void DataTest_CN_SWAP_Derived_THBSBSTZ_Verify()
        {
            const string ric = "0#THBSBSTZ=R";
            RTC.CompareRicFids(ric, ManglePrefix + ric, [800,801,802,803,804,805,806,807,808,809,810,811,812,813,814]);
            RTC.VerifyRicFid(ManglePrefix + ric, 6480, ".[SPSEVAIVAH08-P8", RTC.Sit);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on THBSBSTONZ=R.")]
        public void DataTest_CN_SWAP_Derived_THBSBSTONZ_Verify()
        {
            const string ric = "THBSBSTONZ=R";
            RTC.CompareRicFids(ric, ManglePrefix + ric, [1028,68,1051]);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [275], CompareNumber, 0.000001);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [393], CompareNumber, 0.0001);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on THBSBST00Z=R.")]
        public void DataTest_CN_SWAP_Derived_THBSBST00Z_Verify()
        {
            const string ric = "THBSBST00Z=R";
            RTC.CompareRicFids(ric, ManglePrefix + ric, [1028,68,1051]);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [275], CompareNumber, 0.0000001);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [393], CompareNumber, 0.00001);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [967]);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on 0#THBSBSTSOURCE.")]
        public void DataTest_CN_SWAP_Derived_THBSBSTSOURCE_Verify()
        {
            const string ric = "0#THBSBSTSOURCE";
            RTC.VerifyRicFid(ManglePrefix + ric, 800, "0#THBSBSTZ=R", RTC.Sit);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [800,801,802,803,804,805,806,807,808,809,810,811,812,813,814]);
            RTC.VerifyRicFid(ManglePrefix + ric, 6480, ".[SPSEVAIVAH08-P8", RTC.Sit);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on THBSBST01I=R.")]
        public void DataTest_CN_SWAP_Derived_THBSBST01I_Verify()
        {
            const string ric = "THBSBST01I=R";
            RTC.CompareRicFids(ric, ManglePrefix + ric, [68]);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [356], CompareNumber, 0.001);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [393], CompareNumber, 0.001);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [800,803,995,996,1000,1001,1028,1051,4402]);
        }
    }
}