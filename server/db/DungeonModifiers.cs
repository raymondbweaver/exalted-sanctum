using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;

namespace db
{

public class DungeonModifierDef
{
    public DungeonModifierDef(XElement e)
    {
        Name = (string)e.Attribute("name");
        Boss = (string)e.Attribute("target") == "boss";
        Hp = Tiers((string)e.Attribute("hp"));
        Def = Tiers((string)e.Attribute("def"));
        Dmg = Tiers((string)e.Attribute("dmg"));
    }

    public string Name { get; private set; }
    public bool Boss { get; private set; }
    public float[] Hp { get; private set; }
    public float[] Def { get; private set; }
    public float[] Dmg { get; private set; }

    private static float[] Tiers(string list)
    {
        var t = new[] { 1f, 1f, 1f, 1f };
        if (string.IsNullOrEmpty(list)) return t;
        var parts = list.Split(',');
        for (int i = 0; i < t.Length && i < parts.Length; i++)
            t[i] = float.Parse(parts[i].Trim(), CultureInfo.InvariantCulture);
        return t;
    }
}

public class DungeonModifiers
{
    public static readonly DungeonModifiers None = new DungeonModifiers("", new List<KeyValuePair<DungeonModifierDef, int>>());

    private readonly List<KeyValuePair<DungeonModifierDef, int>> built;

    private DungeonModifiers(string text, List<KeyValuePair<DungeonModifierDef, int>> built, ModEffectTotals effects = null)
    {
        Text = text;
        this.built = built;
        Effects = effects;
    }

    public ModEffectTotals Effects { get; private set; }

    public string Text { get; private set; }

    public IEnumerable<string> Built { get { return built.Select(b => b.Key.Name + "_" + b.Value); } }

    public bool Any { get { return built.Count > 0; } }

    public bool Has(string name)
    {
        if (Text.Length == 0 || string.IsNullOrEmpty(name)) return false;
        int bar = Text.IndexOf('|');
        return (bar < 0 ? Text : Text.Substring(0, bar)).Split(';').Any(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));
    }

    public static DungeonModifiers Parse(string text, XmlData data)
    {
        text = (text ?? "").Trim();
        if (text.Length == 0) return None;
        string grade = "";
        int bar = text.IndexOf('|');
        if (bar >= 0)
        {
            grade = text.Substring(bar + 1).Trim();
            text = text.Substring(0, bar);
        }
        var names = text.Split(new[] { ';', ',', ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(n => n.Trim().ToUpperInvariant()).ToList();
        if (names.Count == 0 && grade.Length == 0) return None;
        var built = new List<KeyValuePair<DungeonModifierDef, int>>();
        foreach (var n in names)
        {
            int us = n.LastIndexOf('_');
            int tier;
            DungeonModifierDef def;
            if (us > 0 && int.TryParse(n.Substring(us + 1), NumberStyles.None, CultureInfo.InvariantCulture, out tier) && tier >= 1 && tier <= 4 &&
                data.DungeonModifiers.TryGetValue(n.Substring(0, us), out def))
                built.Add(new KeyValuePair<DungeonModifierDef, int>(def, tier));
        }
        return new DungeonModifiers(string.Concat(names.Select(n => n + ";")) + "|" + grade, built, data.ModEffects.For(names));
    }

    public void For(string objectId, XmlData data, out float hp, out float def, out float dmg)
    {
        hp = def = dmg = 1f;
        if (built.Count == 0 || objectId == null) return;
        bool boss = data.ModifierBosses.Contains(objectId), minion = data.ModifierMinions.Contains(objectId);
        foreach (var b in built)
        {
            if (b.Key.Boss ? !boss : !minion) continue;
            hp *= b.Key.Hp[b.Value - 1];
            def *= b.Key.Def[b.Value - 1];
            dmg *= b.Key.Dmg[b.Value - 1];
        }
    }

    public static int Stat(int value, float m)
    {
        if (Math.Abs(m - 1f) < 1e-7f || value <= 0) return value;
        float p = value * m;
        return (int)Math.Ceiling(p);
    }

    public static int Shot(int dmg, double m)
    {
        return (int)Math.Floor(dmg * m + 1e-6);
    }
}
}
// Last modified by raymond at 9:22 AM EST December 13th, 2026
