using System.Diagnostics;

namespace ccc.analysis
{
    // Walks the CCC source chains (0#CDSCURVES, 0#CDS2CURVES), their X config pages and the output chain of every curve through ADS.
    internal sealed class Analyzer
    {
        private const int RowCount = 25;
        private const int FirstRowFid = 315;
        private const int FirstLongLinkFid = 800;
        private const int LongLinkCount = 14;
        private const int NextPageFid = 815;
        private const int MaxPages = 200;
        private const int ProgressIntervalMs = 2000;

        private static readonly int[] RowFids = Enumerable.Range(FirstRowFid, RowCount).ToArray();
        private static readonly int[] ChainFids = Enumerable.Range(FirstLongLinkFid, LongLinkCount).ToArray();
        private static readonly int[] ChainReadFids = ChainFids.Concat(new[] { NextPageFid }).ToArray();

        private readonly string feed;
        private readonly Action<string> log;
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private long lastProgressMs = -ProgressIntervalMs;

        public Analyzer(string feed, Action<string> log)
        {
            this.feed = feed;
            this.log = log;
        }

        public CccReport Run(IReadOnlyList<SourceChain> sources)
        {
            var report = new CccReport { GeneratedAtUtc = DateTime.UtcNow, Feed = feed, AdsHost = RTC.AdsHost };
            log("Start CCC analysis on feed " + feed + " (ADS " + report.AdsHost + ")");

            Dictionary<string, List<ChainItem>> sourceItems = ReadChains(sources.Select(s => s.Name));
            Dictionary<string, List<(string Page, int Row, int Fid, string Line)>> configRows = ReadConfigRows(sources);

            foreach (SourceChain source in sources)
            {
                List<ChainItem> items = sourceItems[source.Name];
                // Config rows are keyed by the curve name without its chain level, "0#BSVSCDC=" -> "#BSVSCDC=".
                var configs = new Dictionary<string, CurveConfig>();
                foreach ((string page, int row, int fid, string line) in configRows[source.ConfigChain])
                {
                    string[] tokens = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    configs[tokens[0]] = new CurveConfig { Page = page, Row = row, Fid = fid, RawLine = line, Tokens = tokens.Skip(1).ToList() };
                }

                report.Chains.Add(new ChainInfo
                {
                    Name = source.Name,
                    ConfigChain = source.ConfigChain,
                    PageCount = items.Select(i => i.Page).Distinct().Count(),
                    CurveCount = items.Count,
                    ConfigPageCount = configRows[source.ConfigChain].Select(r => r.Page).Distinct().Count(),
                    ConfigRowCount = configs.Count
                });
                log("Chain " + source.Name + ": " + items.Count + " curves, " + configs.Count + " config rows in " + source.ConfigChain);

                foreach (ChainItem item in items)
                {
                    configs.TryGetValue(item.Ric.Substring(item.Ric.IndexOf('#')), out CurveConfig? config);
                    report.Curves.Add(new CccCurve
                    {
                        Name = item.Ric,
                        SourceChain = source.Name,
                        SourcePage = item.Page,
                        SourceFid = item.Fid,
                        Config = config
                    });
                }
            }

            Dictionary<string, List<ChainItem>> outputItems = ReadChains(report.Curves.Select(c => c.Name));
            foreach (CccCurve curve in report.Curves)
            {
                curve.OutputRics = outputItems[curve.Name].Select(i => i.Ric).ToList();
                curve.OutputRicCount = curve.OutputRics.Count;
            }

            report.Curves.Sort((a, b) =>
            {
                int byName = string.CompareOrdinal(a.Name, b.Name);
                return byName != 0 ? byName : string.CompareOrdinal(a.SourceChain, b.SourceChain);
            });
            report.CurveCount = report.Curves.Count;
            report.CurvesWithConfig = report.Curves.Count(c => c.Config != null);
            report.CurvesWithOutputRics = report.Curves.Count(c => c.OutputRicCount > 0);
            log("Done: " + report.CurveCount + " curves, " + report.CurvesWithConfig + " with config, "
                + report.CurvesWithOutputRics + " with output rics");
            return report;
        }

        // Throttled state line: the RIC being answered, how many are loaded and how many are still pending.
        private Action<string, int, int> Reporter(Func<string, string> describe)
        {
            return (ric, answered, total) =>
            {
                long now = clock.ElapsedMilliseconds;
                if (answered == total || now - lastProgressMs >= ProgressIntervalMs)
                {
                    lastProgressMs = now;
                    log(describe(ric) + " | loaded " + answered + "/" + total + " | pending " + (total - answered));
                }
            };
        }

        // Starts at the chain name (0#NAME) and follows the page named in FID 815 of each page, because the next page
        // name is not a plain counter (for example 19#NAME is followed by 1A#NAME). It stops when FID 815 is empty.
        private Dictionary<string, List<ChainItem>> ReadChains(IEnumerable<string> chains)
        {
            var items = new Dictionary<string, List<ChainItem>>();
            var visited = new Dictionary<string, HashSet<string>>();
            var currentPage = new Dictionary<string, string>();
            foreach (string name in chains.Where(n => n != ""))
            {
                items[name] = new List<ChainItem>();
                visited[name] = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                currentPage[name] = name;
            }

            List<string> active = items.Keys.ToList();
            for (int level = 0; active.Count > 0 && level < MaxPages; level++)
            {
                int current = level;
                Dictionary<string, string> chainOfPage = active.ToDictionary(name => currentPage[name]);
                Dictionary<string, RicRecord> read = RTC.ReadRics(feed, chainOfPage.Keys.ToArray(), ChainReadFids,
                    Reporter(page => "Chain pages level " + current + " | chain " + chainOfPage[page] + " | page " + page));
                var next = new List<string>();
                foreach (string name in active)
                {
                    string page = currentPage[name];
                    visited[name].Add(page);
                    RicRecord record = read[page];
                    if (record.Status != RecordStatus.Found)
                    {
                        continue;
                    }

                    items[name].AddRange(ChainFids
                        .Select(fid => new ChainItem(record.Fields.TryGetValue(fid, out string? value) ? value.Trim() : "", page, fid))
                        .Where(item => item.Ric != ""));

                    string link = record.Fields.TryGetValue(NextPageFid, out string? nextPage) ? nextPage.Trim() : "";
                    if (link != "" && !visited[name].Contains(link))
                    {
                        currentPage[name] = link;
                        next.Add(name);
                    }
                }
                log("Chain pages level " + level + ": " + next.Count + " of " + active.Count + " chains have a next page");
                active = next;
            }

            return items;
        }

        // X<chain>, X<chain>1, X<chain>2 ... until a page is missing or has no rows below its title row.
        private Dictionary<string, List<(string Page, int Row, int Fid, string Line)>> ReadConfigRows(IEnumerable<SourceChain> sources)
        {
            var rows = new Dictionary<string, List<(string, int, int, string)>>();
            foreach (SourceChain source in sources)
            {
                rows[source.ConfigChain] = new List<(string, int, int, string)>();
            }

            List<string> active = rows.Keys.ToList();
            for (int index = 0; active.Count > 0 && index < MaxPages; index++)
            {
                int level = index;
                Dictionary<string, string> chainOfPage = active.ToDictionary(name => name + (level == 0 ? "" : level.ToString()));
                Dictionary<string, RicRecord> read = RTC.ReadRics(feed, chainOfPage.Keys.ToArray(), RowFids,
                    Reporter(page => "Config pages level " + level + " | config chain " + chainOfPage[page] + " | page " + page));
                var next = new List<string>();
                foreach (string name in active)
                {
                    string page = name + (index == 0 ? "" : index.ToString());
                    RicRecord record = read[page];
                    if (record.Status != RecordStatus.Found)
                    {
                        continue;
                    }

                    // The first row is the page title.
                    var pageRows = new List<(string, int, int, string)>();
                    for (int i = 1; i < RowFids.Length; i++)
                    {
                        string line = record.Fields.TryGetValue(RowFids[i], out string? value) ? value.Trim() : "";
                        if (line.StartsWith("#", StringComparison.Ordinal))
                        {
                            pageRows.Add((page, i + 1, RowFids[i], line));
                        }
                    }

                    if (pageRows.Count > 0)
                    {
                        rows[name].AddRange(pageRows);
                        next.Add(name);
                    }
                }
                log("Config pages level " + level + ": " + next.Count + " of " + active.Count + " config chains have a page");
                active = next;
            }

            return rows;
        }
    }
}
