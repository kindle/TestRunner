using SSLRecord;
using System.Diagnostics;
using System.Net;
using System.Runtime.ExceptionServices;
using System.Windows.Forms;

namespace ccc.test
{
    public static class RTC
    {
        public const string Sit = "EMEA_SIT_ERT";
        public const string Prod = "EMEA_EAAS_ERT_BON_AD";

        private const string AdsHost = "10.167.154.38";

        // The SSL connection is process-wide, so parallel tests must not share it concurrently.
        private static readonly object AdsLock = new object();

        // Fails the test if any of the FIDs differ for the RIC between the SIT and production feeds.
        public static void CompareRicFids(string ric, params int[] fids)
        {
            RunOnAds(() =>
            {
                Dictionary<int, string> sit = GetFidValues(Sit, ric, fids);
                Dictionary<int, string> prod = GetFidValues(Prod, ric, fids);

                string[] differences = fids
                    .Where(fid => sit[fid] != prod[fid])
                    .Select(fid => "FID " + fid + ": SIT=" + sit[fid] + "; production=" + prod[fid])
                    .ToArray();

                Assert.AreEqual(0, differences.Length, ric + " differs. " + string.Join(" | ", differences));
            });
        }

        // Fails the test if the FID value of the RIC on the feed (SIT by default) is not the expected value.
        public static void VerifyRicFid(string ric, int fid, string expectedValue, string feed = Sit)
        {
            RunOnAds(() =>
            {
                string actual = GetFidValues(feed, ric, new[] { fid })[fid];
                Assert.AreEqual(expectedValue, actual, "FID " + fid + " of " + ric + " on " + feed + " is unexpected.");
            });
        }

        // TestRunner only lists [TestMethod], so the STA thread COM callbacks need is created here instead.
        private static void RunOnAds(Action action)
        {
            lock (AdsLock)
            {
                Exception? error = null;
                var thread = new Thread(() =>
                {
                    try
                    {
                        ConnectAndRun(action);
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

        private static void ConnectAndRun(Action action)
        {
            var context = new SSLConfig.SSLContext();
            try
            {
                context.Disconnect();
                context.HostList = AdsHost;
                context.UserName = Dns.GetHostName().ToUpperInvariant() + "-CCC";
                context.Connect();

                var services = new RecordServicePoolClass();
                Assert.IsTrue(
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

                Assert.IsTrue(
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
    }
}
