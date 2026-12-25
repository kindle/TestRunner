#pragma once

#ifdef SSL_HELPER_EXPORTS
#define SSL_HELPER_API __declspec(dllexport)
#else
#define SSL_HELPER_API __declspec(dllimport)
#endif

#ifdef __cplusplus
extern "C" {
#endif

// ANSI strings. Returns 0 on success, 1 on failure; errorBufferSize includes the NUL.
// The caller owns errorBuffer. No C++ objects or exceptions cross this interface.
SSL_HELPER_API int __cdecl RtcVerifyRicFid(const char* ric, int fid, const char* expectedValue,
    const char* feed, char* errorBuffer, int errorBufferSize);

// Compares SIT with production. fids points to fidCount 32-bit FIDs; fidCount must be positive.
// Called synchronously with borrowed ANSI values. Return 1=equal, 0=different, -1=error.
typedef int (__cdecl *RtcCompareCallback)(const char* prodValue, const char* sitValue, double tolerance);

SSL_HELPER_API int __cdecl RtcCompareRicFids(const char* ric, const int* fids,
    int fidCount, char* errorBuffer, int errorBufferSize);

// First RIC is on production; second RIC is on SIT. Other arguments follow RtcCompareRicFids.
SSL_HELPER_API int __cdecl RtcCompareRicFidsBetweenRics(const char* prodRic, const char* sitRic,
    const int* fids, int fidCount, char* errorBuffer, int errorBufferSize);

// A null callback selects exact text comparison. Callbacks must not throw across this boundary.
SSL_HELPER_API int __cdecl RtcCompareRicFidsWithComparer(const char* ric, const int* fids,
    int fidCount, RtcCompareCallback comparefun, double tolerance, char* errorBuffer, int errorBufferSize);
SSL_HELPER_API int __cdecl RtcCompareRicFidsBetweenRicsWithComparer(const char* prodRic, const char* sitRic,
    const int* fids, int fidCount, RtcCompareCallback comparefun, double tolerance,
    char* errorBuffer, int errorBufferSize);

// Per-RIC read results. RTC_RECORD_FIELD: fid/value are one field of the record.
// RTC_RECORD_CLOSED: ADS closed the item (for example not found); value is the status text.
// RTC_RECORD_NO_RESPONSE: no answer before the timeout. RTC_RECORD_EMPTY: image without the requested FIDs.
#define RTC_RECORD_FIELD 0
#define RTC_RECORD_CLOSED 1
#define RTC_RECORD_NO_RESPONSE 2
#define RTC_RECORD_EMPTY 3
typedef void (__cdecl *RtcRecordCallback)(const char* ric, int status, int fid, const char* value);
// Called while the read is still running, once per RIC as soon as ADS answers it (resolved counts answers so far).
typedef void (__cdecl *RtcProgressCallback)(const char* ric, int resolved, int total);

// Requests the FIDs of every RIC on one feed in a single ADS session and calls callback synchronously
// after all answers (or the timeout) are in. progress may be null. Callbacks must not throw across this boundary.
SSL_HELPER_API int __cdecl RtcReadRics(const char* feed, const char* const* rics, int ricCount,
    const int* fids, int fidCount, RtcRecordCallback callback, RtcProgressCallback progress,
    char* errorBuffer, int errorBufferSize);

#ifdef __cplusplus
}
#endif