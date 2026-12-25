using System.Globalization;

namespace zerocurve
{
    public class DataTest
    {
        protected const string ManglePrefix = "";//"![";

        [TestInitialize]
        public void SkipWeekends()
        {
            EnsureWeekday(DateTime.UtcNow);
        }

        internal static void EnsureWeekday(DateTime utcNow)
        {
            if (utcNow.DayOfWeek == DayOfWeek.Saturday || utcNow.DayOfWeek == DayOfWeek.Sunday)
            {
                Assert.Inconclusive("Ignored: zerocurve data tests do not run on weekends (GMT).");
            }
        }

        protected static bool CompareNumber(string prodValue, string sitValue, double tolerance)
        {
            return double.TryParse(prodValue, NumberStyles.Float, CultureInfo.InvariantCulture, out double prod)
                && double.TryParse(sitValue, NumberStyles.Float, CultureInfo.InvariantCulture, out double sit)
                && Math.Abs(prod - sit) <= tolerance;
        }

        protected static bool CompareSecondNumber(string prodValue, string sitValue, double tolerance)
        {
            string[] prodParts = prodValue.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            string[] sitParts = sitValue.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            return prodParts.Length >= 2 && sitParts.Length >= 2
                && double.TryParse(prodParts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out double prod)
                && double.TryParse(sitParts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out double sit)
                && Math.Abs(prod - sit) <= tolerance;
        }
    }
}