using System.Globalization;

namespace syc.test
{
    internal static class DateUtils
    {
        public static string GetPreviousWorkingDayDate(string format = "dd-MMM-yy")
        {
            DateTime date = DateTime.UtcNow.Date.AddDays(-1);
            while (date.DayOfWeek == DayOfWeek.Saturday || date.DayOfWeek == DayOfWeek.Sunday)
            {
                date = date.AddDays(-1);
            }

            return date.ToString(format, CultureInfo.InvariantCulture);
        }
    }
}