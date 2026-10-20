#pragma once

#include <initializer_list>
#include <string>

namespace RTC
{
    inline constexpr char Sit[] = "EMEA_SIT_ERT";
    inline constexpr char Prod[] = "EMEA_EAAS_ERT_BON_AD";

    void CompareRicFids(const std::string& ric, std::initializer_list<int> fids);
    void VerifyRicFid(const std::string& ric, int fid, const std::string& expectedValue, const std::string& feed = Sit, const std::string& clientSuffix = "CCC");
    std::string PreviousWorkingDayDate();
}
