using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;
using ExaltedSanctum.Protocol;

namespace db
{
public class ProcEffect
{
    public static bool IsFamily(string tag)
    {
        return tag.StartsWith("On") && (tag.EndsWith("Activate") || tag == "OnPlayerKill" || tag == "OnMeterFull");
    }

    public ProcEffect(XElement elem, int index)
    {
        var inv = CultureInfo.InvariantCulture;
        Func<string, string> s = name => elem.Attribute(name) != null ? elem.Attribute(name).Value.Trim() : null;
        Func<string, float, float> f = (name, fallback) =>
        {
            float v;
            return s(name) != null && float.TryParse(s(name), NumberStyles.Float, inv, out v) ? v : fallback;
        };
        Func<string, ushort> number = text =>
        {
            int v;
            text = (text ?? "").Trim().ToLowerInvariant();
            return (ushort)(text.StartsWith("0x") && int.TryParse(text.Substring(2), NumberStyles.HexNumber, inv, out v) ? v
                : int.TryParse(text, NumberStyles.Integer, inv, out v) ? v : 0);
        };
        Func<string, uint?> color = ParseColor;
        Func<string, ushort[]> types = name => (s(name) ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(number).ToArray();

        Family = elem.Name.LocalName;
        Name = elem.Value.Trim();
        Index = index;
        Proc = f("proc", 1);
        CooldownMS = (int)(f("cooldown", 0) * 1000);
        MustWear = types("mustWear");
        MustNotWear = types("mustNotWear");
        MustNotWearAny = types("mustNotWearOR");
        AttackType = s("attackType");

        var required = new List<ConditionEffectIndex>();
        var states = new List<KeyValuePair<int, bool>>();
        bool unknown = false;
        foreach (var c in (s("requiredConditions") ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
        {
            ConditionEffectIndex ce;
            string stateStat;
            bool raise;
            if (ProcRule.StatState(c, out stateStat, out raise)) states.Add(new KeyValuePair<int, bool>(StatNames.Id(stateStat), raise));
            else if (ConditionEffect.TryParse(c, out ce)) required.Add(ce);
            else unknown = true;
        }
        RequiredConditions = required.ToArray();
        RequiredStatStates = states.ToArray();
        var none = new List<ConditionEffectIndex>();
        foreach (var c in (s("requiredConditionsNOR") ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
        {
            ConditionEffectIndex ce;
            if (ConditionEffect.TryParse(c, out ce)) none.Add(ce);
        }
        ForbiddenConditions = none.ToArray();
        HpBelow = f("hpMinThresholdRelative", 0);
        HpAbove = f("hpRequiredRelative", 0);
        HpAtMost = f("hpMinRelative", 0);
        MpBelow = f("manaMinThresholdRelative", 0);
        HpBelowPoints = (int)f("hpMinThreshold", 0);
        DamageThreshold = (int)f("damageThreshold", 0);
        ForClass = OurClass(number(s("class")));
        ManaCost = (int)f("manaCost", 0);
        ManaRequired = (int)f("manaRequired", 0);
        HpCost = (int)f("hpCost", 0);
        HpRequired = (int)f("hpRequired", 0);

        Type = number(s("type"));
        var owner = elem.Ancestors("Object").FirstOrDefault();
        bool ownProjectile = owner != null && owner.Element("Projectile") != null;
        if (Name == "BulletCreate" && s("type") == null && ownProjectile && IsFamily(Family)) Type = number(owner.Attribute("type")?.Value);
        NumShots = (int)f("numShots", 1);
        MinDistance = f("minDistance", 0);
        MaxDistance = f("maxDistance", MinDistance);
        HasDistance = s("minDistance") != null || s("maxDistance") != null;
        OffsetAngle = f("offsetAngle", 0);
        GapAngle = f("gapAngle", 0);
        GapTiles = f("gapTiles", 0);
        ArcGap = f("arcGap", 0);
        TargetMouse = s("targetMouse") == "true";
        TargetMouseOff = s("targetMouse") == "false";
        CenterObject = s("centerObject") != "false";
        ScalingStat = StatNames.Id(s("scalingStat"));
        ScalingMin = f("statModScalingMin", 0);
        ScalingDamage = f("statModDamage", 0);
        ScalingShots = f("statModNumShots", 0);
        ScaleProjs = (s("statModScaleProjs") ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(p => int.Parse(p.Trim(), inv)).ToArray();
        FixedDamage = (int)f("damage", 0);

        Amount = (int)f("amount", 0);
        Stat = StatNames.Id(s("stat"));
        DurationMS = (int)(f("duration", 0) * 1000);
        Channel = s("channel") ?? "stack";
        ConditionEffectIndex cond;
        if (s("effect") != null && ConditionEffect.TryParse(s("effect"), out cond)) Condition = cond;
        Radius = f("radius", 0);
        TotalDamage = (int)f("totalDamage", 0);
        ImpactDamage = (int)f("impactDamage", 0);
        ThrowTimeMS = (int)(f("throwTime", 1.5f) * 1000);

        Range = f("range", 0);
        Target = s("target") ?? "player";
        Center = s("center") ?? "player";
        ObjectId = s("objectId");
        LifetimeMS = (int)(f("lifeTime", 0) * 1000);
        MaxSpawnDistance = f("maxSpawnDistance", 0);
        PosJitter = f("posJitter", 0);
        SummonCost = f("summonCost", 0);
        DecoySpeed = f("speed", -1);
        AngleOffset = f("angleOffset", 0);
        Creep = s("creep") == "true";
        Distance = f("distance", 0);
        OnDashIndex = (int)f("onDashIndex", 0);
        Skin = number(s("skin"));

        TargetMouseRange = f("targetMouseRange", 0);
        var pos = (s("pos") ?? "").Split(',');
        float px = 0, py = 0;
        HasPos = pos.Length == 2 && float.TryParse(pos[0], NumberStyles.Float, inv, out px) && float.TryParse(pos[1], NumberStyles.Float, inv, out py);
        PosX = px;
        PosY = py;
        Color = color(s("color"));
        var blast = new List<ConditionEffectIndex>();
        if (Name == "EffectBlast")
        {
            foreach (var c in (s("condEffect") ?? s("effect") ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                ConditionEffectIndex ce;
                if (ConditionEffect.TryParse(c.Trim(), out ce)) blast.Add(ce);
                else unknown = true;
            }
            DurationMS = (int)(f("condDuration", f("duration", 0)) * 1000);
            if (Radius <= 0) Radius = Range;
        }
        BlastConditions = blast.ToArray();
        CollapseEffect = s("collapseEffect") == "true";
        Mult = f("mult", 1);
        AuraSelf = s("type") == "self";
        MaxTargets = (int)f("maxTargets", 0);
        ArcDegrees = f("arcDegrees", 60);
        AoeDamage = (int)f("aoeDamage", 0);
        AoeRange = f("aoeRange", 0);
        AoeMaxTargets = (int)f("aoeMaxTargets", 0);
        AoeTimeMS = (int)(f("aoeTime", 0) * 1000);
        UndeadId = s("undeadId");
        NumDead = (int)f("numDead", 1);
        if (Name == "DamageNova" || Name == "HealNova" || Name == "Lightning" || Name == "PoisonGrenade" || Name == "Trap")
            Activate = new ActivateEffect(elem);
        Hex = Name == "ApplyCondition" && s("effect") == "Hex";
        MinHex = (int)f("minHex", 0);
        MaxHex = (int)f("maxHex", 0);
        SpeedBoost = f("speedBoost", 1);
        LifeBoost = f("lifeBoost", 1);
        SelfOnly = s("selfOnly") == "true";
        AmountWorn = (int)f("amountWorn", 0);
        HealThreshold = f("healThreshhold", 0);
        if (Name == "VampireBlast" || Name == "Sneak")
            Activate = new ActivateEffect(elem);
        ConditionEffectIndex ended;
        if (Family == "OnConditionEndActivate" && s("requiredCondition") != null && ConditionEffect.TryParse(s("requiredCondition"), out ended))
            EndedCondition = ended;
        IgnoreFlat = f("ignoreFlat", 0);
        IgnorePerc = f("ignorePerc", 0);
        ScalingFlat = f("statModFlat", 0);
        ScalingPerc = f("statModPerc", 0);

        MinimumMeter = (int)f("minimumMeter", 0);
        MeterCost = (int)f("meterCost", 0);
        RuleRuns = ProcRule.Runs(Family, Name, a => elem.Attribute(a)?.Value, ownProjectile);
        Runs = RuleRuns && !unknown
            && (Name != "FillMeter" || AmountWorn > 0) && (Family != "OnConditionEndActivate" || EndedCondition != null)
            && (Name != "VampireBlast" || (Activate.TotalDamage > 0 && Activate.Radius > 0))
            && (Name != "Sneak" || (Activate.ConditionEffect != null && Activate.DurationMS > 0))
            && (Name != "LethalStrike" || DurationMS > 0)
            && (Name != "ConditionEffectSelf" || Condition != null) && (Name != "StatBoostSelf" || Stat >= 0)
            && (Name != "BulletCreate" || Type != 0)
            && (Name != "GenericActivate" || Condition != null || HpCost != 0) && (Name != "SpawnCreep" || ObjectId != null) && (Name != "Pet" || ObjectId != null)
            && (Name != "SelfTransform" || Skin != 0)
            && (Name != "ObjectToss" || ObjectId != null) && (Name != "EffectBlast" || (BlastConditions.Length > 0 && Radius > 0))
            && (Name != "DamageMultAura" || (Mult > 0 && DurationMS > 0)) && (Name != "StatBoostAura" || (Stat >= 0 && Range > 0))
            && (Name != "Lightning" || (TotalDamage > 0 && MaxTargets > 0)) && (Name != "RaiseDead" || UndeadId != null)
            && (Name != "Decoy" || !Creep || ObjectId != null)
            && (Name != "DamageNova" || Activate.MaxDamage > 0) && (Name != "HealNova" || Activate.Damage > 0)
            && (Name != "ApplyCondition" || Hex || Condition != null) && (Name != "ConditionEffectAura" || (Condition != null && Range > 0))
            && (Name != "BulletNova" || Type != 0) && (Name != "BoostRange" || DurationMS > 0)
            && (Name != "Trap" || Activate.Radius > 0);
    }

    public string Family { get; private set; }
    public string Name { get; private set; }
    public int Index { get; private set; }
    public bool Runs { get; private set; }
    public bool RuleRuns { get; private set; }
    public int MinimumMeter { get; private set; }
    public int MeterCost { get; private set; }

    public float Proc { get; private set; }
    public int CooldownMS { get; private set; }
    public ushort[] MustWear { get; private set; }
    public ushort[] MustNotWear { get; private set; }
    public ushort[] MustNotWearAny { get; private set; }
    public string AttackType { get; private set; }
    public ConditionEffectIndex[] RequiredConditions { get; private set; }
    public ConditionEffectIndex[] ForbiddenConditions { get; private set; }
    public KeyValuePair<int, bool>[] RequiredStatStates { get; private set; }
    public float HpBelow { get; private set; }
    public float HpAbove { get; private set; }
    public float HpAtMost { get; private set; }
    public float MpBelow { get; private set; }
    public int ManaCost { get; private set; }
    public int ManaRequired { get; private set; }
    public int HpCost { get; private set; }
    public int HpRequired { get; private set; }
    public int HpBelowPoints { get; private set; }
    public int DamageThreshold { get; private set; }
    public ushort ForClass { get; private set; }

    private static readonly HashSet<ushort> exaltClasses = new HashSet<ushort>
    {
        0x300, 0x307, 0x30e, 0x310, 0x31d, 0x31e, 0x31f, 0x320, 0x321, 0x322, 0x323, 0x324, 0x325, 0x326,
        0x311, 0x31c, 0x331, 0x332, 0x333,
    };

    public static ushort OurClass(ushort exalt)
    {
        return exalt == 0 ? (ushort)0 : exaltClasses.Contains(exalt) ? exalt : (ushort)0xffff;
    }

    public ushort Type { get; private set; }
    public int NumShots { get; private set; }
    public float MinDistance { get; private set; }
    public float MaxDistance { get; private set; }
    public bool HasDistance { get; private set; }
    public float OffsetAngle { get; private set; }
    public float GapAngle { get; private set; }
    public float GapTiles { get; private set; }
    public float ArcGap { get; private set; }
    public bool TargetMouse { get; private set; }
    public bool TargetMouseOff { get; private set; }
    public bool CenterObject { get; private set; }
    public int ScalingStat { get; private set; }
    public float ScalingMin { get; private set; }
    public float ScalingDamage { get; private set; }
    public float ScalingShots { get; private set; }
    public int[] ScaleProjs { get; private set; }
    public int FixedDamage { get; private set; }

    public int Amount { get; private set; }
    public int Stat { get; private set; }
    public int DurationMS { get; private set; }
    public string Channel { get; private set; }
    public ConditionEffectIndex? Condition { get; private set; }
    public float Radius { get; private set; }
    public int TotalDamage { get; private set; }
    public int ImpactDamage { get; private set; }
    public int ThrowTimeMS { get; private set; }

    public float Range { get; private set; }
    public string Target { get; private set; }
    public string Center { get; private set; }
    public string ObjectId { get; private set; }
    public int LifetimeMS { get; private set; }
    public float MaxSpawnDistance { get; private set; }
    public float PosJitter { get; private set; }
    public float SummonCost { get; private set; }
    public float DecoySpeed { get; private set; }
    public float AngleOffset { get; private set; }
    public bool Creep { get; private set; }
    public float Distance { get; private set; }
    public int OnDashIndex { get; private set; }
    public ushort Skin { get; private set; }

    public float TargetMouseRange { get; private set; }
    public bool HasPos { get; private set; }
    public float PosX { get; private set; }
    public float PosY { get; private set; }
    public uint? Color { get; private set; }
    public ConditionEffectIndex[] BlastConditions { get; private set; }
    public bool CollapseEffect { get; private set; }
    public float Mult { get; private set; }
    public bool AuraSelf { get; private set; }
    public int MaxTargets { get; private set; }
    public float ArcDegrees { get; private set; }
    public int AoeDamage { get; private set; }
    public float AoeRange { get; private set; }
    public int AoeMaxTargets { get; private set; }
    public int AoeTimeMS { get; private set; }
    public string UndeadId { get; private set; }
    public int NumDead { get; private set; }
    public ActivateEffect Activate { get; private set; }

    public static uint? ParseColor(string text)
    {
        uint v;
        text = (text ?? "").Trim().ToLowerInvariant();
        if (text.StartsWith("0x")) text = text.Substring(2);
        return text != "" && !text.StartsWith('-') && uint.TryParse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v) ? v & 0xffffff : (uint?)null;
    }
    public bool Hex { get; private set; }
    public int MinHex { get; private set; }
    public int MaxHex { get; private set; }
    public float SpeedBoost { get; private set; }
    public float LifeBoost { get; private set; }
    public bool SelfOnly { get; private set; }
    public int AmountWorn { get; private set; }
    public float HealThreshold { get; private set; }
    public ConditionEffectIndex? EndedCondition { get; private set; }
    public float IgnoreFlat { get; private set; }
    public float IgnorePerc { get; private set; }
    public float ScalingFlat { get; private set; }
    public float ScalingPerc { get; private set; }
}
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
