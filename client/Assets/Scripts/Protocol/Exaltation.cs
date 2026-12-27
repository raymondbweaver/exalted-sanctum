using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;

namespace ExaltedSanctum.Protocol
{
    public static class Exaltation
    {
        public const int StatCount = 8;
        public const int MaxLevel = 5;

        public const int DamageStat = 113;

        public const int ProgressStat0 = 230;

        public const int TotalStat = 238;

        public static readonly int[] PanelOrder = { 2, 3, 4, 7, 5, 6, 0, 1 };

        public static readonly string[] Short = { "LIFE", "MANA", "ATT", "DEF", "SPD", "VIT", "WIS", "DEX" };

        public static readonly string[] Potions = { "Potion of Life", "Potion of Mana", "Potion of Attack", "Potion of Defense", "Potion of Speed", "Potion of Vitality", "Potion of Wisdom", "Potion of Dexterity" };

        public static int XpPercent(int[] levels)
        {
            if (levels == null) return 0;
            int sum = 0, n = Math.Min(StatCount, levels.Length);
            for (int i = 0; i < n; i++) sum += levels[i];
            return 5 * Math.Min(4, sum / 8);
        }

        public static readonly string[] Ids = { "LIFE", "MANA", "ATT", "DEF", "SPD", "VIT", "WIS", "DEX" };
        public static readonly string[] Names = { "Life", "Mana", "Attack", "Defense", "Speed", "Vitality", "Wisdom", "Dexterity" };

        public static readonly int[] BonusStat = { 111, 112, 105, 106, 107, 108, 109, 110 };

        public static int StatIndex(string name)
        {
            name = (name ?? "").Trim();
            for (int i = 0; i < StatCount; i++)
                if (string.Equals(name, Ids[i], StringComparison.OrdinalIgnoreCase) || string.Equals(name, Names[i], StringComparison.OrdinalIgnoreCase)) return i;
            switch (name.ToUpperInvariant())
            {
                case "HP": case "HEALTH": return 0;
                case "MP": case "MAGIC": return 1;
            }
            return -1;
        }

        public static int DamagePerMille(int[] levels)
        {
            return 1000 + 25 * Math.Min(4, AllStats(levels));
        }

        public static int AllStats(int[] levels)
        {
            if (levels == null || levels.Length < StatCount) return 0;
            int min = levels[0];
            for (int i = 1; i < StatCount; i++) if (levels[i] < min) min = levels[i];
            return Math.Max(0, Math.Min(MaxLevel, min));
        }

        public static int GroupLevel(IEnumerable<int[]> classesOfGroup)
        {
            int level = MaxLevel;
            foreach (var c in classesOfGroup) level = Math.Min(level, AllStats(c));
            return level;
        }

        public const int InCombatMsPerLevel = 200;

        public const int LootPercentPerLevel = 5, AllExaltedLootPercent = 10;

        public const int ProficiencyStat = 239;
        public const int ClassReward = 14, NoReward = 15;

        public static int PackState(int armor, int weapon, int reward, bool claimable)
        {
            return (armor & 7) | (weapon & 7) << 3 | (reward & 15) << 6 | (claimable ? 1 << 10 : 0);
        }

        public static int ArmorLevel(int state) { return state & 7; }
        public static int WeaponLevel(int state) { return state >> 3 & 7; }
        public static int Reward(int state) { return state >> 6 & 15; }
        public static bool Claimable(int state) { return (state >> 10 & 1) != 0; }

        public static string ArmorName(int slotType)
        {
            switch (slotType) { case 6: return "Leather"; case 7: return "Heavy"; case 14: return "Robe"; default: return "Armor"; }
        }

        public static string ArmorGroup(int slotType) { return slotType == 14 ? "Robes" : ArmorName(slotType); }

        public static string WeaponGroup(int slotType)
        {
            switch (slotType) { case 17: return "Staves"; case 2: return "Daggers"; default: return WeaponName(slotType); }
        }

        private static readonly int[] NextOrder = { 2, 3, 7, 4, 5, 6, 0, 1 };

        public static int NextStat(int[] levels, int[] completions, ExaltationTable table)
        {
            int best = -1, left = int.MaxValue;
            foreach (int stat in NextOrder)
            {
                int level = levels != null && stat < levels.Length ? levels[stat] : 0;
                if (level >= table.MaxLevel) continue;
                int done = completions != null && stat < completions.Length ? completions[stat] : 0;
                int need = Math.Max(1, table.Needed(level + 1) - done);
                if (need < left) { best = stat; left = need; }
            }
            return best;
        }

        public static string WeaponName(int slotType)
        {
            switch (slotType)
            {
                case 1: return "Sword"; case 2: return "Dagger"; case 3: return "Bow"; case 8: return "Wand"; case 17: return "Staff"; case 24: return "Katana";
                default: return "Weapon";
            }
        }
    }

    public sealed class ExaltationReward
    {
        public int Count;
        public string PetSkin = "";
    }

    public sealed class ExaltationDungeon
    {
        public string Boss = "", Name = "", Requires = "";
        public double ExtraChance;
        public string IconSheet = "";
        public int IconIndex;
    }

    public sealed class ExaltationStat
    {
        public string Id = "", Name = "";
        public int Index, Bonus = 1, ExaltStat;
        public List<ExaltationDungeon> Dungeons { get; } = new List<ExaltationDungeon>();
    }

    public sealed class ExaltationTable
    {
        public int[] Thresholds = { 5, 15, 30, 50, 75 };
        public readonly ExaltationStat[] Stats = new ExaltationStat[Exaltation.StatCount];
        public List<ExaltationReward> Rewards { get; } = new List<ExaltationReward>();
        public string ClassSkin = "Exalted {0}";

        public static ExaltationTable Parse(XElement root)
        {
            if (root == null || root.Name != "Exaltations") return null;
            var t = new ExaltationTable();
            var th = ((string)root.Attribute("thresholds") ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            if (th.Length > 0) t.Thresholds = th.Select(s => int.Parse(s.Trim())).ToArray();
            foreach (var e in root.Elements("Stat"))
            {
                var s = new ExaltationStat
                {
                    Id = (string)e.Attribute("id") ?? "", Name = (string)e.Attribute("name") ?? "", Index = (int)e.Attribute("index"),
                    Bonus = (int?)e.Attribute("bonus") ?? 1, ExaltStat = (int?)e.Attribute("exaltStat") ?? 0
                };
                foreach (var d in e.Elements("Dungeon"))
                {
                    var dungeon = new ExaltationDungeon { Boss = (string)d.Attribute("boss") ?? "", Name = (string)d.Attribute("name") ?? "", Requires = (string)d.Attribute("requires") ?? "" };
                    double extra;
                    if (double.TryParse((string)d.Attribute("extraChance"), NumberStyles.Float, CultureInfo.InvariantCulture, out extra)) dungeon.ExtraChance = extra;
                    var icon = ((string)d.Attribute("icon") ?? "").Split(':');
                    if (icon.Length == 2)
                    {
                        dungeon.IconSheet = icon[0];
                        dungeon.IconIndex = icon[1].StartsWith("0x") ? Convert.ToInt32(icon[1].Substring(2), 16) : int.Parse(icon[1]);
                    }
                    s.Dungeons.Add(dungeon);
                }
                if (s.Index >= 0 && s.Index < Exaltation.StatCount) t.Stats[s.Index] = s;
            }
            var rewards = root.Element("Rewards");
            if (rewards != null)
            {
                t.ClassSkin = (string)rewards.Attribute("classSkin") ?? t.ClassSkin;
                foreach (var r in rewards.Elements("Total"))
                    t.Rewards.Add(new ExaltationReward { Count = (int)r.Attribute("count"), PetSkin = (string)r.Attribute("petSkin") ?? "" });
            }
            return t;
        }

        public int MaxLevel { get { return Thresholds.Length; } }

        public int Needed(int level)
        {
            if (level <= 0) return 0;
            return Thresholds[Math.Min(level, Thresholds.Length) - 1];
        }

        public int LevelFor(int completions)
        {
            int level = 0;
            while (level < Thresholds.Length && completions >= Thresholds[level]) level++;
            return level;
        }

        public int Bonus(int stat, int level)
        {
            var s = stat >= 0 && stat < Stats.Length ? Stats[stat] : null;
            return s == null ? 0 : s.Bonus * Math.Max(0, Math.Min(level, Thresholds.Length));
        }

        public IEnumerable<int> StatsOfBoss(string boss) { return StatsOfBoss(boss, null); }

        public IEnumerable<int> StatsOfBoss(string boss, Func<string, bool> met)
        {
            foreach (var s in Stats)
                if (s != null && s.Dungeons.Any(d => string.Equals(d.Boss, boss, StringComparison.OrdinalIgnoreCase) && (d.Requires.Length == 0 || (met != null && met(d.Requires)))))
                    yield return s.Index;
        }

        public double ExtraChance(int stat, string boss)
        {
            var s = stat >= 0 && stat < Stats.Length ? Stats[stat] : null;
            var d = s == null ? null : s.Dungeons.FirstOrDefault(x => x.Requires.Length == 0 && string.Equals(x.Boss, boss, StringComparison.OrdinalIgnoreCase));
            return d == null ? 0 : d.ExtraChance;
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
