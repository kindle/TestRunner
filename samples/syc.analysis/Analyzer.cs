using System.Diagnostics;
using System.Text.RegularExpressions;

namespace syc.analysis
{
    // Walks the SYC tile pages, master curves, X control pages and curve profile (BMK) pages through ADS.
    internal sealed class Analyzer
    {
        private const int RowCount = 25;
        private const int FirstRowFid = 315;
        private const int RefCountFid = 239;
        private const int NextLrFid = 238;
        private const int FirstLinkFid = 240;
        private const int LongNextLrFid = 815;
        private const int FirstLongLinkFid = 800;
        private const int MaxControlPages = 100;
        private const int MaxChainPages = 100;
        private const int ProgressIntervalMs = 2000;

        private static readonly int[] RowFids = Enumerable.Range(FirstRowFid, RowCount).ToArray();
        private static readonly int[] TileFids = new[] { NextLrFid, RefCountFid, LongNextLrFid }
            .Concat(Enumerable.Range(FirstLinkFid, 14))
            .Concat(Enumerable.Range(FirstLongLinkFid, 14))
            .ToArray();
        private static readonly int[] ChainFids = Enumerable.Range(FirstLongLinkFid, 14).ToArray();
        private static readonly Regex InfoLine = new Regex(@"^\s*([A-Za-z][A-Za-z ]*?)\s*:\s*(\S.*)$", RegexOptions.Compiled);
        // Tenor table rows repeat on the profile page, so they are only kept in Rows.
        private static readonly string[] TableLabels = { "Profile", "Bond Used", "Bond Removed", "Crossover Spread" };

        private readonly string feed;
        private readonly SycConfig config;
        private readonly Action<string> log;
        private readonly Dictionary<string, RicRecord> pages = new Dictionary<string, RicRecord>();
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private long lastProgressMs = -ProgressIntervalMs;

        public Analyzer(string feed, SycConfig config, Action<string> log)
        {
            this.feed = feed;
            this.config = config;
            this.log = log;
        }

        public Report Run(IEnumerable<string> tiles)
        {
            var report = new Report { GeneratedAtUtc = DateTime.UtcNow, Feed = feed, AdsHost = RTC.AdsHost };
            log("Start SYC analysis on feed " + feed + " (ADS " + report.AdsHost + ")");

            foreach (string tile in tiles)
            {
                log("Tile " + tile + ": reading");
                TileInfo info = ReadTile(tile, report.MasterCurves);
                report.Tiles.Add(info);
                log("Tile " + tile + ": " + (info.Found ? info.Pages.Count + " link pages, " + info.Pages.Count(p => p.HasData) + " with data" : "not loaded " + info.Error)
                    + " | master curves loaded so far " + report.MasterCurves.Count);
            }

            ReadControlPages(report.MasterCurves);
            ReadProfilePages(report.MasterCurves);

            report.MasterCurveCount = report.MasterCurves.Count;
            report.CurveCount = report.MasterCurves.Sum(m => m.Curves.Count);
            report.CurvesWithProfilePage = report.MasterCurves.Sum(m => m.Curves.Count(c => c.HasProfilePage));
            log("Done: " + report.MasterCurveCount + " master curves, " + report.CurveCount + " curves, "
                + report.CurvesWithProfilePage + " with profile page");
            return report;
        }

        // SOVYC has no profile page: the tile lists SOVYCCRV pages whose rows are "target chain, source chain, zero curve, currency".
        public SovycReport RunSovyc(string tile)
        {
            var report = new SovycReport { GeneratedAtUtc = DateTime.UtcNow, Feed = feed, AdsHost = RTC.AdsHost, Tile = tile };
            log("Start SOVYC analysis on feed " + feed + " (ADS " + report.AdsHost + ")");

            RicRecord record = RTC.ReadRics(feed, new[] { tile }, ChainFids)[tile];
            if (record.Status != RecordStatus.Found)
            {
                report.TileError = record.Status + " " + record.StatusText;
                log("Tile " + tile + ": not loaded " + report.TileError);
                return report;
            }

            List<string> links = ChainFids
                .Select(fid => record.Fields.TryGetValue(fid, out string? link) ? link.Trim() : "")
                .Where(link => link != "")
                .ToList();
            log("Tile " + tile + ": " + links.Count + " link pages");

            Dictionary<string, RicRecord> linked = ReadPages(links, page => "Tile " + tile + " | link page " + page);
            foreach (string link in links)
            {
                string[]? rows = Rows(linked[link]);
                var page = new TilePageInfo { Page = link, Status = linked[link].Status.ToString(), HasData = rows != null };
                report.Pages.Add(page);
                for (int i = 1; rows != null && i < rows.Length; i++)
                {
                    string[] tokens = rows[i].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (tokens.Length < 4)
                    {
                        continue;
                    }

                    report.Curves.Add(new SovycCurve
                    {
                        Page = link,
                        Row = i + 1,
                        RawLine = rows[i].Trim(),
                        Info = new Dictionary<string, string>
                        {
                            ["Target Source Chain"] = tokens[0],
                            ["Source Chain"] = tokens[1],
                            ["Zero Curve"] = tokens[2],
                            ["Currency"] = tokens[3]
                        }
                    });
                    page.MasterCount++;
                }
            }

            Dictionary<string, List<string>> rics = ReadChainRics(
                report.Curves.SelectMany(c => new[] { c.Info["Target Source Chain"], c.Info["Source Chain"], c.Info["Zero Curve"] }));
            foreach (SovycCurve curve in report.Curves)
            {
                curve.TargetRics = rics[curve.Info["Target Source Chain"]];
                curve.SourceRics = rics[curve.Info["Source Chain"]];
                curve.ZeroCurveRics = rics[curve.Info["Zero Curve"]];
            }

            report.CurveCount = report.Curves.Count;
            log("Done: " + report.Pages.Count + " pages, " + report.CurveCount + " curves");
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

        private TileInfo ReadTile(string name, List<MasterCurve> masters)
        {
            var tile = new TileInfo { Name = name };
            RicRecord record = RTC.ReadRics(feed, new[] { name }, TileFids)[name];
            if (record.Status != RecordStatus.Found)
            {
                tile.Error = record.Status + " " + record.StatusText;
                return tile;
            }

            tile.Found = true;
            record.Fields.TryGetValue(RefCountFid, out string? refCountText);
            tile.RefCount = refCountText?.Trim();
            bool longLinks = record.Fields.ContainsKey(LongNextLrFid);
            tile.NextLr = (record.Fields.TryGetValue(longLinks ? LongNextLrFid : NextLrFid, out string? next) ? next : "").Trim();

            // Same link rule as SYC CTileHandlerClass: REF_COUNT % 15 links, LONGLINK when LONGNEXTLR exists.
            if (!double.TryParse(tile.RefCount, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double refCount))
            {
                tile.Error = "REF_COUNT is missing or not numeric.";
                return tile;
            }

            int linkCount = (int)refCount % 15;
            int firstLinkFid = longLinks ? FirstLongLinkFid : FirstLinkFid;
            List<string> links = Enumerable.Range(0, linkCount)
                .Select(i => record.Fields.TryGetValue(firstLinkFid + i, out string? link) ? link.Trim() : "")
                .Where(link => link != "")
                .ToList();

            Dictionary<string, RicRecord> linked = ReadPages(links, page => "Tile " + name + " | link page " + page);
            foreach (string link in links)
            {
                string[]? rows = Rows(linked[link]);
                var page = new TilePageInfo { Page = link, Status = linked[link].Status.ToString(), HasData = rows != null };
                tile.Pages.Add(page);
                if (rows == null)
                {
                    continue;
                }

                for (int i = 0; i < rows.Length; i++)
                {
                    string line = rows[i].Trim();
                    if (line == "" || line.Contains(name))
                    {
                        continue;
                    }

                    masters.Add(ParseMaster(name, link, i + 1, line));
                    page.MasterCount++;
                }
            }

            return tile;
        }

        private MasterCurve ParseMaster(string tile, string page, int row, string line)
        {
            string[] tokens = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var master = new MasterCurve
            {
                Name = tokens[0],
                Tile = tile,
                TilePage = page,
                Row = row,
                RawLine = line,
                CrossoverRatingCheck = config.Crossover.ContainsKey(tokens[0]),
                ControlPageName = "X" + tokens[0]
            };
            master.Settings.Apply(tokens, 1, true, config.DefaultToleranceDynamicGroupNumber, out int? pl);
            master.Pl = pl ?? config.NumberOfControlPages;
            return master;
        }

        // X<name>, X<name>1, X<name>2 ... until a page is missing, like SYC AddPages (SYC itself stops at PL pages).
        private void ReadControlPages(List<MasterCurve> masters)
        {
            var found = new Dictionary<string, List<(string Page, string[] Rows)>>();
            List<string> active = masters.Select(m => m.Name).Distinct().ToList();
            foreach (string name in active)
            {
                found[name] = new List<(string, string[])>();
            }

            for (int index = 0; active.Count > 0 && index < MaxControlPages; index++)
            {
                int level = index;
                int pagesFound = found.Values.Sum(list => list.Count);
                Dictionary<string, string> masterOfPage = active.ToDictionary(name => ControlPageName(name, level));
                Dictionary<string, RicRecord> read = ReadPages(masterOfPage.Keys,
                    page => "Control pages level " + level + " | master curve " + masterOfPage[page] + " | X page " + page
                        + " | X pages found so far " + pagesFound);
                var next = new List<string>();
                foreach (string name in active)
                {
                    string page = ControlPageName(name, index);
                    string[]? rows = Rows(read[page]);
                    if (rows != null)
                    {
                        found[name].Add((page, rows));
                        next.Add(name);
                    }
                }
                log("Control pages level " + level + ": " + next.Count + " of " + active.Count + " masters have a page, "
                    + (active.Count - next.Count) + " finished");
                active = next;
            }

            foreach (MasterCurve master in masters)
            {
                for (int index = 0; index < found[master.Name].Count; index++)
                {
                    (string page, string[] rows) = found[master.Name][index];
                    List<Curve> curves = ParseCurves(master, page, rows);
                    master.ControlPages.Add(new ControlPage
                    {
                        Page = page,
                        Index = index,
                        Title = rows[0].Trim(),
                        ColumnHeader = rows[1].Trim() != "" && rows[1][0] != '#' ? rows[1].Trim() : null,
                        CurveCount = curves.Count
                    });
                    master.Curves.AddRange(curves);
                }
                master.HasControlPage = master.ControlPages.Count > 0;
            }
        }

        private static string ControlPageName(string master, int index)
        {
            return "X" + master + (index == 0 ? "" : index.ToString());
        }

        private List<Curve> ParseCurves(MasterCurve master, string page, string[] rows)
        {
            var curves = new List<Curve>();
            string type = Regex.IsMatch(rows[0], "^.*ISSUER.*$", RegexOptions.IgnoreCase) ? "ISSUER" : "CREDIT";
            config.Crossover.TryGetValue(master.Name, out CrossoverConfig? crossover);

            for (int i = 1; i < rows.Length; i++)
            {
                string line = rows[i];
                if (line.Trim() == "" || line[0] != '#')
                {
                    continue;
                }

                string[] tokens = line.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                string pattern = tokens[0].Replace("\t", "").Replace("\r", "").Replace("\n", "");
                var curve = new Curve
                {
                    Type = type,
                    Pattern = pattern,
                    ControlPage = page,
                    Row = i + 1,
                    RawLine = line.Trim(),
                    PlainTokens = tokens.Skip(1).Where(token => !token.Contains(":")).ToList(),
                    Settings = master.Settings.Clone()
                };
                curve.Settings.Apply(tokens, 1, false, config.DefaultToleranceDynamicGroupNumber, out _);

                string rating = "";
                string sector = "";
                if (crossover != null)
                {
                    SplitRatingAndSector(pattern, crossover, out rating, out sector);
                    curve.Rating = rating;
                    curve.Sector = sector;
                }

                NameProfileAndChain(curve, crossover, rating, sector);
                curves.Add(curve);
            }

            return curves;
        }

        // Port of SYCConfigPageClass.GetRatingAndSector.
        private static void SplitRatingAndSector(string pattern, CrossoverConfig crossover, out string rating, out string sector)
        {
            try
            {
                string name = pattern;
                if (crossover.Prefix != "")
                {
                    int start = name.IndexOf(crossover.Prefix, StringComparison.Ordinal);
                    name = name.Substring(0, start) + name.Substring(start + crossover.Prefix.Length);
                }
                if (crossover.Suffix != "")
                {
                    int start = name.LastIndexOf(crossover.Suffix, StringComparison.Ordinal);
                    name = name.Substring(0, start) + name.Substring(start + crossover.Suffix.Length);
                }

                int extractStart = name.IndexOf(crossover.Extract, StringComparison.Ordinal);
                int extractEnd = extractStart + crossover.Extract.Length;
                rating = name.Substring(1, extractStart - 1);
                sector = name.Substring(extractEnd, name.Length - extractEnd - 1);
                if (sector.Length > 3 && !sector.Contains("BOND") && sector.Substring(0, 1) != "X")
                {
                    sector = sector.Substring(0, 3);
                }
            }
            catch (ArgumentOutOfRangeException)
            {
                rating = "";
                sector = "";
            }
        }

        // Ports of SYCCurveInformation.SendProfilePage and CSYCThreadClass.GetTargetCurveName.
        private void NameProfileAndChain(Curve curve, CrossoverConfig? crossover, string rating, string sector)
        {
            string pattern = curve.Pattern;
            var candidates = new List<string>();

            if (config.ProfilePageMapping.TryGetValue(pattern, out string? mapped))
            {
                curve.ProfileSource = "SYCEnum.xml";
                candidates.Add(mapped);
            }
            else if (crossover != null)
            {
                curve.ProfileSource = "crossover rating";
                bool bondSector = sector == "" || sector.Contains("BOND");
                string stem = crossover.Prefix + rating + crossover.Extract + (bondSector ? "" : sector) + crossover.Suffix;
                string x = bondSector && pattern.Contains("XBONDS") ? "X" : "";
                candidates.Add(stem + x + "BMK");
                candidates.Add(stem + x + "BONDSBMK");
            }
            else
            {
                curve.ProfileSource = "default";
                if (pattern.Length > 2)
                {
                    candidates.Add(pattern.Substring(1, pattern.Length - 2) + "BMK");
                }
            }

            curve.ProfileCandidates = candidates.Distinct().Select(page => new ProfileCandidate { Page = page }).ToList();

            if (config.ChainMapping.TryGetValue(pattern, out string? chain))
            {
                curve.TargetChain = chain;
            }
            else if (crossover != null)
            {
                bool bondSector = sector == "" || sector.Contains("BOND");
                curve.TargetChain = "0#" + crossover.Prefix + rating + crossover.Extract + (bondSector ? "" : sector) + crossover.Suffix + "BMK=";
            }
            else if (pattern.Length > 1)
            {
                curve.TargetChain = "0" + pattern.Substring(0, pattern.Length - 1) + "BMK=";
            }
        }

        private void ReadProfilePages(List<MasterCurve> masters)
        {
            List<Curve> curves = masters.SelectMany(m => m.Curves).ToList();
            var owner = new Dictionary<string, string>();
            foreach (MasterCurve master in masters)
            {
                foreach (Curve curve in master.Curves)
                {
                    foreach (ProfileCandidate candidate in curve.ProfileCandidates)
                    {
                        if (!owner.ContainsKey(candidate.Page))
                        {
                            owner[candidate.Page] = "master curve " + master.Name + " | X page " + curve.ControlPage + " | curve " + curve.Pattern;
                        }
                    }
                }
            }

            log("Profile pages: reading " + owner.Count + " pages for " + curves.Count + " curves");
            Dictionary<string, RicRecord> read = ReadPages(owner.Keys, page => "Profile pages | " + owner[page] + " | profile page " + page);

            foreach (Curve curve in curves)
            {
                foreach (ProfileCandidate candidate in curve.ProfileCandidates)
                {
                    candidate.Exists = Rows(read[candidate.Page]) != null;
                }

                ProfileCandidate? profile = curve.ProfileCandidates.FirstOrDefault(c => c.Exists);
                curve.HasProfilePage = profile != null;
                if (profile != null)
                {
                    curve.ProfilePage = profile.Page;
                    curve.Profile = ParseProfile(profile.Page, Rows(read[profile.Page])!);
                }
            }

            ReadChains(curves.Select(c => c.Profile).Where(p => p != null)!);
        }

        private void ReadChains(IEnumerable<ProfilePageInfo> profiles)
        {
            List<ProfilePageInfo> withProfile = profiles.Distinct().ToList();
            Dictionary<string, List<string>> rics = ReadChainRics(
                withProfile.SelectMany(p => new[] { ChainName(p, "Source Chain"), ChainName(p, "Curve Chain") }));

            foreach (ProfilePageInfo profile in withProfile)
            {
                profile.SourceRics = rics.TryGetValue(ChainName(profile, "Source Chain"), out List<string>? source) ? new List<string>(source) : new List<string>();
                profile.CurveRics = rics.TryGetValue(ChainName(profile, "Curve Chain"), out List<string>? output) ? new List<string>(output) : new List<string>();
            }
        }

        // Chain 0#NAME is followed by 1#NAME, 2#NAME ... until a page has no RIC in FID 800-813.
        private Dictionary<string, List<string>> ReadChainRics(IEnumerable<string> chains)
        {
            var rics = new Dictionary<string, List<string>>();
            foreach (string name in chains.Where(n => n != ""))
            {
                rics[name] = new List<string>();
            }

            List<string> active = rics.Keys.ToList();
            for (int level = 0; active.Count > 0 && level < MaxChainPages; level++)
            {
                int current = level;
                Dictionary<string, string> chainOfPage = active.ToDictionary(name => ChainPageName(name, current));
                Dictionary<string, RicRecord> read = RTC.ReadRics(feed, chainOfPage.Keys.ToArray(), ChainFids,
                    Reporter(page => "Chain pages level " + current + " | chain " + chainOfPage[page] + " | page " + page));
                var next = new List<string>();
                foreach (string name in active)
                {
                    RicRecord record = read[ChainPageName(name, level)];
                    List<string> found = record.Status != RecordStatus.Found ? new List<string>() : ChainFids
                        .Select(fid => record.Fields.TryGetValue(fid, out string? value) ? value.Trim() : "")
                        .Where(value => value != "")
                        .ToList();
                    if (found.Count > 0)
                    {
                        rics[name].AddRange(found);
                        if (name.StartsWith("0#", StringComparison.Ordinal))
                        {
                            next.Add(name);
                        }
                    }
                }
                log("Chain pages level " + level + ": " + next.Count + " of " + active.Count + " chains have a page");
                active = next;
            }

            return rics;
        }

        private static string ChainName(ProfilePageInfo profile, string label)
        {
            return profile.Info.TryGetValue(label, out string? value)
                ? value.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? ""
                : "";
        }

        private static string ChainPageName(string chain, int level)
        {
            return level == 0 ? chain : level + chain.Substring(1);
        }

        private static ProfilePageInfo ParseProfile(string page, string[] rows)
        {
            var profile = new ProfilePageInfo { Page = page };
            foreach (string row in rows)
            {
                if (row.Trim() == "")
                {
                    continue;
                }

                profile.Rows.Add(row);
                Match match = InfoLine.Match(row);
                if (match.Success && !TableLabels.Contains(match.Groups[1].Value))
                {
                    profile.Info[match.Groups[1].Value] = match.Groups[2].Value.Trim();
                }
            }
            return profile;
        }

        private Dictionary<string, RicRecord> ReadPages(IEnumerable<string> names, Func<string, string> describe)
        {
            string[] wanted = names.Distinct().ToArray();
            string[] missing = wanted.Where(name => !pages.ContainsKey(name)).ToArray();
            if (missing.Length > 0)
            {
                foreach (KeyValuePair<string, RicRecord> read in RTC.ReadRics(feed, missing, RowFids, Reporter(describe)))
                {
                    pages[read.Key] = read.Value;
                }
            }
            return wanted.ToDictionary(name => name, name => pages[name]);
        }

        // Null when the page is missing or has no data below its title row.
        private static string[]? Rows(RicRecord record)
        {
            if (record.Status != RecordStatus.Found)
            {
                return null;
            }

            string[] rows = RowFids
                .Select(fid => record.Fields.TryGetValue(fid, out string? value) ? value.TrimEnd() : "")
                .ToArray();
            return rows.Skip(1).Any(row => row.Trim() != "") ? rows : null;
        }
    }
}
