using System.Text;

namespace ccc.analysis
{
    // The TestRunner shows lines with this prefix live in its log viewer (the MSTest host only reports stdout at the end).
    internal static class ProgressLog
    {
        public const string Marker = "[TPMS-LOG] ";

        private static readonly StreamWriter Out =
            new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true };

        public static void Info(string message)
        {
            lock (Out)
            {
                Out.Write(Marker + message + Environment.NewLine);
            }
        }
    }
}
