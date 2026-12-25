using System.Runtime.InteropServices;
using System.Text;

namespace vah2w
{
    internal static class RTC
    {
        public const string Sit = "EMEA_SIT_ERT";
        public const string Prod = "EMEA_EAAS_ERT_BON_AD";

        public static void VerifyRicFid(string ric, int fid, string expectedValue,
            string feed = Sit)
        {
            var error = new StringBuilder(16384);
            if (RtcVerifyRicFid(ric, fid, expectedValue, feed, error, error.Capacity) != 0)
            {
                throw new InvalidOperationException(error.ToString());
            }
        }

        [DllImport("ssl.helper.dll", CallingConvention = CallingConvention.Cdecl,
            CharSet = CharSet.Ansi, ExactSpelling = true)]
        private static extern int RtcVerifyRicFid(string ric, int fid, string expectedValue,
            string feed, [Out] StringBuilder errorBuffer, int errorBufferSize);
    }
}