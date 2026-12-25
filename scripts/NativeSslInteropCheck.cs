using System;
using System.Reflection;
using System.Text;

// Compile as x86. Pass a built vah2w.test.exe or zerocurve.test.exe; no ADS connection is made.
internal static class NativeSslInteropCheck
{
    private static int Main(string[] args)
    {
        if (args.Length != 1 || IntPtr.Size != 4)
        {
            Console.Error.WriteLine("An x86 process and a vah2w.test.exe or zerocurve.test.exe path are required.");
            return 1;
        }

        try
        {
            var assembly = Assembly.LoadFrom(System.IO.Path.GetFullPath(args[0]));
            var rtc = assembly.GetType("vah2w.RTC") ?? assembly.GetType("zerocurve.RTC", true);
            var verify = rtc.GetMethod("VerifyRicFid", BindingFlags.Public | BindingFlags.Static);
            ExpectFailure(verify, new object[] { null, 800, "expected", "feed" },
                "RTC arguments must not be null.");

            var compare = rtc.GetMethod("CompareRicFids", new[] { typeof(string), typeof(int[]) });
            if (compare != null)
            {
                ExpectFailure(compare, new object[] { null, new[] { 800, 393 } },
                    "RTC arguments must not be null.");
                ExpectFailure(compare, new object[] { "ric", null },
                    "RTC arguments must not be null.");
                ExpectFailure(compare, new object[] { "ric", new int[0] },
                    "At least one FID must be specified.");

                var compareRics = rtc.GetMethod("CompareRicFids", new[] { typeof(string), typeof(string), typeof(int[]) });
                ExpectFailure(compareRics, new object[] { null, "![JPZRC]", new[] { 800 } },
                    "RTC arguments must not be null.");
                ExpectFailure(compareRics, new object[] { "JPZRC", null, new[] { 800 } },
                    "RTC arguments must not be null.");
                ExpectFailure(compareRics, new object[] { "JPZRC", "![JPZRC]", null },
                    "RTC arguments must not be null.");
                ExpectFailure(compareRics, new object[] { "JPZRC", "![JPZRC]", new int[0] },
                    "At least one FID must be specified.");

                var compareWithFunction = rtc.GetMethod("CompareRicFids",
                    new[] { typeof(string), typeof(int[]), typeof(Func<string, string, double, bool>), typeof(double) });
                var compareRicsWithFunction = rtc.GetMethod("CompareRicFids",
                    new[] { typeof(string), typeof(string), typeof(int[]), typeof(Func<string, string, double, bool>), typeof(double) });
                Func<string, string, double, bool> unexpectedCallback = (prod, sit, tolerance) =>
                {
                    throw new InvalidOperationException("Callback must not run for invalid requests.");
                };
                ExpectFailure(compareWithFunction, new object[] { null, new[] { 800 }, unexpectedCallback, 0.0001 },
                    "RTC arguments must not be null.");
                ExpectFailure(compareRicsWithFunction,
                    new object[] { "JPZRC", null, new[] { 800 }, unexpectedCallback, 0.0001 },
                    "RTC arguments must not be null.");
                ExpectFailure(compareRicsWithFunction,
                    new object[] { "JPZRC", "![JPZRC", new int[0], null, 0.0001 },
                    "At least one FID must be specified.");

                var dataTest = assembly.GetType("zerocurve.DataTest");
                if (dataTest != null)
                {
                    var numeric = dataTest.GetMethod("CompareSecondNumber", BindingFlags.NonPublic | BindingFlags.Static);
                    CheckNumeric(numeric, "60711 0.037713", "60711 0.035179", 0.0001, false);
                    CheckNumeric(numeric, "60711 0.037713", "99999 0.037763", 0.0001, true);
                    CheckNumeric(numeric, "60711 0.037713", "60711 0.037663", 0.0001, true);
                    CheckNumeric(numeric, "60711 0.5", "60711 0.625", 0.125, true);
                    CheckNumeric(numeric, "60711 0.5", "60711 0.375", 0.125, true);
                    CheckNumeric(numeric, "60711 0.5", "60711 0.5", 0, true);
                    CheckNumeric(numeric, "60711 invalid", "60711 0.5", 0.0001, false);
                    CheckNumeric(numeric, "60711", "60711 0.5", 0.0001, false);
                    Console.WriteLine("PASS: second-number sample comparator, positive/negative tolerance, boundaries and malformed text.");
                }

                var nativeCompare = rtc.GetMethod("RtcCompareRicFids", BindingFlags.NonPublic | BindingFlags.Static);
                CheckNativeFailure(nativeCompare, null, 0, 1, null);
                CheckNativeFailure(nativeCompare, new StringBuilder(16), 0, 1, null);
                CheckNativeFailure(nativeCompare, new StringBuilder(1), 1, 1, "");
                CheckNativeFailure(nativeCompare, new StringBuilder(8), 8, 1, "RTC arg");
                foreach (int count in new[] { 0, -1 })
                {
                    var buffer = new StringBuilder(128);
                    int result = (int)nativeCompare.Invoke(null,
                        new object[] { "ric", new[] { 800 }, count, buffer, buffer.Capacity });
                    if (result != 1 || buffer.ToString() != "At least one FID must be specified.")
                    {
                        throw new InvalidOperationException("Invalid FID count was not rejected.");
                    }
                }
                var nativeCompareRics = rtc.GetMethod("RtcCompareRicFidsBetweenRics", BindingFlags.NonPublic | BindingFlags.Static);
                var shortBuffer = new StringBuilder(8);
                int compareRicsResult = (int)nativeCompareRics.Invoke(null,
                    new object[] { "JPZRC", null, new[] { 800 }, 1, shortBuffer, shortBuffer.Capacity });
                if (compareRicsResult != 1 || shortBuffer.ToString() != "RTC arg")
                {
                    throw new InvalidOperationException("Two-RIC native error buffer handling failed.");
                }
                Console.WriteLine("PASS: separate production/SIT RIC overload and C export.");
                Console.WriteLine("PASS: RIC/FID-array comparison interface, C array marshalling, argument validation and error buffers.");
            }

            Console.WriteLine("PASS: direct ssl.helper.dll P/Invoke and native error propagation.");
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }

    private static void ExpectFailure(MethodInfo method, object[] arguments, string message)
    {
        try
        {
            method.Invoke(null, arguments);
        }
        catch (TargetInvocationException error)
        {
            if (error.InnerException is InvalidOperationException && error.InnerException.Message == message)
            {
                return;
            }
            throw;
        }
        throw new InvalidOperationException("The native call unexpectedly accepted invalid arguments.");
    }

    private static void CheckNumeric(MethodInfo method, string prod, string sit, double tolerance, bool expected)
    {
        if ((bool)method.Invoke(null, new object[] { prod, sit, tolerance }) != expected)
        {
            throw new InvalidOperationException("Unexpected numeric comparison result.");
        }
    }

    private static void CheckNativeFailure(MethodInfo method, StringBuilder buffer, int size, int count, string expected)
    {
        int result = (int)method.Invoke(null, new object[] { null, new[] { 800 }, count, buffer, size });
        if (result != 1 || (expected != null && buffer.ToString() != expected))
        {
            throw new InvalidOperationException("Native error buffer handling failed.");
        }
    }
}