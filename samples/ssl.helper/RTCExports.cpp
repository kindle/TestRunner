#include "RTC.h"

#include <cstring>
#include <exception>

int __cdecl RtcCompareRicFids(const char* ric, const int* fids,
    int fidCount, char* errorBuffer, int errorBufferSize)
{
    return RtcCompareRicFidsBetweenRics(ric, ric, fids, fidCount, errorBuffer, errorBufferSize);
}

int __cdecl RtcCompareRicFidsBetweenRics(const char* prodRic, const char* sitRic,
    const int* fids, int fidCount, char* errorBuffer, int errorBufferSize)
{
    return RtcCompareRicFidsBetweenRicsWithComparer(prodRic, sitRic, fids, fidCount, nullptr, 0,
        errorBuffer, errorBufferSize);
}

int __cdecl RtcCompareRicFidsWithComparer(const char* ric, const int* fids,
    int fidCount, RtcCompareCallback comparefun, double tolerance, char* errorBuffer, int errorBufferSize)
{
    return RtcCompareRicFidsBetweenRicsWithComparer(ric, ric, fids, fidCount, comparefun, tolerance,
        errorBuffer, errorBufferSize);
}

int __cdecl RtcCompareRicFidsBetweenRicsWithComparer(const char* prodRic, const char* sitRic,
    const int* fids, int fidCount, RtcCompareCallback comparefun, double tolerance,
    char* errorBuffer, int errorBufferSize)
{
    if (errorBuffer == nullptr || errorBufferSize <= 0)
    {
        return 1;
    }
    errorBuffer[0] = '\0';

    try
    {
        if (prodRic == nullptr || sitRic == nullptr || fids == nullptr)
        {
            strncpy_s(errorBuffer, errorBufferSize, "RTC arguments must not be null.", _TRUNCATE);
            return 1;
        }
        if (fidCount <= 0)
        {
            strncpy_s(errorBuffer, errorBufferSize, "At least one FID must be specified.", _TRUNCATE);
            return 1;
        }

        RTC::CompareRicFids(prodRic, sitRic, std::vector<int>(fids, fids + fidCount), comparefun, tolerance);
        return 0;
    }
    catch (const std::exception& error)
    {
        strncpy_s(errorBuffer, errorBufferSize, error.what(), _TRUNCATE);
    }
    catch (...)
    {
        strncpy_s(errorBuffer, errorBufferSize, "Unknown native RTC error.", _TRUNCATE);
    }
    return 1;
}

int __cdecl RtcReadRics(const char* feed, const char* const* rics, int ricCount,
    const int* fids, int fidCount, RtcRecordCallback callback, RtcProgressCallback progress,
    char* errorBuffer, int errorBufferSize)
{
    if (errorBuffer == nullptr || errorBufferSize <= 0)
    {
        return 1;
    }
    errorBuffer[0] = '\0';

    try
    {
        if (feed == nullptr || rics == nullptr || fids == nullptr || callback == nullptr)
        {
            strncpy_s(errorBuffer, errorBufferSize, "RTC arguments must not be null.", _TRUNCATE);
            return 1;
        }
        if (ricCount <= 0 || fidCount <= 0)
        {
            strncpy_s(errorBuffer, errorBufferSize, "At least one RIC and one FID must be specified.", _TRUNCATE);
            return 1;
        }

        std::vector<std::string> ricList;
        for (int i = 0; i < ricCount; ++i)
        {
            if (rics[i] == nullptr)
            {
                strncpy_s(errorBuffer, errorBufferSize, "RTC arguments must not be null.", _TRUNCATE);
                return 1;
            }
            ricList.emplace_back(rics[i]);
        }

        RTC::ReadRics(feed, ricList, std::vector<int>(fids, fids + fidCount), callback, progress);
        return 0;
    }
    catch (const std::exception& error)
    {
        strncpy_s(errorBuffer, errorBufferSize, error.what(), _TRUNCATE);
    }
    catch (...)
    {
        strncpy_s(errorBuffer, errorBufferSize, "Unknown native RTC error.", _TRUNCATE);
    }
    return 1;
}

int __cdecl RtcVerifyRicFid(const char* ric, int fid, const char* expectedValue,
    const char* feed, char* errorBuffer, int errorBufferSize)
{
    if (errorBuffer == nullptr || errorBufferSize <= 0)
    {
        return 1;
    }
    errorBuffer[0] = '\0';

    try
    {
        if (ric == nullptr || expectedValue == nullptr || feed == nullptr)
        {
            strncpy_s(errorBuffer, errorBufferSize, "RTC arguments must not be null.", _TRUNCATE);
            return 1;
        }

        RTC::VerifyRicFid(ric, fid, expectedValue, feed);
        return 0;
    }
    catch (const std::exception& error)
    {
        strncpy_s(errorBuffer, errorBufferSize, error.what(), _TRUNCATE);
    }
    catch (...)
    {
        strncpy_s(errorBuffer, errorBufferSize, "Unknown native RTC error.", _TRUNCATE);
    }
    return 1;
}