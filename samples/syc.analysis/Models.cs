using System.Globalization;
using Newtonsoft.Json;

namespace syc.analysis
{
    internal sealed class ToleranceInfo
    {
        public string Raw = "";
        public string Method = "DYNAMIC";
        public bool SkipNoToleranceLogic;
        public int? DynamicGroupNumber;
        public List<double>? CoefficientN;
    }

    // Values of the "label:content" tokens that SYC reads on a master curve line or a control page curve line.
    internal sealed class CurveSettings
    {
        [JsonProperty("irs")] public string? Irs;
        public string? Currency;
        public ToleranceInfo? Tolerance;
        public double? RecoveryRate;
        public string? MarketOpen;
        public string? MarketClose;
        public string? OpeningRun;
        public string? ClosingRun;
        public string? MarketCalendar;
        public string? Benchmark;
        // SYC ignores DP; the raw token content is kept so it is not lost.
        [JsonProperty("dp")] public string? DefaultProbability;
        // Labels SYC does not read (for example IM, the interpolation method on control pages).
        public Dictionary<string, string>? Other;

        public CurveSettings Clone()
        {
            var copy = (CurveSettings)MemberwiseClone();
            copy.Other = Other == null ? null : new Dictionary<string, string>(Other);
            return copy;
        }

        // Port of CSYCMasterCurveConfig / SYCCurveConfigContainer token handling.
        public void Apply(string[] tokens, int start, bool stopAtPlainToken, int defaultGroupNumber, out int? pl)
        {
            pl = null;
            for (int i = start; i < tokens.Length; i++)
            {
                int separator = tokens[i].IndexOf(':');
                if (separator < 0)
                {
                    if (stopAtPlainToken)
                    {
                        return;
                    }
                    continue;
                }

                string label = tokens[i].Substring(0, separator);
                string content = tokens[i].Substring(separator + 1);
                switch (label)
                {
                    case "I":
                        Irs = content;
                        Currency = content.Length >= 3 ? content.Substring(0, 3) : content;
                        break;
                    case "TC":
                        Tolerance = ParseTolerance(tokens[i], defaultGroupNumber);
                        break;
                    case "M":
                        if (content.Contains("/") && content.Contains(":"))
                        {
                            string[] parts = content.Split('/');
                            if (DateTime.TryParse(parts[0], out _) && DateTime.TryParse(parts[1], out _))
                            {
                                MarketOpen = parts[0];
                                MarketClose = parts[1];
                            }
                        }
                        break;
                    case "R":
                        if (content.Contains("/") && content.Contains(":"))
                        {
                            string[] parts = content.Split('/');
                            OpeningRun = IsRunTime(parts[0]) ? parts[0] : null;
                            ClosingRun = IsRunTime(parts[1]) ? parts[1] : null;
                        }
                        break;
                    case "MC":
                        if (content != "" && content != "-")
                        {
                            MarketCalendar = content;
                        }
                        break;
                    case "REC":
                        if (double.TryParse(content, NumberStyles.Float, CultureInfo.InvariantCulture, out double recovery))
                        {
                            RecoveryRate = recovery;
                        }
                        break;
                    case "PL":
                        if (int.TryParse(content, out int pages))
                        {
                            pl = pages;
                        }
                        break;
                    case "BMK":
                        Benchmark = content;
                        break;
                    case "DP":
                        DefaultProbability = content;
                        break;
                    default:
                        (Other ??= new Dictionary<string, string>())[label] = content;
                        break;
                }
            }
        }

        private static bool IsRunTime(string value)
        {
            return value != "-" && !value.Contains(".") && value.Contains(":") && DateTime.TryParse(value, out _);
        }

        // Port of CSYCInternalUtil.ApplyToleranceConfig.
        private static ToleranceInfo ParseTolerance(string raw, int defaultGroupNumber)
        {
            var info = new ToleranceInfo { Raw = raw, DynamicGroupNumber = defaultGroupNumber };
            string[] tokens = raw.Trim().Split(new[] { ':' }, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length < 3)
            {
                return info;
            }

            bool fixedRange = tokens[1] == "F";
            info.Method = fixedRange ? "FIXED_RANGE" : "DYNAMIC";
            info.SkipNoToleranceLogic = tokens[2] == "Y";

            if (fixedRange)
            {
                info.DynamicGroupNumber = null;
                if (tokens.Length > 3)
                {
                    info.CoefficientN = ParseCoefficients(tokens[3]);
                }
            }
            else if (tokens.Length > 3)
            {
                if (tokens[3] != "D" && int.TryParse(tokens[3], out int group))
                {
                    info.DynamicGroupNumber = group;
                }
                if (tokens.Length > 4 && tokens[4] != "D")
                {
                    info.CoefficientN = ParseCoefficients(tokens[4]);
                }
            }

            return info;
        }

        private static List<double>? ParseCoefficients(string config)
        {
            var values = new List<double>();
            foreach (string token in config.Trim().Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
                {
                    values.Add(value);
                }
            }
            return values.Count == 0 ? null : values;
        }
    }

    internal sealed class ProfileCandidate
    {
        public string Page = "";
        public bool Exists;
    }

    internal sealed class ProfilePageInfo
    {
        public string Page = "";
        public List<string> Rows = new List<string>();
        public Dictionary<string, string> Info = new Dictionary<string, string>();
        // Bond RICs of the Source Chain and output RICs of the Curve Chain, read from FID 800-813 of every chain page.
        public List<string> SourceRics = new List<string>();
        public List<string> CurveRics = new List<string>();
    }

    internal sealed class Curve
    {
        public string Type = "";
        public string Pattern = "";
        public string ControlPage = "";
        public int Row;
        public string RawLine = "";
        public string? Rating;
        public string? Sector;
        // Tokens without a label, for example the swap curve column on control pages.
        public List<string> PlainTokens = new List<string>();
        public CurveSettings Settings = new CurveSettings();
        public string TargetChain = "";
        public string ProfileSource = "";
        public bool HasProfilePage;
        public string? ProfilePage;
        public List<ProfileCandidate> ProfileCandidates = new List<ProfileCandidate>();
        public ProfilePageInfo? Profile;
    }

    internal sealed class ControlPage
    {
        public string Page = "";
        public int Index;
        public string Title = "";
        public string? ColumnHeader;
        public int CurveCount;
    }

    internal sealed class MasterCurve
    {
        public string Name = "";
        public string Tile = "";
        public string TilePage = "";
        public int Row;
        public string RawLine = "";
        public int? Pl;
        public bool CrossoverRatingCheck;
        public CurveSettings Settings = new CurveSettings();
        public string ControlPageName = "";
        public bool HasControlPage;
        public List<ControlPage> ControlPages = new List<ControlPage>();
        public List<Curve> Curves = new List<Curve>();
    }

    internal sealed class TilePageInfo
    {
        public string Page = "";
        public string Status = "";
        public bool HasData;
        public int MasterCount;
    }

    internal sealed class TileInfo
    {
        public string Name = "";
        public bool Found;
        public string? Error;
        public string? RefCount;
        public string? NextLr;
        public List<TilePageInfo> Pages = new List<TilePageInfo>();
    }

    internal sealed class SovycCurve
    {
        public string Page = "";
        public int Row;
        public string RawLine = "";
        public Dictionary<string, string> Info = new Dictionary<string, string>();
        public List<string> TargetRics = new List<string>();
        public List<string> SourceRics = new List<string>();
        public List<string> ZeroCurveRics = new List<string>();
    }

    internal sealed class SovycReport
    {
        public DateTime GeneratedAtUtc;
        public string Feed = "";
        public string AdsHost = "";
        public string Tile = "";
        public string? TileError;
        public int CurveCount;
        public List<TilePageInfo> Pages = new List<TilePageInfo>();
        public List<SovycCurve> Curves = new List<SovycCurve>();
    }

    internal sealed class Report
    {
        public DateTime GeneratedAtUtc;
        public string Feed = "";
        public string AdsHost = "";
        public int MasterCurveCount;
        public int CurveCount;
        public int CurvesWithProfilePage;
        public List<TileInfo> Tiles = new List<TileInfo>();
        public List<MasterCurve> MasterCurves = new List<MasterCurve>();
    }
}
