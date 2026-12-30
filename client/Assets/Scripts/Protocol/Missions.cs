using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace ExaltedSanctum.Protocol
{
    public sealed class MissionCond
    {
        public string Type = "", Target = "", Display = "";
        public int Amount;
        public int Min, Max;
    }

    public sealed class MissionReward
    {
        public string Item = "";
        public int Amount = 1;
    }

    public sealed class MissionDef
    {
        public int Season, Id;
        public string Name = "", Desc = "";
        public int IntervalHours;
        public int Bxp;
        public bool Seasonal;
        public List<MissionCond> Conds { get; } = new List<MissionCond>();
        public List<MissionReward> Rewards { get; } = new List<MissionReward>();
        public bool Repeatable { get { return IntervalHours > 0; } }
    }

    public sealed class MissionSeason
    {
        public int Id;
        public string Name = "", Tree = "", Active = "never";
        public List<MissionDef> Missions { get; } = new List<MissionDef>();
    }

    public sealed class MissionTable
    {
        public const int MaxConds = 4;
        public List<MissionSeason> Seasons { get; } = new List<MissionSeason>();

        public static MissionTable Parse(XElement root)
        {
            var t = new MissionTable();
            if (root == null) return t;
            foreach (var s in root.Elements("Season"))
            {
                var season = new MissionSeason
                {
                    Id = (int)s.Attribute("id"),
                    Name = (string)s.Attribute("name") ?? "",
                    Tree = (string)s.Attribute("tree") ?? "",
                    Active = (string)s.Attribute("active") ?? "never",
                };
                foreach (var m in s.Elements("Mission"))
                {
                    var def = new MissionDef
                    {
                        Season = season.Id,
                        Id = (int)m.Attribute("id"),
                        Name = (string)m.Attribute("name") ?? "",
                        Desc = (string)m.Attribute("desc") ?? "",
                        IntervalHours = (int?)m.Attribute("interval") ?? 0,
                        Bxp = (int?)m.Attribute("bxp") ?? 0,
                        Seasonal = (string)m.Attribute("seasonal") == "true",
                    };
                    foreach (var c in m.Elements("Cond").Take(MaxConds))
                        def.Conds.Add(new MissionCond
                        {
                            Type = (string)c.Attribute("type") ?? "",
                            Target = (string)c.Attribute("target") ?? "",
                            Amount = (int?)c.Attribute("amount") ?? 1,
                            Display = (string)c.Attribute("display") ?? "",
                            Min = (int?)c.Attribute("min") ?? 0,
                            Max = (int?)c.Attribute("max") ?? 0,
                        });
                    foreach (var r in m.Elements("Reward"))
                        def.Rewards.Add(new MissionReward { Item = (string)r.Attribute("item") ?? "", Amount = (int?)r.Attribute("amount") ?? 1 });
                    season.Missions.Add(def);
                }
                t.Seasons.Add(season);
            }
            return t;
        }

        public static MissionTable ParseText(string xml) { return Parse(XDocument.Parse(xml).Root); }

        public IEnumerable<MissionDef> All { get { return Seasons.SelectMany(s => s.Missions); } }

        public MissionDef Get(int season, int id) { return All.FirstOrDefault(m => m.Season == season && m.Id == id); }

        public MissionSeason Season(int id) { return Seasons.FirstOrDefault(s => s.Id == id); }
    }

    public sealed class MissionState
    {
        public int Season, Id;
        public int[] Progress = new int[MissionTable.MaxConds];
        public bool Claimed;
        public int ReopenSeconds;

        public bool Complete(MissionDef def)
        {
            if (def == null || Claimed) return false;
            for (int i = 0; i < def.Conds.Count; i++)
                if (Progress[i] < def.Conds[i].Amount) return false;
            return def.Conds.Count > 0;
        }
    }

    public static class MissionText
    {
        public static string Progress(IEnumerable<KeyValuePair<MissionDef, int[]>> moved)
        {
            var sb = new StringBuilder("pool/#prog/");
            bool first = true;
            foreach (var kv in moved)
            {
                if (!first) sb.Append('|');
                first = false;
                sb.Append(kv.Key.Season).Append(',').Append(kv.Key.Id).Append(',');
                sb.Append(string.Join(":", kv.Value.Take(Math.Max(1, kv.Key.Conds.Count)).Select(v => v.ToString(CultureInfo.InvariantCulture)).ToArray()));
            }
            return sb.ToString();
        }

        public static List<KeyValuePair<long, int[]>> ReadProgress(string text)
        {
            var list = new List<KeyValuePair<long, int[]>>();
            if (string.IsNullOrEmpty(text)) return list;
            foreach (var module in text.Split('#'))
            {
                if (!module.StartsWith("prog/", StringComparison.Ordinal)) continue;
                foreach (var m in module.Substring(5).Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var f = m.Split(',');
                    int season, id;
                    if (f.Length < 3 || !int.TryParse(f[0], out season) || !int.TryParse(f[1], out id)) continue;
                    var values = new int[MissionTable.MaxConds];
                    var v = f[2].Split(';')[0].Split(':');
                    for (int i = 0; i < v.Length && i < values.Length; i++) int.TryParse(v[i], out values[i]);
                    list.Add(new KeyValuePair<long, int[]>(Key(season, id), values));
                }
            }
            return list;
        }

        public static long Key(int season, int id) { return ((long)season << 32) | (uint)id; }

        public static string List(IEnumerable<int> openSeasons, IEnumerable<MissionState> states)
        {
            var sb = new StringBuilder("s:").Append(string.Join(",", openSeasons.Select(s => s.ToString(CultureInfo.InvariantCulture)).ToArray()));
            foreach (var s in states)
                sb.Append("|m:").Append(s.Season).Append(',').Append(s.Id).Append(',')
                  .Append(string.Join(":", s.Progress.Select(v => v.ToString(CultureInfo.InvariantCulture)).ToArray()))
                  .Append(',').Append(s.Claimed ? 1 : 0).Append(',').Append(s.ReopenSeconds);
            return sb.ToString();
        }

        public static void ReadList(string text, List<int> openSeasons, List<MissionState> states)
        {
            openSeasons.Clear();
            states.Clear();
            if (string.IsNullOrEmpty(text)) return;
            foreach (var part in text.Split('|'))
            {
                if (part.StartsWith("s:", StringComparison.Ordinal))
                {
                    foreach (var s in part.Substring(2).Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        int id;
                        if (int.TryParse(s, out id)) openSeasons.Add(id);
                    }
                }
                else if (part.StartsWith("m:", StringComparison.Ordinal))
                {
                    var f = part.Substring(2).Split(',');
                    int season, id, reopen;
                    if (f.Length < 5 || !int.TryParse(f[0], out season) || !int.TryParse(f[1], out id)) continue;
                    var st = new MissionState { Season = season, Id = id, Claimed = f[3] == "1" };
                    var v = f[2].Split(':');
                    for (int i = 0; i < v.Length && i < st.Progress.Length; i++) int.TryParse(v[i], out st.Progress[i]);
                    if (int.TryParse(f[4], out reopen)) st.ReopenSeconds = reopen;
                    states.Add(st);
                }
            }
        }

        public static string Interval(int hours)
        {
            if (hours > 0 && hours % 24 == 0) return (hours / 24) + (hours == 24 ? " day" : " days");
            return hours + (hours == 1 ? " hour" : " hours");
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
