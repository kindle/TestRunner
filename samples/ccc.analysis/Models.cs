namespace ccc.analysis
{
    internal sealed class SourceChain
    {
        public SourceChain(string name, string configChain)
        {
            Name = name;
            ConfigChain = configChain;
        }

        // Curve chain such as 0#CDSCURVES and the config pages that describe its curves such as XCDSCURVES, XCDSCURVES1 ...
        public string Name { get; }
        public string ConfigChain { get; }
    }

    internal sealed class ChainItem
    {
        public ChainItem(string ric, string page, int fid)
        {
            Ric = ric;
            Page = page;
            Fid = fid;
        }

        public string Ric { get; }
        public string Page { get; }
        public int Fid { get; }
    }

    internal sealed class CccReport
    {
        public DateTime GeneratedAtUtc { get; set; }
        public string Feed { get; set; } = "";
        public string AdsHost { get; set; } = "";
        public List<ChainInfo> Chains { get; } = new List<ChainInfo>();
        public int CurveCount { get; set; }
        public int CurvesWithConfig { get; set; }
        public int CurvesWithOutputRics { get; set; }
        public List<CccCurve> Curves { get; } = new List<CccCurve>();
    }

    internal sealed class ChainInfo
    {
        public string Name { get; set; } = "";
        public string ConfigChain { get; set; } = "";
        public int PageCount { get; set; }
        public int CurveCount { get; set; }
        public int ConfigPageCount { get; set; }
        public int ConfigRowCount { get; set; }
    }

    internal sealed class CccCurve
    {
        public string Name { get; set; } = "";
        public string SourceChain { get; set; } = "";
        public string SourcePage { get; set; } = "";
        public int SourceFid { get; set; }
        public CurveConfig? Config { get; set; }
        public int OutputRicCount { get; set; }
        public List<string> OutputRics { get; set; } = new List<string>();
    }

    // One row of an X config page, for example "#BSVSCDC=   Y:3:2   CDSC   75".
    internal sealed class CurveConfig
    {
        public string Page { get; set; } = "";
        public int Row { get; set; }
        public int Fid { get; set; }
        public string RawLine { get; set; } = "";
        public List<string> Tokens { get; set; } = new List<string>();
    }
}
