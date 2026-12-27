using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;

namespace db
{

public class DungeonModEffects
{
    private readonly Dictionary<string, XElement> mods = new Dictionary<string, XElement>(StringComparer.OrdinalIgnoreCase);

    public void Add(XElement root)
    {
        if (root.Name != "DungeonModEffects") return;
        foreach (var e in root.Elements("Mod")) mods[(string)e.Attribute("id")] = e;
    }

    public bool Has(string id) { return id != null && mods.ContainsKey(id); }

    public ModEffectTotals For(IEnumerable<string> ids)
    {
        ModEffectTotals t = null;
        foreach (var id in ids)
        {
            XElement e;
            if (!mods.TryGetValue(id, out e)) continue;
            if (t == null) t = new ModEffectTotals();
            t.Add(e);
        }
        return t;
    }
}

public sealed class ModDrop
{
    public double Mult;
    public string ItemId, ReqLabel, ExcludeLabel;
}

public sealed class ModSpawn
{
    public string Category, ReqLabel, ExcludeLabel;
    public double Prob;
    public bool PerPlayer;
}

public sealed class ModEffectTotals
{
    public readonly int[] StatAdd = new int[8];
    public readonly double[] StatMult = { 1, 1, 1, 1, 1, 1, 1, 1 };
    public double HealMult = 1, PetHealMult = 1, ManaMult = 1, PetManaMult = 1;
    public double CurrentHealthDamage;
    public double XpMult = 1, DustMult = 1;
    private readonly List<ModDrop> drops = new List<ModDrop>();
    private readonly List<string> unapplied = new List<string>();
    public IReadOnlyList<ModDrop> Drops { get { return drops; } }
    private readonly List<ModSpawn> spawns = new List<ModSpawn>();
    public IReadOnlyList<ModSpawn> Spawns { get { return spawns; } }
    private static readonly HashSet<string> BuiltSpawns = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { "ExaltedBanner", "Key_Fairy", "Bis", "ShattersEncore", "NobleBoss", "Damage_Orb", "Defense_Orb", "Frenzy_Orb" };
    private static readonly HashSet<string> ItemSpawns = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { "Chef", "Colorful", "Generous", "PetCollector", "MysteryStatPotion", "SkinHunter", "Souvenir_LOW", "Souvenir_MID", "Souvenir_HIG" };
    public IReadOnlyList<string> Unapplied { get { return unapplied; } }

    public bool ChangesStats
    {
        get
        {
            for (int i = 0; i < StatAdd.Length; i++) if (StatAdd[i] != 0) return true;
            for (int i = 0; i < StatMult.Length; i++) if (Math.Abs(StatMult[i] - 1) > 1e-9) return true;
            return false;
        }
    }

    public static int StatIndex(string stat)
    {
        switch (stat)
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

    private static double D(XElement e, string a)
    {
        return double.Parse((string)e.Attribute(a), CultureInfo.InvariantCulture);
    }

    private static string S(XElement e, string a)
    {
        var s = (string)e.Attribute(a);
        return string.IsNullOrEmpty(s) ? null : s;
    }

    internal void Add(XElement mod)
    {
        string id = (string)mod.Attribute("id");
        foreach (var e in mod.Elements())
        {
            switch (e.Name.LocalName)
            {
                case "Stat":
                case "StatMult":
                    int i = StatIndex((string)e.Attribute("stat"));
                    if (i < 0) { unapplied.Add(id + " " + e.Name.LocalName + " " + (string)e.Attribute("stat")); break; }
                    if (e.Name.LocalName == "Stat") StatAdd[i] += (int)D(e, "add");
                    else StatMult[i] *= D(e, "mult");
                    break;
                case "Heal":
                case "Mana":
                    AddRecovery(id, e, e.Name.LocalName == "Heal");
                    break;
                case "CurrentHealthDamage": CurrentHealthDamage += D(e, "share"); break;
                case "Xp":
                    if (S(e, "reqLabels") != null) unapplied.Add(id + " Xp for " + S(e, "reqLabels"));
                    else XpMult += D(e, "mult") - 1;
                    break;
                case "Dust": DustMult *= D(e, "mult"); break;
                case "Drop":
                    var d = new ModDrop { Mult = D(e, "mult"), ItemId = S(e, "itemId"), ReqLabel = S(e, "reqLabels"), ExcludeLabel = S(e, "excludeLabels") };
                    drops.Add(d);
                    break;
                case "SpecialSpawn":
                    var s = new ModSpawn { Category = S(e, "category"), Prob = D(e, "prob"), ReqLabel = S(e, "reqLabels"), ExcludeLabel = S(e, "excludeLabels"),
                        PerPlayer = (string)e.Attribute("perPlayer") == "true" };
                    if (s.Category != null && (s.PerPlayer ? ItemSpawns : BuiltSpawns).Contains(s.Category)) spawns.Add(s);
                    else unapplied.Add(id + " SpecialSpawn " + s.Category);
                    break;
            }
        }
    }

    private void AddRecovery(string id, XElement e, bool hp)
    {
        double m = D(e, "mult");
        var methods = ((string)e.Attribute("methods") ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).ToList();
        bool pets = methods.Contains("Pets");
        bool rest = methods.Any(s => s != "Pets");
        if (methods.Any(s => s != "Pets" && s != "Self" && s != "External" && s != "Regeneration" && s != "Potions"))
            unapplied.Add(id + " " + e.Name.LocalName + " methods " + (string)e.Attribute("methods"));
        if (rest && methods.Count < 5) unapplied.Add(id + " " + e.Name.LocalName + " applied to every heal, methods " + (string)e.Attribute("methods"));
        if (hp)
        {
            if (rest) HealMult *= m;
            if (pets) PetHealMult *= m;
        }
        else
        {
            if (rest) ManaMult *= m;
            if (pets) PetManaMult *= m;
        }
    }

    public double DropMult(string itemId, bool minion, ObjectDesc enemy)
    {
        double m = 1;
        for (int i = 0; i < drops.Count; i++)
        {
            var d = drops[i];
            if (d.ReqLabel == "MINION" ? !minion : d.ReqLabel != null && (enemy == null || !enemy.HasLabel(d.ReqLabel))) continue;
            if (d.ExcludeLabel != null && enemy != null && enemy.HasLabel(d.ExcludeLabel)) continue;
            if (d.ItemId != null && !string.Equals(d.ItemId, itemId, StringComparison.OrdinalIgnoreCase)) continue;
            m *= d.Mult;
        }
        return m;
    }

    public static int Times(int amount, double m)
    {
        if (Math.Abs(m - 1) < 1e-9) return amount;
        return (int)(amount * m + (amount >= 0 ? 1e-6 : -1e-6));
    }

    public string Describe()
    {
        var parts = new List<string>();
        string[] names = { "MAXHP", "MAXMP", "ATT", "DEF", "SPD", "VIT", "WIS", "DEX" };
        for (int i = 0; i < 8; i++)
        {
            if (StatAdd[i] != 0) parts.Add(names[i] + (StatAdd[i] > 0 ? "+" : "") + StatAdd[i]);
            if (Math.Abs(StatMult[i] - 1) > 1e-9) parts.Add(names[i] + "x" + F(StatMult[i]));
        }
        if (Math.Abs(HealMult - 1) > 1e-9) parts.Add("heal x" + F(HealMult));
        if (Math.Abs(PetHealMult - 1) > 1e-9) parts.Add("petheal x" + F(PetHealMult));
        if (Math.Abs(ManaMult - 1) > 1e-9) parts.Add("mana x" + F(ManaMult));
        if (Math.Abs(PetManaMult - 1) > 1e-9) parts.Add("petmana x" + F(PetManaMult));
        if (CurrentHealthDamage > 0) parts.Add("curhp " + F(CurrentHealthDamage));
        if (Math.Abs(XpMult - 1) > 1e-9) parts.Add("xp x" + F(XpMult));
        if (Math.Abs(DustMult - 1) > 1e-9) parts.Add("dust x" + F(DustMult));
        foreach (var d in Drops)
            parts.Add("drop" + (d.ItemId != null ? "[" + d.ItemId + "]" : "") + (d.ReqLabel != null ? "{" + d.ReqLabel + "}" : "") + " x" + F(d.Mult));
        foreach (var s in Spawns)
            parts.Add((s.PerPlayer ? "drop[" : "spawn[") + s.Category + "]" + (s.ReqLabel != null ? "{" + s.ReqLabel + "}" : "") + " p" + F(s.Prob));
        return string.Join(" ", parts);
    }

    private static string F(double d) { return d.ToString("0.####", CultureInfo.InvariantCulture); }
}
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
