using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using log4net;

namespace db
{
    public class AccountLevelTier
    {
        public int Level;
        public long Alxp;
        public string[] Rewards = new string[0];
        public string RewardText { get { return string.Join(",", Rewards); } }
    }

    public class AccountLevelList
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(AccountLevelList));
        private readonly List<AccountLevelTier> tiers = new List<AccountLevelTier>();

        public static AccountLevelList Parse(XElement root, IDictionary<string, ushort> ids)
        {
            var list = new AccountLevelList();
            if (root == null) return list;
            foreach (var e in root.Elements("Level"))
            {
                var tier = new AccountLevelTier { Level = (int)e.Attribute("n"), Alxp = (long)e.Attribute("alxp") };
                var text = (string)e.Attribute("rewards");
                if (!string.IsNullOrEmpty(text)) tier.Rewards = text.Split(',').Select(r => r.Trim()).ToArray();
                foreach (var r in tier.Rewards)
                    if (r.StartsWith("item:") && !ids.ContainsKey(r.Substring(5)))
                        log.WarnFormat("Account level {0} names {1}, which the data lacks", tier.Level, r.Substring(5));
                list.tiers.Add(tier);
            }
            list.tiers.Sort((a, b) => a.Level.CompareTo(b.Level));
            return list;
        }

        public int MaxLevel { get { return tiers.Count == 0 ? 0 : tiers[tiers.Count - 1].Level; } }

        public AccountLevelTier Get(int level)
        {
            return tiers.Find(t => t.Level == level);
        }

        public long Threshold(int level)
        {
            if (level <= 0) return 0;
            var t = tiers.LastOrDefault(x => x.Level <= level);
            return t == null ? 0 : t.Alxp;
        }

        public string[] StartWith(int claimed)
        {
            var slots = new string[4];
            foreach (var t in tiers)
            {
                if (t.Level > claimed) break;
                foreach (var r in t.Rewards)
                {
                    var p = r.Split(new[] { ':' }, 4);
                    int slot;
                    if (p.Length == 4 && p[0] == "char_start_with" && p[1] == "all" && int.TryParse(p[2], out slot) && slot >= 0 && slot < 4)
                        slots[slot] = p[3];
                }
            }
            return slots;
        }

        public int BoostExp(int claimed)
        {
            int sum = 0;
            foreach (var t in tiers)
            {
                if (t.Level > claimed) break;
                foreach (var r in t.Rewards)
                {
                    int n;
                    if (r.StartsWith("boost_exp:") && int.TryParse(r.Substring(10), out n)) sum += n;
                }
            }
            return sum;
        }

        public int LevelFor(long alxp)
        {
            int level = 0;
            foreach (var t in tiers)
                if (alxp >= t.Alxp) level = t.Level;
                else break;
            return level;
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
