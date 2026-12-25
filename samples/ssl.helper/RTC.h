#pragma once

#include "RTCExports.h"

#include <initializer_list>
#include <string>
#include <vector>

namespace RTC
{
    inline constexpr char Sit[] = "EMEA_SIT_ERT_BON_AD";
    inline constexpr char Prod[] = "EMEA_EAAS_ERT_BON_AD";

    SSL_HELPER_API void CompareRicFids(const std::string& ric, std::initializer_list<int> fids, RtcCompareCallback comparefun = nullptr, double tolerance = 0);
    SSL_HELPER_API void CompareRicFids(const std::string& ric, const std::vector<int>& fids, RtcCompareCallback comparefun = nullptr, double tolerance = 0);
    SSL_HELPER_API void CompareRicFids(const std::string& prodRic, const std::string& sitRic, std::initializer_list<int> fids, RtcCompareCallback comparefun = nullptr, double tolerance = 0);
    SSL_HELPER_API void CompareRicFids(const std::string& prodRic, const std::string& sitRic, const std::vector<int>& fids, RtcCompareCallback comparefun = nullptr, double tolerance = 0);
    SSL_HELPER_API void VerifyRicFid(const std::string& ric, int fid, const std::string& expectedValue, const std::string& feed = Sit);
    SSL_HELPER_API void ReadRics(const std::string& feed, const std::vector<std::string>& rics, const std::vector<int>& fids, RtcRecordCallback callback, RtcProgressCallback progress = nullptr);
    SSL_HELPER_API std::string PreviousWorkingDayDate();
}
