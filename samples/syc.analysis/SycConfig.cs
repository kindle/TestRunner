using System.Xml.Linq;

namespace syc.analysis
{
    internal sealed class CrossoverConfig
    {
        public string Prefix = "";
        public string Extract = "";
        public string Suffix = "";
    }

    // The SYC settings that decide curve profile pages: SYCEnum.xml mappings and SYCconfig.xml crossover rating check.
    internal sealed class SycConfig
    {
        public Dictionary<string, string> ProfilePageMapping { get; } = new Dictionary<string, string>();
        public Dictionary<string, string> ChainMapping { get; } = new Dictionary<string, string>();
        public Dictionary<string, CrossoverConfig> Crossover { get; } = new Dictionary<string, CrossoverConfig>();
        public int DefaultToleranceDynamicGroupNumber { get; private set; } = 5;
        public int NumberOfControlPages { get; private set; } = 1;

        public static SycConfig Load(string directory)
        {
            var config = new SycConfig();

            XDocument enums = XDocument.Load(Path.Combine(directory, "SYCEnum.xml"));
            LoadMapping(enums, "CurveInputOutputProfilePageNameMapping", config.ProfilePageMapping);
            LoadMapping(enums, "CurveInputOutputChainNameMapping", config.ChainMapping);

            XDocument settings = XDocument.Load(Path.Combine(directory, "SYCconfig.xml"));
            foreach (XElement entry in settings.Descendants("Crossover_Rating_Check").Elements("Config"))
            {
                var crossover = new CrossoverConfig
                {
                    Prefix = (string?)entry.Element("PrefixKeyword") ?? "",
                    Extract = (string?)entry.Element("ExtractKeyword") ?? "",
                    Suffix = (string?)entry.Element("SuffixKeyword") ?? ""
                };
                foreach (string curve in ((string?)entry.Element("Curves") ?? "").Split(','))
                {
                    if (curve.Trim() != "")
                    {
                        config.Crossover[curve.Trim()] = crossover;
                    }
                }
            }

            config.DefaultToleranceDynamicGroupNumber = ReadInt(settings, "DefaultToleranceDynamicGroupNum", config.DefaultToleranceDynamicGroupNumber);
            config.NumberOfControlPages = ReadInt(settings, "NumberOfControlPages", config.NumberOfControlPages);
            return config;
        }

        private static void LoadMapping(XDocument document, string section, Dictionary<string, string> target)
        {
            foreach (XElement value in document.Descendants(section).Elements("value"))
            {
                string text = value.Value.Trim();
                int separator = text.IndexOf('=');
                if (separator > 0)
                {
                    string key = text.Substring(0, separator);
                    if (!target.ContainsKey(key))
                    {
                        target[key] = text.Substring(separator + 1);
                    }
                }
            }
        }

        private static int ReadInt(XDocument document, string name, int fallback)
        {
            string? text = (string?)document.Descendants(name).FirstOrDefault();
            return int.TryParse(text, out int value) ? value : fallback;
        }
    }
}
