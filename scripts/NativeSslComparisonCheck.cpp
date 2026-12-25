#define SSL_HELPER_EXPORTS
#include "../samples/cplus.test/RTC.cpp"

#include <cmath>
#include <iostream>
#include <locale>

namespace
{
    struct Call
    {
        std::string prod;
        std::string sit;
        double tolerance;
    };

    std::vector<Call> calls;
    int callbackResult = 1;
    int passed = 0;

    int __cdecl Compare(const char* prod, const char* sit, double tolerance)
    {
        calls.push_back({ prod, sit, tolerance });
        return callbackResult;
    }

    int __cdecl CompareSecondNumber(const char* prod, const char* sit, double tolerance)
    {
        calls.push_back({ prod, sit, tolerance });
        std::istringstream production(prod), staging(sit);
        production.imbue(std::locale::classic());
        staging.imbue(std::locale::classic());
        std::string ignored;
        double prodNumber = 0, sitNumber = 0;
        return production >> ignored >> prodNumber && staging >> ignored >> sitNumber
            && std::abs(prodNumber - sitNumber) <= tolerance ? 1 : 0;
    }

    void Check(bool condition, const char* name)
    {
        if (!condition)
        {
            throw std::runtime_error(name);
        }
        ++passed;
        std::cout << "PASS: " << name << '\n';
    }

    void CheckComparison(const char* name, const std::string& prod, const std::string& sit,
        bool equal, RtcCompareCallback callback = nullptr, double tolerance = 0)
    {
        calls.clear();
        const std::string expected = equal ? "RIC differs. "
            : "RIC differs. FID 315: SIT=" + sit + "; production=" + prod;
        const std::string actual = FormatDifferences("RIC", { 315 },
            { { 315, sit } }, { { 315, prod } }, callback, tolerance);
        const bool callbackCorrect = callback == nullptr ? calls.empty()
            : calls.size() == 1 && calls[0].prod == prod && calls[0].sit == sit
                && calls[0].tolerance == tolerance;
        Check(actual == expected && callbackCorrect, name);
    }
}

int main(int argc, char** argv)
{
    try
    {
        if (argc == 4)
        {
            Check(GetAdsSetting("ADSIP", "legacy-host") == argv[1], "configured ADS host");
            Check(GetAdsSetting("SITFEED", "legacy-sit") == argv[2], "configured SIT feed");
            Check(GetAdsSetting("PRODFEED", "legacy-prod") == argv[3], "configured production feed");
            bool missingRejected = false;
            try
            {
                GetAdsSetting("MISSING", "legacy-value");
            }
            catch (const std::runtime_error& error)
            {
                missingRejected = std::string(error.what()).find("Missing ADS setting MISSING") != std::string::npos;
            }
            Check(missingRejected, "missing ADS setting rejected");
        }
        CheckComparison("default exact equal", "60711 0.037713", "60711 0.037713", true);
        CheckComparison("default exact different", "60711 0.037713", "60711 0.035179", false);
        CheckComparison("default identical whitespace", " \tvalue ", " \tvalue ", true);
        CheckComparison("default leading whitespace differs", "value", " value", false);
        CheckComparison("default trailing whitespace differs", "value", "value ", false);
        CheckComparison("default internal whitespace differs", "60711 1", "60711\t1", false);

        callbackResult = 1;
        CheckComparison("callback 1 overrides mismatch; prod first, SIT second, tolerance forwarded",
            "production", "staging", true, Compare, 0.125);
        callbackResult = 0;
        CheckComparison("callback 0 reports mismatch", "production", "staging", false, Compare, 0.25);
        CheckComparison("callback invoked even for identical values", "same", "same", false, Compare, 0.5);

        for (int invalid : { -1, 2 })
        {
            callbackResult = invalid;
            calls.clear();
            bool aborted = false;
            try
            {
                FormatDifferences("RIC", { 315, 316 },
                    { { 315, "same" }, { 316, "later SIT" } },
                    { { 315, "same" }, { 316, "later production" } }, Compare, 0.125);
            }
            catch (const std::runtime_error& error)
            {
                aborted = std::string(error.what()) == "FID comparison callback failed.";
            }
            Check(aborted && calls.size() == 1,
                invalid == -1 ? "callback -1 aborts before next FID" : "callback 2 also rejected");
        }

        // Binary fractions keep inclusive boundary assertions free of decimal rounding.
        CheckComparison("numeric positive delta within tolerance", "60711 1", "99999 0.9375", true, CompareSecondNumber, 0.125);
        CheckComparison("numeric negative delta within tolerance", "60711 1", "99999 1.0625", true, CompareSecondNumber, 0.125);
        CheckComparison("numeric positive inclusive boundary", "60711 1", "60711 0.875", true, CompareSecondNumber, 0.125);
        CheckComparison("numeric negative inclusive boundary", "60711 1", "60711 1.125", true, CompareSecondNumber, 0.125);
        CheckComparison("numeric positive outside tolerance", "60711 1", "60711 0.75", false, CompareSecondNumber, 0.125);
        CheckComparison("numeric negative outside tolerance", "60711 1", "60711 1.25", false, CompareSecondNumber, 0.125);
        CheckComparison("numeric identical with zero tolerance", "60711 1", "60711 1", true, CompareSecondNumber);
        CheckComparison("numeric whitespace and first token ignored", "60711\t1", "99999   1", true, CompareSecondNumber);
        CheckComparison("reported 60711 rate mismatch", "60711 0.037713", "60711 0.035179", false, CompareSecondNumber, 0.0001);

        std::cout << "All " << passed << " offline native comparison checks passed (no ADS).\n";
        return 0;
    }
    catch (const std::exception& error)
    {
        std::cerr << "FAIL after " << passed << " checks: " << error.what() << '\n';
        return 1;
    }
}