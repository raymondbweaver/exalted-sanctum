using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;

namespace ExaltedSanctum.Protocol
{
    public sealed class PassReward
    {
        public string Item = "";
        public int Amount = 1, Gold;
    }

    public sealed class PassMilestone
    {
        public int Number, Cost;
        public List<PassReward> Rewards { get; } = new List<PassReward>();
        public bool Known { get { return Rewards.Count > 0; } }

        public byte Wire { get { return (byte)(Number + 1); } }
    }

    public sealed class PassDef
    {
        public string Id = "", Name = "", Art = "";
        public DateTime End;
        public int Total;
        public List<PassMilestone> Milestones { get; } = new List<PassMilestone>();

        public PassMilestone Get(int number) { return Milestones.FirstOrDefault(m => m.Number == number); }

        public int Reached(int bxp) { return Milestones.Count(m => m.Number > 0 && bxp >= m.Cost); }

        public PassMilestone Next(int bxp) { return Milestones.FirstOrDefault(m => m.Number > 0 && bxp < m.Cost); }

        public int Floor(int bxp)
        {
            int floor = 0;
            foreach (var m in Milestones)
                if (m.Number > 0 && bxp >= m.Cost) floor = Math.Max(floor, m.Cost);
            return floor;
        }

        public int Percent(int bxp) { return Total <= 0 ? 0 : (Reached(bxp) * 100 + Total - 1) / Total; }

        public bool Claimable(PassMilestone m, int bxp, ICollection<int> claimed) { return m.Known && bxp >= m.Cost && !claimed.Contains(m.Number); }
    }

    public sealed class SeasonDef
    {
        public int Id;
        public string Name = "";
        public DateTime Start, End;
        public List<PassDef> Passes { get; } = new List<PassDef>();
    }

    public sealed class SeasonTable
    {
        public List<SeasonDef> Seasons { get; } = new List<SeasonDef>();

        public SeasonDef ByName(string name) { return Seasons.FirstOrDefault(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase)); }

        public PassDef Pass(string id) { return string.IsNullOrEmpty(id) ? null : Seasons.SelectMany(s => s.Passes).FirstOrDefault(p => p.Id == id); }

        public static SeasonTable ParseText(string xml) { return Parse(XDocument.Parse(xml).Root); }

        public static SeasonTable Parse(XElement root)
        {
            var t = new SeasonTable();
            if (root == null) return t;
            foreach (var s in root.Elements("Season"))
            {
                var season = new SeasonDef { Id = (int)s.Attribute("id"), Name = (string)s.Attribute("name") ?? "", Start = Time(s, "start"), End = Time(s, "end") };
                foreach (var p in s.Elements("Pass")) season.Passes.Add(ReadPass(p));
                t.Seasons.Add(season);
            }
            return t;
        }

        private static PassDef ReadPass(XElement p)
        {
            var pass = new PassDef
            {
                Id = (string)p.Attribute("id") ?? "", Name = (string)p.Attribute("name") ?? "", Art = (string)p.Attribute("art") ?? "",
                End = Time(p, "end"), Total = (int?)p.Attribute("total") ?? 0
            };
            foreach (var m in p.Elements("Milestone"))
            {
                var milestone = new PassMilestone { Number = (int)m.Attribute("n"), Cost = (int?)m.Attribute("bxp") ?? 0 };
                foreach (var r in m.Elements("Reward"))
                    milestone.Rewards.Add(new PassReward { Item = (string)r.Attribute("item") ?? "", Amount = (int?)r.Attribute("amount") ?? 1, Gold = (int?)r.Attribute("gold") ?? 0 });
                pass.Milestones.Add(milestone);
            }
            pass.Milestones.Sort((a, b) => a.Number.CompareTo(b.Number));
            return pass;
        }

        private static DateTime Time(XElement e, string name)
        {
            DateTime t;
            return DateTime.TryParse((string)e.Attribute(name), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out t) ? t : DateTime.MinValue;
        }
    }

    public static class BxpRules
    {
        public const int Unit = 1000;
        public const float SeasonalBonus = 0.1f;

        public static long ForKill(float enemyBxp, float bonus) { return enemyBxp <= 0 ? 0 : (long)Math.Round((double)enemyBxp * (1 + bonus)); }

        public static int Whole(long thousandths) { return (int)Math.Min(int.MaxValue, thousandths / Unit); }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
