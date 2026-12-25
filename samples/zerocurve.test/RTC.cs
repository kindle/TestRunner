using System.Runtime.InteropServices;
using System.Runtime.ExceptionServices;
using System.Text;

namespace zerocurve
{
    internal static class RTC
    {
        public static string Sit => ReadAdsSetting("SITFEED");
        public static string Prod => ReadAdsSetting("PRODFEED");

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern uint GetPrivateProfileString(string section, string key, string defaultValue,
            StringBuilder value, uint size, string filePath);

        private static string ReadAdsSetting(string key)
        {
            string path = Path.Combine(Path.GetDirectoryName(typeof(RTC).Assembly.Location)!, "ADS.ini");
            var value = new StringBuilder(1024);
            if (!File.Exists(path) || GetPrivateProfileString("ADSSettings", key, "", value, (uint)value.Capacity, path) == 0)
            {
                throw new InvalidOperationException("Missing ADS setting " + key + " in " + path + ".");
            }
            return value.ToString();
        }

        public static void CompareRicFids(string ric, params int[] fids)
        {
            var error = new StringBuilder(16384);
            if (RtcCompareRicFids(ric, fids, fids?.Length ?? 0, error, error.Capacity) != 0)
            {
                throw new InvalidOperationException(error.ToString());
            }
        }

        public static void CompareRicFids(string prodRic, string sitRic, params int[] fids)
        {
            var error = new StringBuilder(16384);
            if (RtcCompareRicFidsBetweenRics(prodRic, sitRic, fids, fids?.Length ?? 0, error, error.Capacity) != 0)
            {
                throw new InvalidOperationException(error.ToString());
            }
        }

        public static void CompareRicFids(string ric, int[] fids,
            Func<string, string, double, bool>? comparefun, double tolerance = 0)
        {
            CompareRicFids(ric, ric, fids, comparefun, tolerance);
        }

        public static void CompareRicFids(string prodRic, string sitRic, int[] fids,
            Func<string, string, double, bool>? comparefun, double tolerance = 0)
        {
            ExceptionDispatchInfo? callbackError = null;
            NativeComparer? comparer = comparefun == null ? null : (prod, sit, limit) =>
            {
                try
                {
                    return comparefun(Marshal.PtrToStringAnsi(prod)!, Marshal.PtrToStringAnsi(sit)!, limit) ? 1 : 0;
                }
                catch (Exception error)
                {
                    callbackError = ExceptionDispatchInfo.Capture(error);
                    return -1;
                }
            };
            var errorBuffer = new StringBuilder(16384);
            int result = RtcCompareRicFidsBetweenRicsWithComparer(prodRic, sitRic, fids, fids?.Length ?? 0,
                comparer, tolerance, errorBuffer, errorBuffer.Capacity);
            GC.KeepAlive(comparer);
            callbackError?.Throw();
            if (result != 0)
            {
                throw new InvalidOperationException(errorBuffer.ToString());
            }
        }

        public static void VerifyRicFid(string ric, int fid, string expectedValue,
            string? feed = null)
        {
            feed = feed ?? Sit;
            var error = new StringBuilder(16384);
            if (RtcVerifyRicFid(ric, fid, expectedValue, feed, error, error.Capacity) != 0)
            {
                throw new InvalidOperationException(error.ToString());
            }
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int NativeComparer(IntPtr prodValue, IntPtr sitValue, double tolerance);

        [DllImport("ssl.helper.dll", CallingConvention = CallingConvention.Cdecl,
            CharSet = CharSet.Ansi, ExactSpelling = true)]
        private static extern int RtcCompareRicFidsBetweenRicsWithComparer(string prodRic, string sitRic,
            [In, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 3)] int[] fids, int fidCount,
            NativeComparer? comparefun, double tolerance, [Out] StringBuilder errorBuffer, int errorBufferSize);

        [DllImport("ssl.helper.dll", CallingConvention = CallingConvention.Cdecl,
            CharSet = CharSet.Ansi, ExactSpelling = true)]
        private static extern int RtcCompareRicFids(string ric,
            [In, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 2)] int[] fids, int fidCount,
            [Out] StringBuilder errorBuffer, int errorBufferSize);

        [DllImport("ssl.helper.dll", CallingConvention = CallingConvention.Cdecl,
            CharSet = CharSet.Ansi, ExactSpelling = true)]
        private static extern int RtcCompareRicFidsBetweenRics(string prodRic, string sitRic,
            [In, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 3)] int[] fids, int fidCount,
            [Out] StringBuilder errorBuffer, int errorBufferSize);

        [DllImport("ssl.helper.dll", CallingConvention = CallingConvention.Cdecl,
            CharSet = CharSet.Ansi, ExactSpelling = true)]
        private static extern int RtcVerifyRicFid(string ric, int fid, string expectedValue,
            string feed, [Out] StringBuilder errorBuffer, int errorBufferSize);
    }
}