using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;

namespace ExaltedSanctum.Protocol
{

    public sealed class EnchantEffect
    {
        public string Kind = "";
        public int Stat = -1, Of = -1;
        public float[] Amounts = new float[0];
        public float[] Also = new float[0];
        public string Text;
        public XElement Tag;

        public float At(int level) { return Pick(Amounts, level); }

        internal static float Pick(float[] values, int level)
        {
            if (values.Length == 0) return 0f;
            return values[Math.Max(0, Math.Min(values.Length - 1, level - 1))];
        }
    }

    public sealed class EnchantDef
    {
        public int Type;
        public string Name = "", ExaltId = "";
        public string[] Labels = new string[0], Incompatible = new string[0];
        public string[] Items = new string[0], ItemsNot = new string[0], ItemIdsNot = new string[0];
        public float[] Weights = new float[0];
        public int[] PowerAdd = new int[0];
        public float[] PowerMult = new float[0];
        public string[] Descriptions = new string[0];
        public List<EnchantEffect> Effects = new List<EnchantEffect>();
        public string IconSheet;
        public int[] Icons = new int[0];
        public bool Unique { get { return Labels.Contains("UNIQUE"); } }
        public bool Rollable { get { return Labels.Contains("ROLLABLE"); } }
        public int Levels { get { return Math.Max(1, Math.Max(Weights.Length, Effects.Count == 0 ? 0 : Effects.Max(e => e.Amounts.Length))); } }
        public float WeightAt(int level) { return EnchantEffect.Pick(Weights, level); }
        public bool HasLabel(string label, int level)
        {
            return Labels.Contains(label) || Levels > 1 && label == "TIER" + level;
        }
    }

    public sealed class EnchantList
    {
        public sealed class Rule
        {
            public string Kind = "";
            public string[] Include = new string[0], Exclude = new string[0];
            public int Enchantment;
            public float Mult = 1f, Increment;

            public bool Matches(EnchantDef d, int level)
            {
                if (Enchantment > 0) return d.Type == Enchantment;
                return Include.Any(l => d.HasLabel(l, level)) && !Exclude.Any(l => d.HasLabel(l, level));
            }
        }

        public string Id = "";
        public List<Rule> Rules { get; } = new List<Rule>();

        public bool Takes(EnchantDef d, int level)
        {
            return Rules.Any(r => (r.Kind == "EnchantmentEntryLabel" || r.Kind == "EnchantmentEntry") && r.Matches(d, level));
        }

        public float Weight(EnchantDef d, int level)
        {
            float w = d.WeightAt(level);
            foreach (var r in Rules)
                if ((r.Kind == "ModifyEnchantmentWeightLabel" || r.Kind == "ModifyEnchantmentWeight") && r.Matches(d, level))
                    w = w * r.Mult + r.Increment;
            return w;
        }
    }

    public sealed class EnchantSlotsDef
    {
        public int Type;
        public float[] SlotChance = { 0.5f, 0.375f, 0.25f, 0.125f };
        public float ForgeSlotMod = 0.8f, SeasonalSlotMod = 1.05f;
        public int Dust;
        public int[] DustAmounts = { 50, 65, 80, 100 };
        public string List = EnchantRules.DefaultList;
    }

    public sealed class SoulboundDustDef
    {
        public string Id = "";
        public int Dust, Min, Max;
        public float Threshold, Prob = 1f, SeasonalBonus;
        public float MinLevel, MaxLevel;

        public bool ForLevel(int thousandths)
        {
            return (MinLevel <= 0 || thousandths >= (int)Math.Round(MinLevel * 1000)) && (MaxLevel <= 0 || thousandths <= (int)Math.Round(MaxLevel * 1000));
        }
    }

    public sealed class EnchantArtifactDef
    {
        public int Type;
        public string Id = "", List = "";
        public float ConsumeProb = 1f;
        public int Dust, DustAmount;
    }

    public sealed class EnchantSettings
    {
        public int DustCap = 2000, LockMult = 2, CooldownMs = 500;
        public float Range = 2f;
        public int TutorialMinLevel = 17, TutorialRarity = 2, TutorialDust, TutorialDustAmount = 250;
        public string TutorialItem = "Silver Dagger";
    }

    public sealed class EnchantTable
    {
        public EnchantSettings Settings = new EnchantSettings();
        public Dictionary<int, EnchantDef> ByType { get; } = new Dictionary<int, EnchantDef>();
        public Dictionary<int, EnchantSlotsDef> Slots { get; } = new Dictionary<int, EnchantSlotsDef>();
        public Dictionary<string, List<SoulboundDustDef>> BossDust { get; } = new Dictionary<string, List<SoulboundDustDef>>();
        public Dictionary<string, EnchantList> Lists { get; } = new Dictionary<string, EnchantList>();
        public Dictionary<int, EnchantArtifactDef> Artifacts { get; } = new Dictionary<int, EnchantArtifactDef>();

        internal sealed class RollCandidates { public EnchantDef[] Defs; public int[] Levels; public float[] Weights; }
        [NonSerialized]
        private readonly ConcurrentDictionary<(string[] labels, string list, string itemId), RollCandidates> rollCandidates =
            new ConcurrentDictionary<(string[] labels, string list, string itemId), RollCandidates>();
        private static readonly string[] NoLabels = new string[0];

        internal RollCandidates Candidates(string[] itemLabels, string list, string itemId)
        {
            if (itemLabels.Length == 0) itemLabels = NoLabels;
            var key = (itemLabels, list, itemId);
            RollCandidates c;
            if (rollCandidates.TryGetValue(key, out c)) return c;
            if (rollCandidates.Count > 4096) rollCandidates.Clear();
            EnchantList pool;
            if (!Lists.TryGetValue(list ?? EnchantRules.DefaultList, out pool)) Lists.TryGetValue(EnchantRules.DefaultList, out pool);
            var defs = new List<EnchantDef>();
            var levels = new List<int>();
            var weights = new List<float>();
            foreach (var d in ByType.Values.OrderBy(d => d.Type))
            {
                if (!EnchantRules.Fits(d, itemLabels, itemId)) continue;
                for (int level = 1; level <= d.Levels; level++)
                {
                    if (pool != null ? !pool.Takes(d, level) : !d.Rollable) continue;
                    float w = pool != null ? pool.Weight(d, level) : d.WeightAt(level);
                    if (w <= 0f) continue;
                    defs.Add(d);
                    levels.Add(level);
                    weights.Add(w);
                }
            }
            c = new RollCandidates { Defs = defs.ToArray(), Levels = levels.ToArray(), Weights = weights.ToArray() };
            rollCandidates[key] = c;
            return c;
        }

        public void Add(XElement root)
        {
            if (root == null) return;
            rollCandidates.Clear();
            if (root.Name == "EnchantmentsTutorial")
            {
                Settings.TutorialMinLevel = EnchantRules.Int((string)root.Attribute("minLevel"), Settings.TutorialMinLevel);
                Settings.TutorialItem = (string)root.Attribute("item") ?? Settings.TutorialItem;
                Settings.TutorialRarity = EnchantRules.Int((string)root.Attribute("rarity"), Settings.TutorialRarity);
                Settings.TutorialDust = Math.Max(0, EnchantRules.DustIndex((string)root.Attribute("dustType")));
                Settings.TutorialDustAmount = EnchantRules.Int((string)root.Attribute("dustAmount"), Settings.TutorialDustAmount);
            }
            else if (root.Name == "Objects")
                foreach (var o in root.Elements("Object"))
                {
                    var a = o.Element("Artifact");
                    int type = EnchantRules.Int((string)o.Attribute("type"), -1);
                    if (a == null || type < 0) continue;
                    Artifacts[type] = new EnchantArtifactDef
                    {
                        Type = type,
                        Id = (string)o.Attribute("id") ?? "",
                        List = (string)a.Attribute("list") ?? "",
                        ConsumeProb = EnchantRules.Float((string)a.Attribute("consumeProb"), 1f),
                        Dust = Math.Max(0, EnchantRules.DustIndex((string)a.Attribute("dustType"))),
                        DustAmount = EnchantRules.Int((string)a.Attribute("dustAmount"), 0)
                    };
                }
            else if (root.Name == "Enchantments")
            {
                var s = root.Element("EnchantSettings");
                if (s != null)
                {
                    Settings.DustCap = EnchantRules.Int((string)s.Attribute("dustCap"), Settings.DustCap);
                    Settings.LockMult = EnchantRules.Int((string)s.Attribute("lockMult"), Settings.LockMult);
                    Settings.CooldownMs = EnchantRules.Int((string)s.Attribute("cooldownMs"), Settings.CooldownMs);
                    Settings.Range = EnchantRules.Float((string)s.Attribute("range"), Settings.Range);
                }
                foreach (var e in root.Elements("EnchantmentList"))
                {
                    var l = new EnchantList { Id = (string)e.Attribute("id") ?? "" };
                    foreach (var r in e.Elements())
                        l.Rules.Add(new EnchantList.Rule
                        {
                            Kind = r.Name.LocalName,
                            Include = EnchantRules.Words((string)r.Attribute("includeLabelsOR")),
                            Exclude = EnchantRules.Words((string)r.Attribute("excludeLabelsOR")),
                            Enchantment = EnchantRules.Int((string)r.Attribute("enchantment"), 0),
                            Mult = EnchantRules.Float((string)r.Attribute("mult"), 1f),
                            Increment = EnchantRules.Float((string)r.Attribute("increment"), 0f)
                        });
                    Lists[l.Id] = l;
                }
                foreach (var e in root.Elements("Enchantment"))
                {
                    var d = new EnchantDef
                    {
                        Type = EnchantRules.Int((string)e.Attribute("type"), -1),
                        Name = (string)e.Attribute("id") ?? "",
                        ExaltId = (string)e.Attribute("exaltId") ?? "",
                        Labels = EnchantRules.Words((string)e.Attribute("labels")),
                        Incompatible = EnchantRules.Words((string)e.Attribute("incompatible")),
                        Items = EnchantRules.Words((string)e.Attribute("items")),
                        ItemsNot = EnchantRules.Words((string)e.Attribute("itemsNot")),
                        ItemIdsNot = EnchantRules.Words((string)e.Attribute("itemIdsNot")),
                        Weights = EnchantRules.Floats((string)e.Attribute("weights")),
                        PowerAdd = EnchantRules.Floats((string)e.Attribute("powerAdd")).Select(x => (int)x).ToArray(),
                        PowerMult = EnchantRules.Floats((string)e.Attribute("powerMult")),
                        IconSheet = (string)e.Attribute("iconSheet"),
                        Icons = EnchantRules.Words((string)e.Attribute("icons")).Select(w => EnchantRules.Int(w, -1)).ToArray()
                    };
                    var texts = e.Elements("Description").ToList();
                    d.Descriptions = new string[texts.Count == 0 ? 0 : texts.Max(t => EnchantRules.Int((string)t.Attribute("level"), 1))];
                    foreach (var t in texts)
                    {
                        int level = EnchantRules.Int((string)t.Attribute("level"), 1);
                        if (level >= 1) d.Descriptions[level - 1] = ((string)t ?? "").Replace("\r\n", "\n").Trim();
                    }
                    foreach (var f in e.Elements("Effect"))
                        d.Effects.Add(new EnchantEffect
                        {
                            Kind = (string)f.Attribute("kind") ?? "",
                            Stat = EnchantRules.StatIndex((string)f.Attribute("stat")),
                            Of = EnchantRules.StatIndex((string)f.Attribute("of")),
                            Amounts = EnchantRules.Floats((string)f.Attribute("amounts")),
                            Also = EnchantRules.Floats((string)f.Attribute("also")),
                            Text = (string)f.Attribute("text"),
                            Tag = f.Elements().FirstOrDefault()
                        });
                    if (d.Type > 0) ByType[d.Type] = d;
                }
            }
            else if (root.Name == "EnchantmentSlotList")
                foreach (var e in root.Elements("EnchantmentSlots"))
                {
                    var s = new EnchantSlotsDef { Type = EnchantRules.Int((string)e.Attribute("type"), -1) };
                    var c = EnchantRules.Floats((string)e.Attribute("slotChance"));
                    if (c.Length > 0) s.SlotChance = Enumerable.Range(0, 4).Select(k => k < c.Length ? c[k] : 0f).ToArray();
                    s.ForgeSlotMod = EnchantRules.Float((string)e.Attribute("forgeSlotMod"), s.ForgeSlotMod);
                    s.SeasonalSlotMod = EnchantRules.Float((string)e.Attribute("seasonalSlotMod"), s.SeasonalSlotMod);
                    s.Dust = Math.Max(0, Array.IndexOf(EnchantRules.DustKeys, (string)e.Attribute("dust")));
                    var a = EnchantRules.Floats((string)e.Attribute("dustAmounts"));
                    if (a.Length == 4) s.DustAmounts = a.Select(x => (int)x).ToArray();
                    s.List = (string)e.Attribute("list") ?? EnchantRules.DefaultList;
                    if (s.Type >= 0) Slots[s.Type] = s;
                }
            else if (root.Name == "SoulboundDustList")
                foreach (var e in root.Elements("SoulboundDust"))
                {
                    var s = new SoulboundDustDef
                    {
                        Id = (string)e.Attribute("id") ?? "",
                        Dust = Math.Max(0, Array.IndexOf(EnchantRules.DustKeys, (string)e.Attribute("dust"))),
                        Min = EnchantRules.Int((string)e.Attribute("dustMin"), 0),
                        Max = EnchantRules.Int((string)e.Attribute("dustMax"), 0),
                        Threshold = EnchantRules.Float((string)e.Attribute("threshold"), 0f),
                        Prob = EnchantRules.Float((string)e.Attribute("prob"), 1f),
                        SeasonalBonus = EnchantRules.Float((string)e.Attribute("seasonalBonus"), 0f),
                        MinLevel = EnchantRules.Float((string)e.Attribute("minLevel"), 0f),
                        MaxLevel = EnchantRules.Float((string)e.Attribute("maxLevel"), 0f)
                    };
                    if (s.Id.Length == 0) continue;
                    List<SoulboundDustDef> kinds;
                    if (!BossDust.TryGetValue(s.Id, out kinds)) BossDust[s.Id] = kinds = new List<SoulboundDustDef>();
                    kinds.Add(s);
                }
        }

        public EnchantDef Get(int code)
        {
            EnchantDef d;
            return ByType.TryGetValue(EnchantRules.TypeOf(code), out d) ? d : null;
        }
    }

    public sealed class EnchantTotals
    {
        public readonly float[] Flat = new float[8], Relative = new float[8];
        public readonly float[,] Conversion = new float[8, 8];
        public float WeaponDamage, FireRate, Lifetime, Speed, MpCost, Resist, LifeRegen, LifeRegenPct, ManaRegen, ManaRegenPct, Xp;
        public float StatMod, Loot, DustGain;
        public float SummonPower;
    }

    public static class EnchantRules
    {
        public static readonly string[] Rarities = { "Common", "Uncommon", "Rare", "Legendary", "Divine" };
        public static readonly uint[] RarityColors = { 0xFFFFFF, 0x7DE34A, 0x3287FF, 0xCE79FF, 0xFFD84A };
        public static readonly string[] StatWords = { "Life", "Mana", "Attack", "Defense", "Speed", "Vitality", "Wisdom", "Dexterity" };
        public static readonly string[] Dusts = { "Green Dust", "Red Dust", "Purple Dust" };
        public static readonly string[] DustKeys = { "green", "red", "purple" };
        public static readonly uint[] DustColors = { 0x41D93F, 0xE8433A, 0xA35BE8 };
        public static readonly string[] StatShort = { "HP", "MP", "ATT", "DEF", "SPD", "VIT", "WIS", "DEX" };
        public const int MaxSlots = 4;
        public const byte Open = 0, Reroll = 1, Tutorial = 2;
        public const byte FromPlayer = 0, FromForgeStorage = 1;
        public const string DefaultList = "Default Enchantment Pool";

        public static int Pack(int type, int level) { return type * 10 + level; }
        public static int TypeOf(int code) { return code / 10; }
        public static int LevelOf(int code) { return code % 10; }

        public static int RollRarity(EnchantSlotsDef s, float mod, Func<double> rand, int min = 0)
        {
            int r = 0;
            while (r < MaxSlots && (r < min || rand() < s.SlotChance[r] * mod)) r++;
            return r;
        }

        public static int RerollCost(EnchantSlotsDef s, EnchantSettings set, int rarity, int locked)
        {
            if (s == null || rarity < 1) return 0;
            int cost = s.DustAmounts[Math.Min(MaxSlots, rarity) - 1];
            for (int i = 0; i < locked; i++) cost *= set.LockMult;
            return cost;
        }

        public static int ArtifactCost(EnchantArtifactDef a, EnchantSettings set, int locked)
        {
            if (a == null) return 0;
            int cost = a.DustAmount;
            for (int i = 0; i < locked; i++) cost *= set.LockMult;
            return cost;
        }

        public static int DustIndex(string s)
        {
            s = (s ?? "").Trim();
            if (s.EndsWith("Dust", StringComparison.Ordinal)) s = s.Substring(0, s.Length - 4);
            return Array.IndexOf(DustKeys, s.ToLowerInvariant());
        }

        public static int LockedCount(int lockMask, int rarity)
        {
            int n = 0;
            for (int i = 0; i < rarity; i++) if ((lockMask & (1 << i)) != 0) n++;
            return n;
        }

        public static bool Fits(EnchantDef d, string[] itemLabels, string itemId = null)
        {
            return d.Items.All(i => itemLabels.Contains(i)) && !d.ItemsNot.Any(i => itemLabels.Contains(i))
                && (itemId == null || !d.ItemIdsNot.Contains(itemId));
        }

        public static bool Compatible(EnchantDef a, EnchantDef b)
        {
            return a.Type != b.Type && !Meet(a.Incompatible, b.Labels) && !Meet(b.Incompatible, a.Labels);
        }

        private static bool Meet(string[] a, string[] b)
        {
            for (int i = 0; i < a.Length; i++)
                for (int j = 0; j < b.Length; j++)
                    if (a[i] == b[j]) return true;
            return false;
        }

        public static int[] Roll(EnchantTable t, string[] itemLabels, int rarity, int[] current, int lockMask, Func<double> rand,
            string list = null, string itemId = null)
        {
            rarity = Math.Max(0, Math.Min(MaxSlots, rarity));
            var slots = new int[rarity];
            var held = new List<EnchantDef>();
            for (int i = 0; i < rarity; i++)
                if ((lockMask & (1 << i)) != 0 && current != null && i < current.Length && t.Get(current[i]) != null)
                {
                    slots[i] = current[i];
                    held.Add(t.Get(current[i]));
                }
            var c = t.Candidates(itemLabels, list, itemId);
            var defs = c.Defs;
            var weights = c.Weights;
            for (int i = 0; i < rarity; i++)
            {
                if (slots[i] != 0) continue;
                double total = 0;
                for (int k = 0; k < defs.Length; k++) if (CompatibleWithAll(defs[k], held)) total += weights[k];
                if (total <= 0) continue;
                double x = rand() * total;
                int pick = -1;
                for (int k = 0; k < defs.Length; k++)
                {
                    if (!CompatibleWithAll(defs[k], held)) continue;
                    pick = k;
                    x -= weights[k];
                    if (x < 0) break;
                }
                slots[i] = Pack(defs[pick].Type, c.Levels[pick]);
                held.Add(defs[pick]);
            }
            return slots;
        }

        private static bool CompatibleWithAll(EnchantDef d, List<EnchantDef> held)
        {
            for (int h = 0; h < held.Count; h++) if (!Compatible(d, held[h])) return false;
            return true;
        }

        public static int PowerLevel(EnchantTable t, float itemPowerLevel, IEnumerable<int> codes)
        {
            float add = 0f, mult = 1f;
            foreach (int code in codes ?? new int[0])
            {
                var d = t.Get(code);
                if (d == null) continue;
                if (d.PowerAdd.Length > 0) add += d.PowerAdd[Math.Max(0, Math.Min(d.PowerAdd.Length - 1, LevelOf(code) - 1))];
                if (d.PowerMult.Length > 0) mult += EnchantEffect.Pick(d.PowerMult, LevelOf(code)) - 1f;
            }
            return (int)Math.Round((itemPowerLevel + add) * mult, MidpointRounding.AwayFromZero);
        }

        public static EnchantTotals Sum(EnchantTable t, IEnumerable<int> codes)
        {
            var s = new EnchantTotals();
            foreach (int code in codes)
            {
                var d = t.Get(code);
                if (d == null) continue;
                int level = LevelOf(code);
                foreach (var e in d.Effects)
                {
                    float a = e.At(level);
                    switch (e.Kind)
                    {
                        case "Stat": if (e.Stat >= 0) s.Flat[e.Stat] += a; break;
                        case "Relative": if (e.Stat >= 0) s.Relative[e.Stat] += a; break;
                        case "Conversion": if (e.Stat >= 0 && e.Of >= 0) s.Conversion[e.Stat, e.Of] += a; break;
                        case "WeaponDamage": s.WeaponDamage += a; break;
                        case "FireRate": s.FireRate += a; break;
                        case "ProjectileLifetime": s.Lifetime += a; break;
                        case "ProjectileSpeed": s.Speed += a; break;
                        case "MpCost": s.MpCost += a; break;
                        case "DamageResistance": s.Resist += a; break;
                        case "LifeRegen": s.LifeRegen += a; break;
                        case "LifeRegenPercent": s.LifeRegenPct += a; break;
                        case "ManaRegen": s.ManaRegen += a; break;
                        case "ManaRegenPercent": s.ManaRegenPct += a; break;
                        case "XpBonus": s.Xp += a; break;
                        case "StatModMult": s.StatMod += a; break;
                        case "SummonPower": s.SummonPower += a; break;
                        case "LootBonus": s.Loot += a; break;
                        case "DustBonus": s.DustGain += a; break;
                    }
                }
            }
            return s;
        }

        public static bool Works(EnchantEffect e)
        {
            return e.Kind == "Proc" ? e.Tag != null : Works(e.Kind);
        }

        public static bool Works(string kind)
        {
            switch (kind)
            {
                case "Stat": case "Relative": case "Conversion": case "WeaponDamage": case "FireRate": case "ProjectileLifetime":
                case "ProjectileSpeed": case "MpCost": case "DamageResistance": case "LifeRegen": case "LifeRegenPercent": case "ManaRegen":
                case "ManaRegenPercent": case "XpBonus": case "StatModMult": case "SummonPower": case "LootBonus": case "DustBonus": return true;
                case "SubAttack": case "ShotSize": case "ShotLifetime": return true;
                default: return false;
            }
        }

        public static XElement ProcTag(EnchantEffect e, int level)
        {
            if (e.Tag == null) return null;
            var t = new XElement(e.Tag);
            foreach (var a in t.Attributes())
                if (a.Name.LocalName != "statModScaleProjs" && a.Value.Contains(","))
                {
                    var w = Words(a.Value);
                    a.Value = w.Length == 0 ? "" : w[Math.Max(0, Math.Min(w.Length - 1, level - 1))];
                }
            return t;
        }

        public static int[] StatBoosts(EnchantTotals s, int[] itemBonus)
        {
            var bonus = new float[8];
            for (int i = 0; i < 8; i++) bonus[i] = (i < itemBonus.Length ? itemBonus[i] : 0) + s.Flat[i];
            var r = new int[8];
            for (int i = 0; i < 8; i++)
            {
                float a = s.Flat[i] + s.Relative[i] / 100f * bonus[i];
                for (int j = 0; j < 8; j++) a += s.Conversion[i, j] / 100f * bonus[j];
                r[i] = (int)Math.Round(a, MidpointRounding.AwayFromZero);
            }
            return r;
        }

        public static int IconOf(EnchantDef d, int level)
        {
            if (d.Icons.Length == 0) return -1;
            return d.Icons[Math.Max(0, Math.Min(d.Icons.Length - 1, level - 1))];
        }

        public static string Title(EnchantDef d, int level)
        {
            return d.Levels == 1 ? d.Name : d.Name + " " + Roman(level);
        }

        public static string Roman(int level)
        {
            switch (level) { case 1: return "I"; case 2: return "II"; case 3: return "III"; case 4: return "IV"; default: return level.ToString(); }
        }

        public static string Describe(EnchantEffect e, int level)
        {
            float a = e.At(level);
            string n = Num(Math.Abs(a)), sign = a < 0 ? "-" : "+";
            string stat = e.Stat >= 0 ? StatShort[e.Stat] : "", of = e.Of >= 0 ? StatShort[e.Of] : "";
            switch (e.Kind)
            {
                case "Stat": return sign + n + " " + stat;
                case "Relative": return sign + n + "% " + stat + " of Bonus " + stat;
                case "Conversion": return sign + n + "% " + stat + " of Bonus " + of;
                case "WeaponDamage": return sign + n + "% Weapon Damage";
                case "FireRate": return sign + n + "% Fire Rate";
                case "ProjectileLifetime": return sign + n + "% Projectile Lifetime";
                case "ProjectileSpeed": return sign + n + "% Projectile Speed";
                case "MpCost": return "Reduces MP Cost by " + n + "%";
                case "StatModMult": return sign + n + "% Stat Mod value";
                case "SummonPower": return sign + n + " Summon Power";
                case "LifeRegen": return "Increases Life regen by " + n + " per second, doubled while out of combat";
                case "LifeRegenPercent": return "Increases Life regen by " + n + "% of your maximum HP per second, doubled while out of combat";
                case "ManaRegen": return "Increases Mana regen by " + n + " per second, doubled while out of combat";
                case "ManaRegenPercent": return "Increases Mana regen by " + n + "% of your maximum MP per second, doubled while out of combat";
                case "DamageResistance": return "Reduces incoming damage by " + n + "%";
                case "LootBonus": return sign + n + "% Loot Drop Rate";
                case "XpBonus": return sign + n + "% XP Gain";
                case "DustBonus": return sign + n + "% Dust Drop Rate";
                default: return string.IsNullOrEmpty(e.Text) ? e.Kind : string.Format(e.Text, n, Num(EnchantEffect.Pick(e.Also, level)));
            }
        }

        public static string Sentence(EnchantDef d, int level)
        {
            int i = Math.Max(0, Math.Min(d.Descriptions.Length - 1, level - 1));
            if (d.Descriptions.Length > 0 && !string.IsNullOrEmpty(d.Descriptions[i])) return d.Descriptions[i];
            var parts = new List<string>();
            int ups = 0;
            foreach (var e in d.Effects)
            {
                float a = e.At(level);
                bool down = a < 0;
                string n = Num(Math.Abs(a)), what = Thing(e, d.Effects.Count == 1);
                string clause;
                if (what == null) clause = Describe(e, level);
                else if (e.Kind == "Relative" || e.Kind == "Conversion") clause = what + " by " + n + "% of Bonus " + StatWords[e.Kind == "Relative" ? e.Stat : e.Of];
                else clause = what + " by " + n + (Percent(e.Kind) ? "%" : "");
                if (what == null) { parts.Add(clause); continue; }
                if (down) parts.Add((parts.Count == 0 ? "Decreases " : "decreases ") + clause);
                else if (ups > 0 && parts.Count > 0 && !parts[parts.Count - 1].StartsWith("decreases", StringComparison.OrdinalIgnoreCase)) parts[parts.Count - 1] += " and " + clause;
                else parts.Add((parts.Count == 0 ? "Increases " : "increases ") + clause);
                if (!down) ups++;
            }
            return string.Join(", ", parts.ToArray());
        }

        private static string Thing(EnchantEffect e, bool alone)
        {
            switch (e.Kind)
            {
                case "Stat": return e.Stat < 0 ? null : alone && e.Stat <= 1 ? "Maximum " + StatWords[e.Stat] : StatWords[e.Stat];
                case "Relative": case "Conversion": return e.Stat < 0 ? null : StatWords[e.Stat];
                case "WeaponDamage": return "Weapon Damage";
                case "FireRate": return "Weapon Fire rate";
                case "ProjectileLifetime": return "Projectile Lifetime";
                case "ProjectileSpeed": return "Projectile Speed";
                case "StatModMult": return "Stat Mod value";
                case "SummonPower": return "Summon Power";
                case "LootBonus": return "Loot Drop Rate";
                case "XpBonus": return "XP Gain";
                case "DustBonus": return "Dust Drop Rate";
                default: return null;
            }
        }

        private static bool Percent(string kind)
        {
            return kind != "Stat" && kind != "SummonPower";
        }

        public static string Num(float a)
        {
            return a.ToString("0.##", CultureInfo.InvariantCulture);
        }

        public static int StatIndex(string s)
        {
            switch ((s ?? "").Trim().ToUpperInvariant())
            {
                case "MAXHP": return 0;
                case "MAXMP": return 1;
                case "ATT": return 2;
                case "DEF": return 3;
                case "SPD": return 4;
                case "VIT": return 5;
                case "WIS": return 6;
                case "DEX": return 7;
                default: return -1;
            }
        }

        public static string[] Words(string s)
        {
            return (s ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(w => w.Trim()).ToArray();
        }

        public static float[] Floats(string s)
        {
            return Words(s).Select(w => Float(w, 0f)).ToArray();
        }

        public static float Float(string s, float fallback)
        {
            float v;
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : fallback;
        }

        public static int Int(string s, int fallback)
        {
            if (string.IsNullOrEmpty(s)) return fallback;
            int v;
            if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                return int.TryParse(s.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v) ? v : fallback;
            return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : fallback;
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
