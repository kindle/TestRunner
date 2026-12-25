using System.Runtime.InteropServices;
using System.Text;

namespace ccc.analysis
{
    internal enum RecordStatus
    {
        Found,
        NotFound,
        NoResponse,
        Empty
    }

    internal sealed class RicRecord
    {
        public RicRecord(string ric)
        {
            Ric = ric;
        }

        public string Ric { get; }
        public RecordStatus Status { get; set; } = RecordStatus.Empty;
        public string StatusText { get; set; } = "";
        public Dictionary<int, string> Fields { get; } = new Dictionary<int, string>();
    }

    internal static class RTC
    {
        private const int RicsPerSession = 500;
        private const int RecordField = 0;
        private const int RecordClosed = 1;
        private const int RecordNoResponse = 2;

        public static string Sit => ReadAdsSetting("SITFEED");
        public static string Prod => ReadAdsSetting("PRODFEED");
        public static string AdsHost => ReadAdsSetting("ADSIP");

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

        // Reads the FIDs of every RIC; a RIC that ADS closes (not found) comes back with Status NotFound.
        // progress(ric, answered, total) runs while reading, as soon as ADS answers each RIC.
        public static Dictionary<string, RicRecord> ReadRics(string feed, IReadOnlyList<string> rics, int[] fids,
            Action<string, int, int>? progress = null)
        {
            var records = rics.Distinct().ToDictionary(ric => ric, ric => new RicRecord(ric));
            string[] names = records.Keys.ToArray();

            for (int offset = 0; offset < names.Length; offset += RicsPerSession)
            {
                string[] chunk = names.Skip(offset).Take(RicsPerSession).ToArray();
                int answeredBefore = offset;
                NativeProgressCallback? nativeProgress = progress == null ? null : (ricPtr, answered, total) =>
                {
                    try
                    {
                        progress(Marshal.PtrToStringAnsi(ricPtr) ?? "", answeredBefore + answered, names.Length);
                    }
                    catch (Exception)
                    {
                        // Progress reporting must never break the read.
                    }
                };
                Exception? callbackError = null;
                NativeRecordCallback callback = (ricPtr, status, fid, valuePtr) =>
                {
                    try
                    {
                        RicRecord record = records[Marshal.PtrToStringAnsi(ricPtr)!];
                        string value = Marshal.PtrToStringAnsi(valuePtr) ?? "";
                        switch (status)
                        {
                            case RecordField:
                                record.Status = RecordStatus.Found;
                                record.Fields[fid] = value;
                                break;
                            case RecordClosed:
                                record.Status = RecordStatus.NotFound;
                                record.StatusText = value;
                                break;
                            case RecordNoResponse:
                                record.Status = RecordStatus.NoResponse;
                                break;
                            default:
                                record.Status = RecordStatus.Empty;
                                break;
                        }
                    }
                    catch (Exception error)
                    {
                        callbackError = error;
                    }
                };

                var errorBuffer = new StringBuilder(16384);
                int result = RtcReadRics(feed, chunk, chunk.Length, fids, fids.Length, callback, nativeProgress, errorBuffer, errorBuffer.Capacity);
                GC.KeepAlive(callback);
                GC.KeepAlive(nativeProgress);
                if (callbackError != null)
                {
                    throw new InvalidOperationException("Failed to process an RTC record.", callbackError);
                }
                if (result != 0)
                {
                    throw new InvalidOperationException(errorBuffer.ToString());
                }
            }

            return records;
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void NativeProgressCallback(IntPtr ric, int answered, int total);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void NativeRecordCallback(IntPtr ric, int status, int fid, IntPtr value);

        [DllImport("ssl.helper.dll", CallingConvention = CallingConvention.Cdecl,
            CharSet = CharSet.Ansi, ExactSpelling = true)]
        private static extern int RtcReadRics(string feed,
            [In, MarshalAs(UnmanagedType.LPArray, ArraySubType = UnmanagedType.LPStr, SizeParamIndex = 2)] string[] rics, int ricCount,
            [In, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 4)] int[] fids, int fidCount,
            NativeRecordCallback callback, NativeProgressCallback? progress, [Out] StringBuilder errorBuffer, int errorBufferSize);
    }
}
