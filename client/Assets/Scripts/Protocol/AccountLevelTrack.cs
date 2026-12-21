using System;
using System.Collections.Generic;
using System.Xml.Linq;

namespace ExaltedSanctum.Protocol
{
    public sealed class AccountLevelTrack
    {
        public sealed class Tier
        {
            public int Level;
            public long Alxp;
            public string[] Rewards = new string[0];
            public string Name = "", Desc = "";
        }

        private readonly List<Tier> tiers = new List<Tier>();

        public static AccountLevelTrack Parse(string xml)
        {
            var track = new AccountLevelTrack();
            if (string.IsNullOrEmpty(xml)) return track;
            foreach (var e in XDocument.Parse(xml).Root.Elements("Level"))
            {
                var t = new Tier { Level = (int)e.Attribute("n"), Alxp = (long)e.Attribute("alxp"), Name = (string)e.Attribute("name") ?? "", Desc = (string)e.Attribute("desc") ?? "" };
                var text = (string)e.Attribute("rewards");
                if (!string.IsNullOrEmpty(text))
                {
                    t.Rewards = text.Split(',');
                    for (int i = 0; i < t.Rewards.Length; i++) t.Rewards[i] = t.Rewards[i].Trim();
                }
                track.tiers.Add(t);
            }
            track.tiers.Sort((a, b) => a.Level.CompareTo(b.Level));
            return track;
        }

        public int MaxLevel { get { return tiers.Count == 0 ? 0 : tiers[tiers.Count - 1].Level; } }
        public IList<Tier> Tiers { get { return tiers; } }

        public Tier Get(int level) { return tiers.Find(t => t.Level == level); }

        public long Threshold(int level)
        {
            long at = 0;
            foreach (var t in tiers)
                if (t.Level <= level) at = t.Alxp;
                else break;
            return at;
        }

        public int LevelFor(long alxp)
        {
            int level = 0;
            foreach (var t in tiers)
                if (alxp >= t.Alxp) level = t.Level;
                else break;
            return level;
        }

        public void Progress(long alxp, out long into, out long span)
        {
            int level = LevelFor(alxp);
            long from = Threshold(level);
            var next = Get(level + 1);
            span = next == null ? 0 : next.Alxp - from;
            into = next == null ? 0 : Math.Max(0, alxp - from);
        }

        public static string RewardName(string reward)
        {
            if (string.IsNullOrEmpty(reward)) return "";
            if (reward.StartsWith("item:")) return reward.Substring(5);
            if (reward.StartsWith("fame:")) return reward.Substring(5) + " Fame";
            if (reward.StartsWith("char_start_with:"))
            {
                var p = reward.Split(':');
                if (p.Length < 4) return reward;
                string what = p[3];
                if (what.Length > 1 && what[0] == 'T' && char.IsDigit(what[1]))
                    what = "Tier " + what.Substring(1) + " " + SlotName(p[2]);
                return "Start with " + what;
            }
            return reward;
        }

        public static bool IsItem(string reward) { return reward != null && reward.StartsWith("item:"); }
        public static bool IsFame(string reward) { return reward != null && reward.StartsWith("fame:"); }

        private static string SlotName(string slot)
        {
            switch (slot) { case "0": return "Weapon"; case "1": return "Ability"; case "2": return "Armor"; case "3": return "Ring"; default: return "Item"; }
        }
    }
}
// Last modified by raymond at 2:02 AM EST December 21st, 2026
