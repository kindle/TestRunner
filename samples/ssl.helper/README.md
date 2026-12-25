# Native SSL helper

This project builds a **Win32 DLL** (`ssl.helper.dll`). C# calls it directly;
there is no bridge project or COM registration requirement.

## C API

`RTCExports.h` declares `RtcVerifyRicFid`, `RtcCompareRicFids`, and
`RtcCompareRicFidsBetweenRics`, exported with
undecorated names and the `__cdecl` calling convention. Arguments use ANSI
strings, 32-bit FIDs, a caller-owned error buffer, and the buffer size in bytes
(including the NUL).

- Return `0`: verification or comparison succeeded.
- Return `1`: verification or comparison failed; the error buffer contains the diagnostic.
- All string arguments must be non-null. The error buffer must be writable and
  have a positive size; diagnostics are truncated to fit.
- C++ exceptions are converted to return codes. Native memory faults are not
  recoverable verification errors and are not caught by this API.

`RtcCompareRicFids(ric, fids, fidCount, errorBuffer, errorBufferSize)`
compares each requested FID between SIT and production using native SSL (not COM).
Pass a non-null array of `fidCount` integers, with `fidCount > 0`. Differences
identify the FID and both feed values in the error buffer. The ADS login uses
the default client suffix `CCC` internally; no suffix argument is needed.

`RtcCompareRicFidsBetweenRics(prodRic, sitRic, fids, fidCount, errorBuffer, errorBufferSize)`
compares a production RIC against a differently named SIT RIC. The first name
always uses the production feed; the second always uses SIT. The original
single-RIC function still compares the same name on both feeds.

The C# declaration and managed exception conversion are in
`../vah2w.test/RTC.cs`. Call it with C# syntax:

```csharp
RTC.VerifyRicFid("0#EURBONDS", 800, "0#EURSECBONDS", RTC.Prod);
```

`../zerocurve.test/RTC.cs` exposes comparison using just a RIC and FID array:

```csharp
RTC.CompareRicFids("AREI7YCD=R", [393, 875]);
RTC.CompareRicFids("JPZRC", "![JPZRC]", [800]); // Production RIC, SIT RIC, FIDs.
```

The COM helper exposes the same C# overloads. Its former two-string comparison
signature now takes production/SIT RIC names, not a client suffix.

Both C# helpers also accept a comparison function and tolerance after the FID array:

```csharp
RTC.CompareRicFids("JPZRC", "![JPZRC", [315, 316, 317, 336, 337], comparefun, 0.0001);
RTC.CompareRicFids("JPZRC", [315, 316], comparefun, 0.0001);
```

`comparefun` is a `Func<string, string, double, bool>` receiving production text,
SIT text, and tolerance, in that order. Return `true` for equal values. Omit both
arguments (or pass `null` for the function) for exact ordinal text comparison;
tolerance alone does not enable numeric comparison. Tolerance defaults to zero
when a function is supplied without it. Callbacks run synchronously once per FID
and should not perform recursive ADS operations in the COM helper.

`zerocurve.test/DataTest.cs` demonstrates splitting whitespace, parsing the second
token with invariant culture, and accepting `Math.Abs(prod - sit) <= tolerance`.
Malformed numeric text is a mismatch. For tolerance `0.0001`, both positive and
negative differences up to `0.0001` match. The example `0.037713` versus `0.035179`
differs by `0.002534`, so it does not match at this tolerance.

The additive C exports `RtcCompareRicFidsWithComparer` and
`RtcCompareRicFidsBetweenRicsWithComparer` insert a callback and `double tolerance`
after `fidCount`. A null callback means exact text equality. The `__cdecl` callback
receives borrowed ANSI production/SIT values and tolerance; return `1` for equal,
`0` for different, or `-1` for failure. It must not throw across the C boundary.
The C# adapter captures callback exceptions and rethrows them after native return.
Existing comparison C entry points retain their signatures and text behavior.

The existing C++ `RTC` functions are also exported for native callers using
`RTC.h` and the generated import library. Use the C API for cross-language calls.

## Build and deployment

`ccc.test`, `syc.test`, and `zerocurve.test` each have a `config/ADS.ini`.
Edit the project's file to select its ADS host (`ADSIP`) and feeds (`SITFEED`
and `PRODFEED`). Builds copy it beside the test DLL, and the runner transfers it
with the test bits; the runner UI does not edit it. The helpers read that copy,
not the process working directory. Missing or empty settings are reported as
errors. For older native consumers without an `ADS.ini`, the native helper
retains its legacy host and feeds.

Build with Visual Studio 2022 C++ tools/full-framework MSBuild. The helper uses
`Platform=Win32`; the C# consumer must run as **x86**. Building `vah2w.test` builds
the helper and copies these files beside the test executable:

- `ssl.helper.dll`
- `ssl45w32.dll`
- `ssl48w32100.dll`
- `sslapi.cnf`

The helper locates `sslapi.cnf` beside its own DLL. The compatible x86 MSVC
runtime and ADS/feed access are also required. Run a clean build when switching
from the former static library or bridge setup.

For an offline interop check, compile `scripts/NativeSslInteropCheck.cs` with
the .NET Framework C# compiler using `/platform:x86`, then run it with the built
`vah2w.test.exe` or `zerocurve.test.exe` path. It verifies DLL loading, entry-point
resolution, string marshalling, and native error propagation without connecting
to ADS. The zero-curve check also covers both comparison interfaces, FID array
marshalling, invalid counts, and error-buffer truncation.

`scripts/NativeSslComparisonCheck.cpp` tests the actual native comparison core
with synthetic values (no ADS connection), including callbacks and tolerance.