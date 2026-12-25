namespace zerocurve
{
    /// <summary>
    /// https://lseg-prod.atlassian.net/wiki/spaces/EH/pages/352213247/20260428+p3+6+10
    /// </summary>
    [TestClass]
    public sealed class DataTest_GB : DataTest
    {
        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on 1#ZEROSRC_P3.")]
        public void DataTest_GB_Bond_Derived_ZeroSrcP3_Verify()
        {
            const string ric = "1#ZEROSRC_P3";
            RTC.VerifyRicFid(ManglePrefix + ric, 801, "ZGBPESRCE", RTC.Sit);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [800,801,802,803,804,805,806,807,808,809,810,811,812,813,814]);
            RTC.VerifyRicFid(ManglePrefix + ric, 6480, ".[SPSEVAIVAH08-P3", RTC.Sit);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on ZGBPESRCE.")]
        public void DataTest_GB_Bond_Derived_ZGBPESRCE_Verify()
        {
            const string ric = "ZGBPESRCE";
            RTC.VerifyRicFid(ric, 800, "ZGBPEB", RTC.Sit);
            RTC.VerifyRicFid(ric, 801, "ZGBPEB1", RTC.Sit);
            RTC.VerifyRicFid(ric, 802, "ZGBPEB2", RTC.Sit);
            RTC.VerifyRicFid(ric, 803, "ZGBPEB3", RTC.Sit);
            RTC.VerifyRicFid(ric, 804, "ZGBPEB4", RTC.Sit);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on 0#GBXSOURCE.")]
        public void DataTest_GB_Bond_Derived_GBXSOURCE_Verify()
        {
            const string ric = "0#GBXSOURCE";
            RTC.VerifyRicFid(ManglePrefix + ric, 800, "0#GBXZ=R", RTC.Sit);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [800,801,802,803,804,805,806,807,808,809,810,811,812,813,814]);
            RTC.VerifyRicFid(ManglePrefix + ric, 6480, ".[SPSEVAIVAH08-P3", RTC.Sit);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on 0#GBXZ=R.")]
        public void DataTest_GB_Bond_Derived_GBXZ_Verify()
        {
            const string ric = "0#GBXZ=R";
            RTC.CompareRicFids(ric, ManglePrefix + ric, [800,801,802,803,804,805,806,807,808,809,810,811,812,813,814]);
            RTC.VerifyRicFid(ManglePrefix + ric, 6480, ".[SPSEVAIVAH08-P3", RTC.Sit);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on GBGOV1MZ=R.")]
        public void DataTest_GB_Bond_Derived_GBGOV1MZ_Verify()
        {
            const string ric = "GBGOV1MZ=R";
            RTC.CompareRicFids(ric, ManglePrefix + ric, [1028,68,1051]);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [275], CompareNumber, 0.000001);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [393], CompareNumber, 0.001);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on GBZRC.")]
        public void DataTest_GB_Bond_Derived_GBZRC_Verify()
        {
            const string ric = "GBZRC";
            RTC.CompareRicFids(ric, ManglePrefix + ric, [315]);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [316,317,330,331], CompareSecondNumber, 0.0001);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on 0#EUR3FRAZ=R.")]
        public void DataTest_GB_SWAP_Derived_EUR3FRAZ_Verify()
        {
            const string ric = "0#EUR3FRAZ=R";
            RTC.VerifyRicFid(ManglePrefix + ric, 800, "EURZ=", RTC.Sit);
            RTC.VerifyRicFid(ManglePrefix + ric, 801, "ZERO/1", RTC.Sit);
            RTC.VerifyRicFid(ManglePrefix + ric, 802, "EURZ=", RTC.Sit);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [800,801,802,803,804,805,806,807,808,809,810,811,812,813,814]);
            RTC.VerifyRicFid(ManglePrefix + ric, 6480, ".[SPSEVAIVAH08-P6", RTC.Sit);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on EUR1FRAONZ=R.")]
        public void DataTest_GB_SWAP_Derived_EUR1FRAONZ_Verify()
        {
            const string ric = "EUR1FRAONZ=R";
            RTC.CompareRicFids(ric, ManglePrefix + ric, [1028,68,1051]);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [275], CompareNumber, 0.000001);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [393], CompareNumber, 0.0001);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on EUR3FRA00Z=R.")]
        public void DataTest_GB_SWAP_Derived_EUR3FRA00Z_Verify()
        {
            const string ric = "EUR3FRA00Z=R";
            RTC.CompareRicFids(ric, ManglePrefix + ric, [1028,68,1051]);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [275], CompareNumber, 0.0000001);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [393], CompareNumber, 0.00001);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [967]);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        //[Ignore]
        [Description("Verifies the expected SIT value for FIDs on 0#EUR3FRASOURCE.")]
        public void DataTest_GB_SWAP_Derived_EUR3FRASOURCE_Verify()
        {
            const string ric = "0#EUR3FRASOURCE";
            RTC.VerifyRicFid(ManglePrefix + ric, 800, "0#EUR3FRAZ=R", RTC.Sit);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [800,801,802,803,804,805,806,807,808,809,810,811,812,813,814]);
            RTC.VerifyRicFid(ManglePrefix + ric, 6480, ".[SPSEVAIVAH08-P6", RTC.Sit);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on EUR3FRA01I=R.")]
        public void DataTest_GB_SWAP_Derived_EUR3FRA01I_Verify()
        {
            const string ric = "EUR3FRA01I=R";
            RTC.CompareRicFids(ric, ManglePrefix + ric, [68]);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [356], CompareNumber, 0.001);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [393], CompareNumber, 0.001);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [800,803,995,996,1000,1001,1028,1051,4402]);
        }
    }
}