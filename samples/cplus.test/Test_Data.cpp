#include "CppUnitTest.h"
#include "RTC.h"

#include <exception>
#include <string>

using namespace Microsoft::VisualStudio::CppUnitTestFramework;

namespace cplustest
{
    TEST_CLASS(Test_Data)
    {
    public:
        BEGIN_TEST_METHOD_ATTRIBUTE(DataTest_Compare_Prod_SIT_Values_CCC_Sample_RICs)
            TEST_OWNER(L"Bailin")
            TEST_PRIORITY(1)
            TEST_DESCRIPTION(L"Compares FIDs 393 and 875 for a sample CCC RIC between SIT and production.")
        END_TEST_METHOD_ATTRIBUTE()
        TEST_METHOD(DataTest_Compare_Prod_SIT_Values_CCC_Sample_RICs)
        {
            try
            {
                RTC::CompareRicFids("B20YCD=R", { 393, 875 });
                RTC::CompareRicFids("AREI7YCD=R", { 393, 875 });
                RTC::CompareRicFids("IGWTEL5YCD=R", { 393, 875 });
                RTC::CompareRicFids("IGWTEL5YCD=R", { 393, 875 });
                RTC::CompareRicFids("ABAN5YCD=R", { 393, 875 });
                RTC::CompareRicFids("BBBBAN20YCD=R", { 393, 875 });
            }
            catch (const std::exception& error)
            {
                const std::string message(error.what());
                Assert::Fail(std::wstring(message.begin(), message.end()).c_str());
            }
        }

        BEGIN_TEST_METHOD_ATTRIBUTE(DataTest_Verify_SIT_Value_CCC_Sample_RIC)
            TEST_OWNER(L"Bailin")
            TEST_PRIORITY(1)
            TEST_DESCRIPTION(L"Verifies FID 875 for sample CCC RICs in the SIT feed.")
        END_TEST_METHOD_ATTRIBUTE()
        TEST_METHOD(DataTest_Verify_SIT_Value_CCC_Sample_RIC)
        {
            try
            {
                const std::string expectedDate = RTC::PreviousWorkingDayDate();
                const std::string rics[] = { "B20YCD=R", "AREI7YCD=R", "IGWTEL5YCD=R", "IGWTEL5YCD=R", "ABAN5YCD=R", "BBBBAN20YCD=R" };
                for (const std::string& ric : rics)
                {
                    RTC::VerifyRicFid(ric, 875, expectedDate, RTC::Sit);
                }
            }
            catch (const std::exception& error)
            {
                const std::string message(error.what());
                Assert::Fail(std::wstring(message.begin(), message.end()).c_str());
            }
        }

        BEGIN_TEST_METHOD_ATTRIBUTE(DataTest_Verify_Sample_RICs1)
            TEST_OWNER(L"Bailin")
            TEST_PRIORITY(1)
            TEST_DESCRIPTION(L"Verifies sample FID 800 values from the SIT feed.")
        END_TEST_METHOD_ATTRIBUTE()
        TEST_METHOD(DataTest_Verify_Sample_RICs1)
        {
            try
            {
                RTC::VerifyRicFid("0#EURBONDS", 800, "0#EURSECBONDS", RTC::Prod, "SYC");
            }
            catch (const std::exception& error)
            {
                const std::string message(error.what());
                Assert::Fail(std::wstring(message.begin(), message.end()).c_str());
            }
        }

        BEGIN_TEST_METHOD_ATTRIBUTE(DataTest_Verify_Sample_RICs2)
            TEST_OWNER(L"Bailin")
            TEST_PRIORITY(1)
            TEST_DESCRIPTION(L"Verifies sample FID 800 values from the SIT feed.")
        END_TEST_METHOD_ATTRIBUTE()
        TEST_METHOD(DataTest_Verify_Sample_RICs2)
        {
            try
            {
                RTC::VerifyRicFid("0#EURMESBONDS", 800, "0#BBVAEURM1", RTC::Prod, "SYC");
            }
            catch (const std::exception& error)
            {
                const std::string message(error.what());
                Assert::Fail(std::wstring(message.begin(), message.end()).c_str());
            }
        }
    };
}