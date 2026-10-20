#include <string>
#include "CppUnitTest.h"

using namespace Microsoft::VisualStudio::CppUnitTestFramework;

namespace cplustest
{
    TEST_CLASS(Test_Functional)
    {
    public:
        BEGIN_TEST_METHOD_ATTRIBUTE(Addition_ReturnsSum)
            TEST_OWNER(L"Bailin")
            TEST_PRIORITY(0)
            TEST_DESCRIPTION(L"Tests that integer addition returns the expected sum.")
        END_TEST_METHOD_ATTRIBUTE()
        TEST_METHOD(Addition_ReturnsSum)
        {
            Assert::AreEqual(4, 2 + 2);
        }

        BEGIN_TEST_METHOD_ATTRIBUTE(StringComparison_ReturnsEqual)
            TEST_OWNER(L"Bailin")
            TEST_PRIORITY(1)
            TEST_DESCRIPTION(L"Tests that string comparison returns equal.")
        END_TEST_METHOD_ATTRIBUTE()
        TEST_METHOD(StringComparison_ReturnsEqual)
        {
            Assert::AreEqual(std::wstring(L"zerocurve"), std::wstring(L"zero") + L"curve");
        }

        BEGIN_TEST_METHOD_ATTRIBUTE(IntentionalFailure_ReturnsFailure)
            TEST_OWNER(L"Bailin")
            TEST_PRIORITY(2)
            TEST_DESCRIPTION(L"Tests an intentional failure scenario.")
        END_TEST_METHOD_ATTRIBUTE()
        TEST_METHOD(IntentionalFailure_ReturnsFailure)
        {
            Assert::AreEqual(5, 2 + 2);
        }
    };
}
