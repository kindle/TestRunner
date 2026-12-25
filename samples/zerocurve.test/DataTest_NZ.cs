namespace zerocurve
{
    /// <summary>
    /// https://lseg-prod.atlassian.net/wiki/spaces/EH/pages/352213774/20260429+p2+5+10
    /// </summary>
    [TestClass]
    public sealed class Data_Test_NZ : DataTest
    {
        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on 0#ZEROSRC_P2.")]
        public void Data_Test_NZ_Bond_Derived_ZeroSrcP2_Verify()
        {
            const string ric = "0#ZEROSRC_P2";
            RTC.VerifyRicFid(ManglePrefix + ric, 800, "ZNZDESRCE", RTC.Sit);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [800,801,802,803,804,805,806,807,808,809,810,811,812,813,814]);
            RTC.VerifyRicFid(ManglePrefix + ric, 6480, ".[SPSEVAIVAH08-P2", RTC.Sit);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on ZNZDESRCE.")]
        public void Data_Test_NZ_Bond_Derived_ZNZDESRCE_Verify()
        {
            const string ric = "ZNZDESRCE";
            RTC.VerifyRicFid(ric, 800, "ZNZDEB", RTC.Sit);
            RTC.VerifyRicFid(ric, 801, "ZNZDEB1", RTC.Sit);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on 0#NZXSOURCE.")]
        public void Data_Test_NZ_Bond_Derived_NZXSOURCE_Verify()
        {
            const string ric = "0#NZXSOURCE";
            RTC.VerifyRicFid(ManglePrefix + ric, 800, "0#NZXZ=R", RTC.Sit);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [800,801,802,803,804,805,806,807,808,809,810,811,812,813,814]);
            RTC.VerifyRicFid(ManglePrefix + ric, 6480, ".[SPSEVAIVAH08-P2", RTC.Sit);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on 0#NZXZ=R.")]
        public void Data_Test_NZ_Bond_Derived_NZXZ_Verify()
        {
            const string ric = "0#NZXZ=R";
            RTC.CompareRicFids(ric, ManglePrefix + ric, [800,801,802,803,804,805,806,807,808,809,810,811,812,813,814]);
            RTC.VerifyRicFid(ManglePrefix + ric, 6480, ".[SPSEVAIVAH08-P2", RTC.Sit);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on NZGOV1MZ=R.")]
        public void Data_Test_NZ_Bond_Derived_NZGOV1MZ_Verify()
        {
            const string ric = "NZGOV1MZ=R";
            RTC.CompareRicFids(ric, ManglePrefix + ric, [1028,68,1051]);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [275], CompareNumber, 0.000001);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [393], CompareNumber, 0.0001);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on NZZRC.")]
        public void Data_Test_NZ_Bond_Derived_NZZRC_Verify()
        {
            const string ric = "NZZRC";
            RTC.CompareRicFids(ric, ManglePrefix + ric, [315]);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [316,317], CompareSecondNumber, 0.0001);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on 0#ZEROSRC_P5.")]
        public void Data_Test_NZ_SWAP_Derived_ZeroSrcP5_Verify()
        {
            const string ric = "0#ZEROSRC_P5";
            RTC.VerifyRicFid(ManglePrefix + ric, 813, "ZRUBESRCE2", RTC.Sit);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [800,801,802,803,804,805,806,807,808,809,810,811,812,813,814]);
            RTC.VerifyRicFid(ManglePrefix + ric, 6480, ".[SPSEVAIVAH08-P5", RTC.Sit);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on ZRUBESRCE2.")]
        public void Data_Test_NZ_SWAP_Derived_ZRUBESRCE2_Verify()
        {
            const string ric = "ZRUBESRCE2";
            RTC.VerifyRicFid(ric, 800, "ZRUBHC", RTC.Sit);
            RTC.VerifyRicFid(ric, 801, "ZRUBHC1", RTC.Sit);
            RTC.VerifyRicFid(ric, 802, "ZRUBHC2", RTC.Sit);
            RTC.VerifyRicFid(ric, 803, "ZRUBHC3", RTC.Sit);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on 0#RUBUSDCCSZ=R.")]
        public void Data_Test_NZ_SWAP_Derived_RUBUSDCCSZ_Verify()
        {
            const string ric = "0#RUBUSDCCSZ=R";
            RTC.CompareRicFids(ric, ManglePrefix + ric, [800,801,802,803,804,805,806,807,808,809,810,811,812,813,814]);
            RTC.VerifyRicFid(ManglePrefix + ric, 6480, ".[SPSEVAIVAH08-P5", RTC.Sit);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on RUBUSDCCSONZ=R.")]
        public void Data_Test_NZ_SWAP_Derived_RUBUSDCCSONZ_Verify()
        {
            const string ric = "RUBUSDCCSONZ=R";
            RTC.CompareRicFids(ric, ManglePrefix + ric, [1028,68,1051]);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [275], CompareNumber, 0.000001);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [393], CompareNumber, 0.0001);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on RUBUSDCCS00Z=R.")]
        public void Data_Test_NZ_SWAP_Derived_RUBUSDCCS00Z_Verify()
        {
            const string ric = "RUBUSDCCS00Z=R";
            RTC.CompareRicFids(ric, ManglePrefix + ric, [1028,68,1051]);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [275], CompareNumber, 0.0000001);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [393], CompareNumber, 0.00001);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [967]);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on 0#RUBUSDCCSSOURCE.")]
        public void Data_Test_NZ_SWAP_Derived_RUBUSDCCSSOURCE_Verify()
        {
            const string ric = "0#RUBUSDCCSSOURCE";
            RTC.VerifyRicFid(ManglePrefix + ric, 800, "0#RUBUSDCCSZ=R", RTC.Sit);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [800,801,802,803,804,805,806,807,808,809,810,811,812,813,814]);
            RTC.VerifyRicFid(ManglePrefix + ric, 6480, ".[SPSEVAIVAH08-P5", RTC.Sit);
        }

        [TestMethod]
        [Owner("Bailin")]
        [Priority(0)]
        [Description("Verifies the expected SIT value for FIDs on RUBUSDCCS01I=R.")]
        public void Data_Test_NZ_SWAP_Derived_RUBUSDCCS01I_Verify()
        {
            const string ric = "RUBUSDCCS01I=R";
            RTC.CompareRicFids(ric, ManglePrefix + ric, [68]);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [356], CompareNumber, 0.001);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [393], CompareNumber, 0.001);
            RTC.CompareRicFids(ric, ManglePrefix + ric, [800,803,995,996,1000,1001,1028,1051,4402]);
        }
    }
}