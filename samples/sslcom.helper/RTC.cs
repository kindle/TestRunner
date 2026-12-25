using SSLRecord;
using System.Diagnostics;
using System.Net;
using System.Runtime.InteropServices;
using System.Runtime.ExceptionServices;
using System.Text;
using System.Windows.Forms;

namespace SslCom.Helper
{
    public static class RTC
    {
        public static string Sit => ReadAdsSetting("SITFEED");
        public static string Prod => ReadAdsSetting("PRODFEED");

        private static string AdsHost => ReadAdsSetting("ADSIP");
        private static readonly object AdsLock = new object();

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
            CompareRicFids(ric, ric, fids);
        }

        public static void CompareRicFids(string prodRic, string sitRic, params int[] fids)
        {
            CompareRicFids(prodRic, sitRic, fids, null);
        }

        public static void CompareRicFids(string ric, int[] fids,
            Func<string, string, double, bool>? comparefun, double tolerance = 0)
        {
            CompareRicFids(ric, ric, fids, comparefun, tolerance);
        }

        public static void CompareRicFids(string prodRic, string sitRic, int[] fids,
            Func<string, string, double, bool>? comparefun, double tolerance = 0)
        {
            RunOnAds("CCC", () =>
            {
                Dictionary<int, string> sit = GetFidValues(Sit, sitRic, fids);
                Dictionary<int, string> prod = GetFidValues(Prod, prodRic, fids);

                string[] differences = fids
                    .Where(fid => !(comparefun == null ? prod[fid] == sit[fid] : comparefun(prod[fid], sit[fid], tolerance)))
                    .Select(fid => "FID " + fid + ": SIT=" + sit[fid] + "; production=" + prod[fid])
                    .ToArray();

                string label = prodRic == sitRic ? prodRic : "production RIC " + prodRic + " / SIT RIC " + sitRic;
                Ensure(differences.Length == 0, label + " differs. " + string.Join(" | ", differences));
            });
        }

        public static void VerifyRicFid(string ric, int fid, string expectedValue, string? feed = null)
        {
            feed = feed ?? Sit;
            RunOnAds("CCC", () =>
            {
                string actual = GetFidValues(feed, ric, new[] { fid })[fid];
                Ensure(
                    expectedValue == actual,
                    "FID " + fid + " of " + ric + " on " + feed + " is unexpected. Expected " + expectedValue + ", got " + actual + ".");
            });
        }

        public static Dictionary<int, string> GetRicFids(string ric, int[] fids, string? feed = null, string clientSuffix = "CCC")
        {
            feed = feed ?? Sit;
            var values = new Dictionary<int, string>();
            RunOnAds(clientSuffix, () => values = GetFidValues(feed, ric, fids));
            return values;
        }

        private static void RunOnAds(string clientSuffix, Action action)
        {
            lock (AdsLock)
            {
                Exception? error = null;
                var thread = new Thread(() =>
                {
                    try
                    {
                        ConnectAndRun(clientSuffix, action);
                    }
                    catch (Exception ex)
                    {
                        error = ex;
                    }
                });
                thread.SetApartmentState(ApartmentState.STA);
                thread.Start();
                thread.Join();

                if (error != null)
                {
                    ExceptionDispatchInfo.Capture(error).Throw();
                }
            }
        }

        private static void ConnectAndRun(string clientSuffix, Action action)
        {
            var context = new SSLConfig.SSLContext();
            try
            {
                context.Disconnect();
                context.HostList = AdsHost;
                context.UserName = Dns.GetHostName().ToUpperInvariant() + "-" + clientSuffix;
                context.Connect();

                var services = new RecordServicePoolClass();
                Ensure(
                    WaitUntil(() => services.HasService(Sit) && services.HasService(Prod), 60),
                    "ADS feeds not found at " + AdsHost + ". Status: " + services.Text);

                action();
            }
            finally
            {
                context.Disconnect();
            }
        }

        private static Dictionary<int, string> GetFidValues(string feed, string ric, int[] fids)
        {
            var definitions = new FieldDefinitionDbClass();
            var bag = new RecordBagExClass { ServiceName = feed };
            var values = new Dictionary<int, string>();

            _IRecordBagExEvents_RecordBagExItemHasDataEventHandler onData =
                (RecordBagEx source, bool stale, int index, ref Array fieldIndices, ref Array fieldValues) =>
                {
                    RecordItem record = source.RecordAt(index);
                    if (stale || record.Name != ric)
                    {
                        return;
                    }

                    foreach (int fid in fids)
                    {
                        FieldItem field = record.FieldByFID(fid);
                        if (field.HasData)
                        {
                            values[fid] = field.ValueAsString;
                        }
                    }
                };

            bag.RecordBagExItemHasData += onData;
            try
            {
                foreach (int fid in fids)
                {
                    bag.AddField(definitions.DefinitionByFid(fid).Name);
                }

                bag.Add(ric);
                bag.Start();

                Ensure(
                    WaitUntil(() => fids.All(values.ContainsKey), 30),
                    "Missing FID data for " + ric + " from " + feed + ". Got: " + string.Join(",", values.Keys) + ". Bag status: " + bag.Text);
                return values;
            }
            finally
            {
                bag.RecordBagExItemHasData -= onData;
                if (bag.Active)
                {
                    bag.Stop();
                }
            }
        }

        private static bool WaitUntil(Func<bool> condition, int timeoutSeconds)
        {
            var timer = Stopwatch.StartNew();
            while (!condition())
            {
                if (timer.Elapsed.TotalSeconds >= timeoutSeconds)
                {
                    return false;
                }

                Application.DoEvents();
                Thread.Sleep(10);
            }

            return true;
        }

        private static void Ensure(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
