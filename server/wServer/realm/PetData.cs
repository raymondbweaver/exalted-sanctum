using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using ExaltedSanctum.Protocol;
using db;

namespace wServer.realm
{
    public class PetData
    {
        public static readonly string[] Rarities = { "Common", "Uncommon", "Rare", "Legendary", "Divine" };
        public static readonly int[] MaxLevels = { 30, 50, 70, 90, 100 };
        public const int MaxPets = 50;

        public class Form
        {
            public ushort Type;
            public string Id, Family, Rarity;
            public ushort DefaultSkin, FirstAbility;
            public bool Basic;
            public bool NoHatch;
        }

        public Dictionary<ushort, Form> Forms { get; } = new Dictionary<ushort, Form>();
        public Dictionary<ushort, string> SkinNames { get; } = new Dictionary<ushort, string>();
        public Dictionary<ushort, string> AbilityNames { get; } = new Dictionary<ushort, string>();

        public class Param
        {
            public double Min, Max;
            public string Curve, Text;
            public int[] RowLevels;
            public double[] RowValues;

            public double At(int level)
            {
                if (Curve == null) return Min;
                if (RowLevels == null) return PetRules.Curve(Curve, Min, Max, level);
                level = Math.Max(1, Math.Min(100, level));
                int fromL = 1;
                double fromV = Min;
                for (int i = 0; i <= RowLevels.Length; i++)
                {
                    int toL = i < RowLevels.Length ? RowLevels[i] : 100;
                    double toV = i < RowLevels.Length ? RowValues[i] : Max;
                    if (level <= toL) return toL == fromL ? toV : fromV + (toV - fromV) * (level - fromL) / (toL - fromL);
                    fromL = toL;
                    fromV = toV;
                }
                return Max;
            }
        }

        public class Behavior
        {
            public string Id, Base;
            public Dictionary<string, Param> Params { get; } = new Dictionary<string, Param>();

            public double Value(string name, int level, double fallback)
            {
                Param p;
                return Params.TryGetValue(name, out p) ? p.At(level) : fallback;
            }

            public string Text(string name)
            {
                Param p;
                return Params.TryGetValue(name, out p) ? p.Text : null;
            }
        }

        private static readonly Dictionary<string, string> behaviorOf = new Dictionary<string, string>
        {
            { "Heal", "Heal" }, { "Magic Heal", "MagicHeal" }, { "Attack Close", "AttackClose" }, { "Attack Mid", "AttackMid" },
            { "Attack Far", "AttackFar" }, { "Electric", "ElectricZap" }, { "Savage", "PetSavage" }, { "Decoy", "PetDecoy" },
            { "Rising Fury", "PetRisingFury" }
        };

        public Dictionary<ushort, Behavior> Behaviors { get; } = new Dictionary<ushort, Behavior>();

        private readonly XmlData data;

        private static PetData instance;

        public static PetData Get(XmlData data)
        {
            return instance ?? (instance = new PetData(data));
        }

        private PetData(XmlData data)
        {
            this.data = data;
            foreach (var kv in data.PetAbilities) AbilityNames[kv.Value] = kv.Key;
            foreach (var kv in data.PetAbilities)
            {
                string id;
                XElement e;
                if (behaviorOf.TryGetValue(kv.Key, out id) && data.PetBehaviors.TryGetValue(id, out e))
                    Behaviors[kv.Value] = ReadBehavior(data, e);
            }
            foreach (var kv in data.ObjectsOfClass("PetSkin"))
            {
                {
                    SkinNames[kv.Key] = kv.Value.Element("DisplayId")?.Value ?? kv.Value.Attribute("id").Value;
                    var family = kv.Value.Element("Family")?.Value;
                    if (family != null) skinFamilies[kv.Key] = family;
                }
            }
            foreach (var kv in data.ObjectsOfClass("Pet"))
            {
                var e = kv.Value;
                ushort skin, ability;
                if (!data.IdToObjectType.TryGetValue(e.Element("DefaultSkin")?.Value ?? "", out skin)) continue;
                data.PetAbilities.TryGetValue(e.Element("FirstAbility")?.Value ?? "", out ability);
                Forms[kv.Key] = new Form
                {
                    Type = kv.Key, Id = e.Attribute("id").Value, Family = e.Element("Family")?.Value ?? "",
                    Rarity = e.Element("Rarity")?.Value ?? "Common", DefaultSkin = skin, FirstAbility = ability,
                    Basic = e.Element("BasicPet") != null, NoHatch = e.Element("NoHatchOrFuse") != null
                };
            }
        }

        private static Behavior ReadBehavior(XmlData data, XElement e)
        {
            var b = new Behavior { Id = (string)e.Attribute("id"), Base = (string)e.Element("BaseBehavior")?.Attribute("id") };
            var ps = e.Element("Parameters");
            if (ps == null) return b;
            foreach (var p in ps.Elements())
            {
                if (p.Name == "Effect")
                {
                    foreach (var q in p.Elements()) b.Params["Effect." + q.Name.LocalName] = ReadParam(q);
                    continue;
                }
                b.Params[p.Name.LocalName] = ReadParam(p);
            }
            XElement proj;
            var pid = b.Text("ProjectileId");
            if (pid != null && data.PetProjectiles.TryGetValue(pid, out proj))
            {
                var pr = proj.Element("Projectile");
                b.Params["Damage"] = new Param
                {
                    Min = (double?)pr?.Element("MinDamage") ?? 0, Max = (double?)pr?.Element("MaxDamage") ?? 0, Curve = b.Text("DamageCurve") ?? "linear"
                };
            }
            foreach (var row in data.PetWikiRows.Where(r => (string)r.Attribute("behavior") == b.Id))
            {
                Param p;
                if (!b.Params.TryGetValue((string)row.Attribute("param") ?? "", out p) || p.Curve == null) continue;
                var pairs = ((string)row.Attribute("rows") ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => s.Split(':')).Where(s => s.Length == 2).Select(s => new { L = int.Parse(s[0]), V = Num(s[1]) }).OrderBy(s => s.L).ToList();
                if (pairs.Count == 0) continue;
                p.RowLevels = pairs.Select(s => s.L).ToArray();
                p.RowValues = pairs.Select(s => s.V).ToArray();
            }
            return b;
        }

        public string Describe(ushort ability, int level)
        {
            Behavior b;
            string name;
            AbilityNames.TryGetValue(ability, out name);
            if (!Behaviors.TryGetValue(ability, out b)) return (name ?? ability.ToString()) + " " + level + ": no behaviour";
            double v;
            var ps = b.Params.Where(kv => kv.Value.Curve != null || double.TryParse(kv.Value.Text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v))
                .Select(kv => kv.Key + " " + kv.Value.At(level).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture));
            return (name ?? b.Id) + " " + level + ": " + string.Join(", ", ps);
        }

        private static Param ReadParam(XElement p)
        {
            var param = new Param { Text = (string)p.Attribute("value") };
            double v;
            if (p.Attribute("min") != null)
            {
                param.Min = Num((string)p.Attribute("min"));
                param.Max = Num((string)p.Attribute("max"));
                param.Curve = (string)p.Attribute("curve") ?? "linear";
            }
            else if (param.Text != null && double.TryParse(param.Text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v))
                param.Min = v;
            return param;
        }

        private static double Num(string s)
        {
            double v;
            return double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v) ? v : 0;
        }

        public int FeedPower(ushort itemType)
        {
            int power;
            if (data.FeedPower.TryGetValue(itemType, out power)) return power;
            XElement e;
            if (!data.ObjectTypeToElement.TryGetValue(itemType, out e)) return 0;
            var f = e.Element("feedPower") ?? e.Element("FeedPower");
            return f != null && int.TryParse(f.Value, out power) ? power : 0;
        }

        public Form FusedForm(Form from, int rarity)
        {
            if (from == null || (rarity != PetRules.Rare && rarity != PetRules.Divine)) return from;
            string shape = rarity == PetRules.Divine ? "Divine" : "Rare";
            var forms = Forms.Values.Where(f => f.Family == from.Family && f.Rarity == shape).ToList();
            var basic = forms.Where(f => f.Basic).ToList();
            if (basic.Count > 0) forms = basic;
            lock (rand) return forms.Count == 0 ? from : forms[rand.Next(forms.Count)];
        }

        private static Random rand => wServer.logic.Behavior.Random;

        private readonly Dictionary<ushort, string> skinFamilies = new Dictionary<ushort, string>();

        public string SkinFamily(int skin)
        {
            string f;
            return skinFamilies.TryGetValue((ushort)skin, out f) ? f : null;
        }

        public Form FormForSkin(string family, int rarity, int skin)
        {
            string shape = rarity >= PetRules.Divine ? "Divine" : rarity >= PetRules.Rare ? "Rare" : "Common";
            var forms = Forms.Values.Where(f => f.Family == family && f.Rarity == shape).ToList();
            var own = forms.FirstOrDefault(f => f.DefaultSkin == skin);
            if (own != null) return own;
            var basic = forms.Where(f => f.Basic).ToList();
            if (basic.Count > 0) forms = basic;
            lock (rand) return forms.Count == 0 ? null : forms[rand.Next(forms.Count)];
        }

        public List<Form> Hatchable(string family, int rarity)
        {
            string shape = rarity >= PetRules.Rare ? "Rare" : "Common";
            var forms = Forms.Values.Where(f => f.Family == family && f.Rarity == shape && !f.NoHatch && (shape == "Rare" || f.FirstAbility != 0))
                .OrderBy(f => f.Type).ToList();
            var basic = forms.Where(f => f.Basic).ToList();
            return shape == "Rare" && basic.Count > 0 ? basic : forms;
        }

        public List<string> HatchableFamilies(int rarity)
        {
            return Forms.Values.Select(f => f.Family).Where(f => f != "" && f != "Restricted").Distinct().OrderBy(f => f)
                .Where(f => Hatchable(f, rarity).Count > 0).ToList();
        }

        public ushort FamilyFirstAbility(string family)
        {
            var own = Forms.Values.Where(f => f.Family == family && f.FirstAbility != 0).Select(f => f.FirstAbility).ToList();
            if (own.Count == 0) own = AbilityNames.Keys.ToList();
            lock (rand) return own[rand.Next(own.Count)];
        }

        public static int EggRarity(XElement egg)
        {
            int i = Array.IndexOf(Rarities, egg.Element("Rarity")?.Value ?? "");
            if (i >= 0) return i;
            int tier;
            return int.TryParse(egg.Element("Tier")?.Value, out tier) ? Math.Max(0, Math.Min(3, tier)) : 0;
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
