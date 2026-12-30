using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using ExaltedSanctum.Protocol;

namespace db
{
[Flags]
public enum ConditionEffects : ulong
{
    Dead = 1 << 0,
    Quiet = 1 << 1,
    Weak = 1 << 2,
    Slowed = 1 << 3,
    Sick = 1 << 4,
    Dazed = 1 << 5,
    Stunned = 1 << 6,
    Blind = 1 << 7,
    Hallucinating = 1 << 8,
    Drunk = 1 << 9,
    Confused = 1 << 10,
    StunImmune = 1 << 11,
    Invisible = 1 << 12,
    Paralyzed = 1 << 13,
    Speedy = 1 << 14,
    Bleeding = 1 << 15,
    ArmorBrokenImmune = 1 << 16,
    Healing = 1 << 17,
    Damaging = 1 << 18,
    Berserk = 1 << 19,
    InCombat = 1 << 20,
    Stasis = 1 << 21,
    StasisImmune = 1 << 22,
    Invincible = 1 << 23,
    Invulnerable = 1 << 24,
    Armored = 1 << 25,
    ArmorBroken = 1 << 26,
    Hexed = 1 << 27,
    Unstable = 1 << 29,
    Darkness = 1 << 30,
    SlowedImmune = 1UL << 32,
    DazedImmune = 1UL << 33,
    ParalyzedImmune = 1UL << 34,
    Petrified = 1UL << 35,
    PetrifiedImmune = 1UL << 36,
    Curse = 1UL << 38,
    CurseImmune = 1UL << 39,
    HPBoost = 1UL << 40,
    MPBoost = 1UL << 41,
    AttBoost = 1UL << 42,
    DefBoost = 1UL << 43,
    SpdBoost = 1UL << 44,
    VitBoost = 1UL << 45,
    WisBoost = 1UL << 46,
    DexBoost = 1UL << 47,
    Silenced = 1UL << 48,
    Exposed = 1UL << 49,
    Energized = 1UL << 50,
    HPDebuff = 1UL << 51,
    MPDebuff = 1UL << 52,
    AttDebuff = 1UL << 53,
    DefDebuff = 1UL << 54,
    SpdDebuff = 1UL << 55,
    VitDebuff = 1UL << 56,
    WisDebuff = 1UL << 57,
    DexDebuff = 1UL << 58,
    Inspired = 1UL << 59,
    Drought = 1UL << 61,
    LethalStrike = 1UL << 62,
}

public enum ConditionEffectIndex
{
    Nothing = 0,
    Dead = 1,
    Quiet = 2,
    Weak = 3,
    Slowed = 4,
    Sick = 5,
    Dazed = 6,
    Stunned = 7,
    Blind = 8,
    Hallucinating = 9,
    Drunk = 10,
    Confused = 11,
    StunImmune = 12,
    Invisible = 13,
    Paralyzed = 14,
    Speedy = 15,
    Bleeding = 16,
    ArmorBrokenImmune = 17,
    Healing = 18,
    Damaging = 19,
    Berserk = 20,
    InCombat = 21,
    Stasis = 22,
    StasisImmune = 23,
    Invincible = 24,
    Invulnerable = 25,
    Armored = 26,
    ArmorBroken = 27,
    Hexed = 28,
    Unstable = 30,
    Darkness = 31,
    SlowedImmune = 32,
    DazedImmune = 33,
    ParalyzedImmune = 34,
    Petrified = 35,
    PetrifiedImmune = 36,
    Curse = 38,
    CurseImmune = 39,
    HPBoost = 40,
    MPBoost = 41,
    AttBoost = 42,
    DefBoost = 43,
    SpdBoost = 44,
    VitBoost = 45,
    WisBoost = 46,
    DexBoost = 47,
    Silenced = 48,
    Exposed = 49,
    Energized = 50,
    HPDebuff = 51,
    MPDebuff = 52,
    AttDebuff = 53,
    DefDebuff = 54,
    SpdDebuff = 55,
    VitDebuff = 56,
    WisDebuff = 57,
    DexDebuff = 58,
    Inspired = 59,
    Drought = 61,
    LethalStrike = 62
}

public class ConditionEffect
{
    public ConditionEffect()
    {
    }

    public ConditionEffect(XElement elem)
    {
        ConditionEffectIndex effect;
        Known = TryParse(elem.Value, out effect);
        Effect = effect;
        Name = elem.Value;
        if (elem.Attribute("duration") != null)
            DurationMS = (int)(float.Parse(elem.Attribute("duration").Value, System.Globalization.CultureInfo.InvariantCulture) * 1000);
        if (elem.Attribute("range") != null)
            Range = float.Parse(elem.Attribute("range").Value, System.Globalization.CultureInfo.InvariantCulture);
        var amount = elem.Attribute("amount") ?? elem.Attribute("bleedDamage");
        if (amount != null) Amount = float.Parse(amount.Value, System.Globalization.CultureInfo.InvariantCulture);
    }

    public ConditionEffectIndex Effect { get; set; }
    public float Amount { get; set; }
    public int DurationMS { get; set; }
    public float Range { get; set; }
    public bool Known { get; private set; } = true;
    public string Name { get; private set; }

    public static bool TryParse(string name, out ConditionEffectIndex effect)
    {
        effect = 0;
        if (string.IsNullOrWhiteSpace(name) || name.Contains(",")) return false;
        if (name.Trim().Equals("Nothing", StringComparison.OrdinalIgnoreCase)) return false;
        string key = name.Replace(" ", "").Trim();
        switch (key.ToLowerInvariant())
        {
            case "petrify": effect = ConditionEffectIndex.Petrified; return true;
            case "petrifyimmune": effect = ConditionEffectIndex.PetrifiedImmune; return true;
            case "slowimmune": effect = ConditionEffectIndex.SlowedImmune; return true;
            case "paralyzeimmune": effect = ConditionEffectIndex.ParalyzedImmune; return true;
            case "armorbreakimmune": effect = ConditionEffectIndex.ArmorBrokenImmune; return true;
            case "cursed": effect = ConditionEffectIndex.Curse; return true;
        }
        return Enum.TryParse(key, true, out effect) && Enum.IsDefined(typeof(ConditionEffectIndex), effect);
    }

    public static ConditionEffects Flag(ConditionEffectIndex effect) { return Flag((int)effect); }

    public static ConditionEffects Flag(int index) { return (ConditionEffects)ConditionWords.Bit(index); }
}

public static class StatNames
{
    public static int Id(string stat)
    {
        switch ((stat ?? "").Trim().ToUpperInvariant())
        {
            case "XP": return 6;
            case "MAXHP": return 0;
            case "MAXMP": return 3;
            case "ATT": return 20;
            case "DEF": return 21;
            case "SPD": return 22;
            case "VIT": return 26;
            case "WIS": return 27;
            case "DEX": return 28;
        }
        int id;
        return int.TryParse(stat, out id) ? id : -1;
    }
}

public class RelativeBoost
{
    public RelativeBoost(int stat, int relativeTo, float amount, bool ofBonus)
    {
        Stat = stat; RelativeTo = relativeTo; Amount = amount; OfBonus = ofBonus;
    }

    public int Stat { get; private set; }
    public int RelativeTo { get; private set; }
    public float Amount { get; private set; }
    public bool OfBonus { get; private set; }
}

public class MeterFill
{
    public MeterFill(XElement elem)
    {
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        AmountWorn = elem.Attribute("amountWorn") != null ? (int)float.Parse(elem.Attribute("amountWorn").Value, inv) : 0;
        Flat = elem.Attribute("wornFlat") == null || !elem.Attribute("wornFlat").Value.Trim().Equals("false", StringComparison.OrdinalIgnoreCase);
        Labels = elem.Attribute("labels") != null ? elem.Attribute("labels").Value.Split(',').Select(l => l.Trim()).ToArray() : new string[0];
    }

    public int AmountWorn { get; private set; }
    public bool Flat { get; private set; }
    public int Gain(int xp) { return Flat ? AmountWorn : AmountWorn * xp; }
    public string[] Labels { get; private set; }
}

public class Subattack
{
    public Subattack(XElement elem, XElement weapon)
    {
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        Func<string, float, float> w = (name, fallback) => weapon.Element(name) != null ? float.Parse(weapon.Element(name).Value, inv) : fallback;
        Func<string, float, float> f = (name, fallback) => elem.Element(name) != null ? float.Parse(elem.Element(name).Value, inv) : w(name, fallback);
        Index = elem.Attribute("index") != null ? Utils.FromString(elem.Attribute("index").Value) : 0;
        ProjectileId = elem.Attribute("projectileId") != null ? Utils.FromString(elem.Attribute("projectileId").Value) : 0;
        NumProjectiles = (int)f("NumProjectiles", 1);
        RateOfFire = f("RateOfFire", 1);
        ArcGap = elem.Element("ArcGap") != null ? float.Parse(elem.Element("ArcGap").Value, inv) : -1;
        DefaultAngle = elem.Element("defaultAngle") != null && elem.Element("DefaultAngle") == null ? float.Parse(elem.Element("defaultAngle").Value, inv) : f("DefaultAngle", 0);
        ReadOffset(elem.Element("PosOffset") != null ? elem : weapon, inv, out float ox, out float oy);
        PosOffsetX = ox; PosOffsetY = oy;
        BurstCount = (int)f("BurstCount", 0);
        BurstDelay = f("BurstDelay", 1);
        BurstMinDelay = f("BurstMinDelay", 0.6f);
        var incr = elem.Element("DefaultAngleIncr");
        if (incr != null)
        {
            AngleIncr = float.Parse(incr.Value, inv);
            AngleIncrMin = incr.Attribute("minAngle") != null ? float.Parse(incr.Attribute("minAngle").Value, inv) : 0;
            AngleIncrMax = incr.Attribute("maxAngle") != null ? float.Parse(incr.Attribute("maxAngle").Value, inv) : 0;
        }
        var patterns = new List<SubattackPattern>();
        foreach (var pe in elem.Elements("ProjectilePattern"))
        {
            Func<string, float, float> g = (name, fallback) => pe.Element(name) != null ? float.Parse(pe.Element(name).Value, inv) : fallback;
            ReadOffset(pe, inv, out float px, out float py);
            patterns.Add(new SubattackPattern
            {
                ProjectileId = pe.Attribute("projectileId") != null ? Utils.FromString(pe.Attribute("projectileId").Value) : ProjectileId,
                NumProjectiles = (int)g("NumProjectiles", NumProjectiles),
                ArcGap = g("ArcGap", ArcGap),
                DefaultAngle = DefaultAngle + g("DefaultAngle", g("defaultAngle", 0)),
                PosOffsetX = PosOffsetX + px,
                PosOffsetY = PosOffsetY + py,
            });
        }
        Patterns = patterns.ToArray();
    }

    static void ReadOffset(XElement elem, IFormatProvider inv, out float x, out float y)
    {
        var offset = elem.Element("PosOffset") != null ? elem.Element("PosOffset").Value.Split(',') : new string[0];
        x = offset.Length > 0 ? float.Parse(offset[0], inv) : 0;
        y = offset.Length > 1 ? float.Parse(offset[1], inv) : 0;
    }

    public int Index { get; private set; }
    public int ProjectileId { get; private set; }
    public int NumProjectiles { get; private set; }
    public float RateOfFire { get; private set; }
    public float ArcGap { get; private set; }
    public float DefaultAngle { get; private set; }
    public float PosOffsetX { get; private set; }
    public float PosOffsetY { get; private set; }
    public int BurstCount { get; private set; }
    public float BurstDelay { get; private set; }
    public float BurstMinDelay { get; private set; }
    public float AngleIncr { get; private set; }
    public float AngleIncrMin { get; private set; }
    public float AngleIncrMax { get; private set; }
    public SubattackPattern[] Patterns { get; private set; }

    public float BurstPause(int dex)
    {
        return BurstDelay + (BurstMinDelay - BurstDelay) * Math.Max(0, Math.Min(1, dex / 75f));
    }
}

public class SubattackPattern
{
    public int ProjectileId, NumProjectiles;
    public float ArcGap, DefaultAngle, PosOffsetX, PosOffsetY;
}

public class ShotBudget
{
    public float[] PerAttack;
    public float[] Burst;
    public float[] MaxOffset;
    public bool[] Fired;

    public float Rate(int kind, float attacksPerSecond, int dex)
    {
        float rate = 0;
        foreach (var src in sources)
        {
            float shots = src.Shots(kind);
            if (shots <= 0) continue;
            float perSecond = attacksPerSecond * src.RateOfFire;
            if (src.BurstCount > 1 && perSecond > 0)
                perSecond = src.BurstCount / Math.Max(src.BurstCount / perSecond, src.BurstPause(dex));
            rate += shots * perSecond;
        }
        return rate;
    }

    internal sealed class Source
    {
        public float RateOfFire, BurstDelay, BurstMinDelay;
        public int BurstCount;
        public SubattackPattern[] Patterns;
        public float Shots(int kind)
        {
            float n = 0;
            foreach (var p in Patterns) if (p.ProjectileId == kind) n += p.NumProjectiles;
            return n / Patterns.Length;
        }
        public float BurstPause(int dex)
        {
            return BurstDelay + (BurstMinDelay - BurstDelay) * Math.Max(0, Math.Min(1, dex / 75f));
        }
    }

    internal static List<Source> Sources(Item item)
    {
        var list = new List<Source>();
        if (item.Subattacks.Length > 0)
        {
            foreach (var s in item.Subattacks)
                list.Add(new Source
                {
                    RateOfFire = s.RateOfFire, BurstCount = s.BurstCount, BurstDelay = s.BurstDelay, BurstMinDelay = s.BurstMinDelay,
                    Patterns = s.Patterns.Length > 0 ? s.Patterns : new[] { new SubattackPattern { ProjectileId = s.ProjectileId, NumProjectiles = s.NumProjectiles, PosOffsetX = s.PosOffsetX, PosOffsetY = s.PosOffsetY } }
                });
        }
        else if (item.Projectiles.Length > 1)
            for (int k = 0; k < item.Projectiles.Length; k++)
                list.Add(new Source { RateOfFire = item.RateOfFire, Patterns = new[] { new SubattackPattern { ProjectileId = k, NumProjectiles = Math.Max(1, item.Projectiles[k].Shots) } } });
        else if (item.Projectiles.Length == 1)
            list.Add(new Source { RateOfFire = item.RateOfFire, Patterns = new[] { new SubattackPattern { ProjectileId = 0, NumProjectiles = Math.Max(1, item.NumProjectiles) } } });
        return list;
    }

    private readonly List<Source> sources;

    public ShotBudget(Item item)
    {
        int kinds = item.Projectiles.Length;
        PerAttack = new float[kinds]; Burst = new float[kinds]; MaxOffset = new float[kinds]; Fired = new bool[kinds];
        sources = Sources(item);
        foreach (var src in sources)
            for (int k = 0; k < kinds; k++)
            {
                float round = 0;
                foreach (var p in src.Patterns)
                    if (p.ProjectileId == k)
                    {
                        round += p.NumProjectiles;
                        float ahead = p.PosOffsetY + 0.3f;
                        MaxOffset[k] = Math.Max(MaxOffset[k], (float)Math.Sqrt(p.PosOffsetX * p.PosOffsetX + ahead * ahead));
                    }
                if (round <= 0) continue;
                Fired[k] = true;
                PerAttack[k] += src.Shots(k);
                Burst[k] += round * Math.Max(1, src.BurstCount);
            }
    }
}

public class ProjectileDesc
{
    public ProjectileDesc(XElement elem)
    {
        XElement n;
        if (elem.Attribute("id") != null)
            BulletType = Utils.FromString(elem.Attribute("id").Value);
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        ObjectId = elem.Element("ObjectId").Value;
        LifetimeMS = (int)float.Parse(elem.Element("LifetimeMS").Value, inv);
        Speed = elem.Element("Speed") != null ? (int)float.Parse(elem.Element("Speed").Value, inv) : 0;
        if ((n = elem.Element("Size")) != null)
            Size = Utils.FromString(n.Value);

        XElement dmg = elem.Element("Damage");
        if (dmg != null)
            MinDamage = MaxDamage = Utils.FromString(dmg.Value);
        else
        {
            MinDamage = Utils.FromString(elem.Element("MinDamage").Value);
            MaxDamage = Utils.FromString(elem.Element("MaxDamage").Value);
        }

        var effects = new List<ConditionEffect>();
        var unknown = new List<string>();
        int petStasis = 0;
        foreach (XElement i in elem.Elements("ConditionEffect"))
        {
            var effect = new ConditionEffect(i);
            if (i.Attribute("target")?.Value == "1")
            {
                if (effect.Known && effect.Effect == ConditionEffectIndex.Stasis) petStasis = Math.Max(petStasis, effect.DurationMS);
                else unknown.Add(effect.Name + " (pet)");
                continue;
            }
            if (effect.Known) effects.Add(effect);
            else unknown.Add(effect.Name);
        }
        PetStasisMS = petStasis;
        Effects = effects.ToArray();
        UnknownEffects = unknown.ToArray();

        MultiHit = elem.Element("MultiHit") != null;
        PassesCover = elem.Element("PassesCover") != null;
        if ((n = elem.Element("ShotProfile")) != null)
        {
            Cover = (string)n.Attribute("cover") ?? "normal";
            CoverOnly = new HashSet<string>(n.Elements("ObjectId").Select(o => o.Value));
            IgnoresNoGround = (string)n.Attribute("ground") == "none";
            if (n.Element("GroundId") != null) SeenOver = new HashSet<string>(n.Elements("GroundId").Select(o => o.Value));
        }
        ArmorPiercing = elem.Element("ArmorPiercing") != null;
        Boomerang = elem.Element("Boomerang") != null;

        n = elem.Element("Amplitude");
        if (n != null)
            Amplitude = float.Parse(n.Value, inv);
        else
            Amplitude = 0;
        n = elem.Element("Frequency");
        if (n != null)
            Frequency = float.Parse(n.Value, inv);
        else
            Frequency = 1;
        n = elem.Element("Magnitude");
        if (n != null)
            Magnitude = float.Parse(n.Value, inv);
        else
            Magnitude = 3;

        ProtectFromSink = elem.Element("ProtectFromSink") != null;
        Func<string, float> f = name => elem.Element(name) != null ? float.Parse(elem.Element(name).Value, inv) : 0f;
        CollisionMult = elem.Element("CollisionMult") != null ? f("CollisionMult") : 1f;
        CurrentHealthDamage = f("CurrentHealthDamage");
        MaxHealthDamage = f("MaxHealthDamage");
        if ((n = elem.Element("DamageMultiplier")) != null)
        {
            VulnerableMult = n.Attribute("mult") != null ? float.Parse(n.Attribute("mult").Value, inv) : 1f;
            VulnerableMS = n.Attribute("duration") != null ? (int)(float.Parse(n.Attribute("duration").Value, inv) * 1000) : 0;
        }
        else VulnerableMult = 1f;
        LeechLife = (n = elem.Element("LeechLife")) != null && n.Attribute("perc") != null ? float.Parse(n.Attribute("perc").Value, inv) : 0f;
        LaserDistance = f("Laser");
        GlowColor = (n = elem.Element("GlowColor")) != null ? Convert.ToInt32(n.Value.Trim(), 16) : 0xccff66;
        Acceleration = f("Acceleration");
        AccelerationDelay = f("AccelerationDelay");
        SpeedClamp = f("SpeedClamp");
        FaceDir = elem.Element("FaceDir") != null;
        Path = ProjectilePath.Read(name => elem.Element(name) != null ? elem.Element(name).Value : null);
        Shots = (n = elem.Element("Shots")) != null ? Utils.FromString(n.Value) : 1;
        ArcGap = (n = elem.Element("ArcGap")) != null ? float.Parse(n.Value, inv) : -1;
    }

    internal void Apply(Subattack sub)
    {
        Shots = sub.NumProjectiles;
        if (sub.ArcGap >= 0) ArcGap = sub.ArcGap;
    }

    public int BulletType { get; private set; }
    public bool AfterMove { get; internal set; }

    private Dictionary<long, bool> volleyAfterMove;

    private static long VolleyKey(int count, double gapDeg)
    {
        return count <= 1 ? 1L << 20 : ((long)count << 20) + (long)Math.Round(Math.Abs(gapDeg) * 10);
    }

    internal void SetVolleyAfterMove(int count, double gapDeg, bool after)
    {
        if (volleyAfterMove == null) volleyAfterMove = new Dictionary<long, bool>();
        volleyAfterMove[VolleyKey(count, gapDeg)] = after;
    }

    public bool StartsAfterMove(int count, double gapRadians)
    {
        bool after;
        if (volleyAfterMove != null && volleyAfterMove.TryGetValue(VolleyKey(count, gapRadians * 180 / Math.PI), out after)) return after;
        return AfterMove;
    }
    public string ObjectId { get; private set; }
    public int LifetimeMS { get; private set; }
    public float Speed { get; private set; }
    public int Size { get; private set; }
    public int MinDamage { get; private set; }
    public int MaxDamage { get; private set; }

    public ConditionEffect[] Effects { get; private set; }
    public int PetStasisMS { get; private set; }

    public bool MultiHit { get; private set; }
    public bool ProtectFromSink { get; private set; }
    public bool PassesCover { get; private set; }
    public string Cover { get; private set; }
    public HashSet<string> CoverOnly { get; private set; }
    public bool IgnoresNoGround { get; private set; }
    public HashSet<string> SeenOver { get; private set; }
    public bool ArmorPiercing { get; private set; }
    public bool Boomerang { get; private set; }

    public float Amplitude { get; private set; }
    public float Frequency { get; private set; }
    public float Magnitude { get; private set; }

    public float Acceleration { get; private set; }
    public float AccelerationDelay { get; private set; }
    public float SpeedClamp { get; private set; }
    public float CollisionMult { get; private set; }
    public float CurrentHealthDamage { get; private set; }
    public float MaxHealthDamage { get; private set; }
    public float VulnerableMult { get; private set; }
    public int VulnerableMS { get; private set; }
    public float LeechLife { get; private set; }
    public float LaserDistance { get; private set; }
    public int GlowColor { get; private set; }
    public bool FaceDir { get; private set; }
    public ProjectilePath Path { get; private set; }
    public int Shots { get; private set; }
    public float ArcGap { get; private set; }
    public string[] UnknownEffects { get; private set; }
}

public enum ActivateEffects
{
    Shoot,
    StatBoostSelf,
    StatBoostAura,
    BulletNova,
    ConditionEffectAura,
    ConditionEffectSelf,
    Heal,
    HealNova,
    Magic,
    MagicNova,
    Teleport,
    VampireBlast,
    Trap,
    StasisBlast,
    Decoy,
    Lightning,
    PoisonGrenade,
    ShurikenAbility,
    RemoveNegativeConditions,
    RemoveNegativeConditionsSelf,
    IncrementStat,
    Pet,
    Create,
    DazeBlast,
    ClearConditionEffectAura,
    ClearConditionEffectSelf,
    Dye,
    UnlockSkin,
    Backpack,
    DamageNova,
    EffectBlast,
    BulletCreate,
    DamageMultAura,
    DamageMultSelf,
    DetonateHex,
    BoostRange,
    GenericActivate,
    RaiseDead,
    ObjectToss,
    SpawnCreep,
    Sneak,
    LethalStrike,
    ChannelDash,
    Dash,
    UnlockForgeBlueprint,
    BoostForgeEnergy,
    IncreaseMaterialCap,
    CreatePet,
    UnlockPetSkin,
    Unlock,
    ExpandSeasonalVault,
    ExpandSeasonalPotion,
    AddDust,
    IncreaseDustCap,
    UnlockTitle,
    UnlockGravestone,
    UnlockEntrance,
    Shader,
    PetShader,
    ChangeObject,
    Exchange,
    LevelTwenty,
    ShowInfoPopup,
    CreateObject,
    SelfTransform,
    GroupTransform,
    MarkAndTeleport,
    OpenChest,
    MysteryDyes,
    Emote,
    StartAccelerator,
    Unknown
}

public class StatScaling
{
    private readonly Dictionary<string, float> mods = new Dictionary<string, float>();

    public int Stat { get; private set; }
    public float Min { get; private set; }

    public static StatScaling Read(XElement elem)
    {
        var stat = elem.Attribute("scalingStat");
        if (stat == null || StatNames.Id(stat.Value) < 0) return null;
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        var s = new StatScaling { Stat = StatNames.Id(stat.Value) };
        foreach (var a in elem.Attributes())
        {
            float v;
            if (!a.Name.LocalName.StartsWith("statMod") || !float.TryParse(a.Value, System.Globalization.NumberStyles.Float, inv, out v)) continue;
            if (a.Name.LocalName == "statModScalingMin") s.Min = v;
            else s.mods[a.Name.LocalName] = v;
        }
        return s;
    }

    public float Mod(string name)
    {
        float v;
        return mods.TryGetValue(name, out v) ? v : 0;
    }

    public float Over(float statValue)
    {
        return Math.Max(0, statValue - Min);
    }
}

public class ActivateEffect
{
    public ActivateEffect(XElement elem)
    {
        ActivateEffects effect;
        Effect = Enum.TryParse(elem.Value, out effect) ? effect : ActivateEffects.Unknown;
        if (elem.Value == "CreatePortal") Effect = ActivateEffects.Create;
        Name = elem.Value;
        if (elem.Attribute("stat") != null)
            Stats = StatNames.Id(elem.Attribute("stat").Value);

        if (elem.Attribute("amount") != null)
            Amount = Utils.FromString(elem.Attribute("amount").Value);

        if (elem.Attribute("range") != null)
            Range = float.Parse(elem.Attribute("range").Value);
        if (elem.Attribute("duration") != null)
            DurationMS = (int)(float.Parse(elem.Attribute("duration").Value) * 1000);
        Channel = elem.Attribute("channel")?.Value;
        OnlyIn = elem.Attribute("onlyIn")?.Value;

        ConditionEffectIndex condition;
        if (elem.Attribute("effect") != null && global::db.ConditionEffect.TryParse(elem.Attribute("effect").Value.Split(',')[0], out condition))
            ConditionEffect = condition;
        if (elem.Attribute("condEffect") != null && global::db.ConditionEffect.TryParse(elem.Attribute("condEffect").Value.Split(',')[0], out condition))
            ConditionEffect = condition;
        if (elem.Attribute("conditionEffect") != null && global::db.ConditionEffect.TryParse(elem.Attribute("conditionEffect").Value, out condition))
            ConditionEffect = condition;

        if (elem.Attribute("condDuration") != null)
            EffectDuration = float.Parse(elem.Attribute("condDuration").Value);
        else if (Effect == ActivateEffects.PoisonGrenade && elem.Attribute("effectDuration") != null)
            EffectDuration = float.Parse(elem.Attribute("effectDuration").Value, System.Globalization.CultureInfo.InvariantCulture);

        if (elem.Attribute("maxDistance") != null)
            MaximumDistance = (int)float.Parse(elem.Attribute("maxDistance").Value, System.Globalization.CultureInfo.InvariantCulture);

        if (elem.Attribute("radius") != null)
            Radius = float.Parse(elem.Attribute("radius").Value);

        if (elem.Attribute("totalDamage") != null)
            TotalDamage = Utils.FromString(elem.Attribute("totalDamage").Value);

        if (elem.Attribute("objectId") != null)
            ObjectId = elem.Attribute("objectId").Value;

        if (elem.Attribute("angleOffset") != null)
            AngleOffset = Utils.FromString(elem.Attribute("angleOffset").Value);

        if (elem.Attribute("maxTargets") != null)
            MaxTargets = Utils.FromString(elem.Attribute("maxTargets").Value);

        if (elem.Attribute("id") != null)
            Id = elem.Attribute("id").Value;

        if (elem.Attribute("dungeonName") != null)
            DungeonName = elem.Attribute("dungeonName").Value;

        TargetId = (string)elem.Attribute("targetId");
        NewId = (string)elem.Attribute("newId");
        OnlyInArea = (string)elem.Attribute("onlyInArea");
        PredefinedDungeonMods = (string)elem.Attribute("predefinedDungeonMods");
        InheritDungeonMods = elem.Attribute("inheritDungeonMods")?.Value == "true";
        ReadOnlyMods = (string)elem.Attribute("readonlymods") == "true";
        CustomString = (string)elem.Attribute("customString");
        RetainItem = (string)elem.Attribute("retainItem") == "true";
        MaterialType = (string)elem.Attribute("materialType");
        StorageSlot = (string)elem.Attribute("slot");
        DustType = (string)elem.Attribute("dustType");
        AcceleratorId = (string)elem.Attribute("acceleratorId");
        AcceleratorLabels = ((string)elem.Attribute("labels") ?? "").Replace(" ", "");
        DustTypes = ((string)elem.Attribute("dustTypes") ?? "").Replace(" ", "");
        TimeStack = (string)elem.Attribute("timeStack") == "true";
        DisplayText = (string)elem.Attribute("display") ?? "";

        if (elem.Attribute("skinType") != null)
            SkinType = Utils.FromString(elem.Attribute("skinType").Value);
        if (elem.Attribute("titleType") != null)
            TitleType = Utils.FromString(elem.Attribute("titleType").Value);
        if (elem.Attribute("gravestoneType") != null)
            GravestoneType = Utils.FromString(elem.Attribute("gravestoneType").Value);

        var inv = System.Globalization.CultureInfo.InvariantCulture;
        Func<string, float> f = name => elem.Attribute(name) != null ? float.Parse(elem.Attribute(name).Value, inv) : 0f;
        NumShots = (int)f("numShots");
        MinDamage = (int)f("minDamage"); MaxDamage = Math.Max(MinDamage, (int)f("maxDamage"));
        ActivationCount = (int)f("activationCount"); TimeMS = (int)(f("time") * 1000);
        Damage = (int)f("damage");
        IgnoreDef = elem.Attribute("ignoreDef")?.Value == "true";
        float ignored;
        IgnoreDefAmount = float.TryParse(elem.Attribute("ignoreDef")?.Value, System.Globalization.NumberStyles.Float, inv, out ignored) ? ignored : 0;
        Heal = (int)f("heal");
        HealRange = f("healRange");
        HitsForSelfPuri = (int)f("hitsForSelfPuri");
        HitsForGroupPuri = (int)f("hitsForGroupPuri");
        HitsForSelfEffect = (int)f("hitsForSelfEffect");
        if (elem.Attribute("allyCondEffect") != null && global::db.ConditionEffect.TryParse(elem.Attribute("allyCondEffect").Value, out condition))
            AllyCondEffect = condition;
        AllyCondDurationMS = (int)((elem.Attribute("allyCondDuration") != null ? f("allyCondDuration") : f("condDuration")) * 1000);
        CancelTimeMS = (int)(f("cancelTime") * 1000);
        ChannelTimeMS = (int)f("channelTime");
        MinDistance = f("minDistance");
        MaxDistance = f("maxDistance");
        DashSpeed = f("speed");
        Width = elem.Attribute("width") != null ? f("width") : 1;
        PostCondDurationMS = (int)(f("postCondDuration") * 1000);
        EffectDurationMS = (int)(f("effectDuration") * 1000);
        CooldownMS = (int)(f("cooldown") * 1000);
        AmountPerEnemy = (elem.Attribute("amountPerEnemy")?.Value ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(v => float.Parse(v.Trim(), inv)).ToArray();
        Multiplied = elem.Attribute("effect")?.Value == "Multiplied";
        Color = ProcEffect.ParseColor(elem.Attribute("color")?.Value);
        AtPlayer = elem.Attribute("center")?.Value == "player" || elem.Attribute("targetMouse")?.Value == "false";
        if (Name == "BulletCreate" || Name == "EffectBlast" || Name == "RaiseDead" || Name == "ObjectToss" || Name == "SpawnCreep" || Name == "Pet")
            Proc = new ProcEffect(elem, -1);
        ScaleProjs = (elem.Attribute("statModScaleProjs")?.Value ?? "").Split(',').Select(p => p.Trim())
            .Where(p => p.Length > 0).Select(p => int.Parse(p, inv)).ToArray();
        DecoySpeed = elem.Attribute("speed") != null ? f("speed") : -1;
        DecoyDistance = f("distance");
        PosOffset = f("posOffset");
        TrapPierces = elem.Attribute("armorPierce")?.Value == "true";
        string trapObject = Effect == ActivateEffects.Trap ? elem.Attribute("objectType")?.Value : null;
        if (trapObject != null) TrapObject = (ushort)Utils.FromString(trapObject);
        Scaling = StatScaling.Read(elem);
        TransformSkin = elem.Attribute("skin") != null ? Utils.FromString(elem.Attribute("skin").Value) : -1;
        IgnoreFlat = f("ignoreFlat");
        IgnorePerc = f("ignorePerc");
        MaxWaitMS = (int)(f("maxWait") * 1000);
        ClassIds = (elem.Attribute("classId")?.Value ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(v => (int)ProcEffect.OurClass(ushort.Parse(v.Trim(), inv))).ToArray();

        Mult = elem.Attribute("mult") != null ? f("mult") : 1;
        AuraSelf = Name == "DamageMultSelf" || elem.Attribute("type")?.Value == "self";
        BaseDamage = f("baseDamage");
        StackDamage = f("stackDamage");
        StackMultiplier = f("stackMultiplier");
        if (elem.Attribute("checkExistingEffect") != null && global::db.ConditionEffect.TryParse(elem.Attribute("checkExistingEffect").Value, out condition))
            CheckExistingEffect = condition;
        SpeedBoost = elem.Attribute("speedBoost") != null ? f("speedBoost") : 1;
        LifeBoost = elem.Attribute("lifeBoost") != null ? f("lifeBoost") : 1;
        SelfOnly = elem.Attribute("selfOnly")?.Value == "true";
        Target = elem.Attribute("target")?.Value ?? "player";
        Center = elem.Attribute("center")?.Value ?? "player";
        VisualEffect = elem.Attribute("visualEffect") != null ? (int)f("visualEffect") : 0;
        UseWisMod = elem.Attribute("useWisMod")?.Value == "true";
        HeldEffectNamed = elem.Attribute("effect") != null;
        ManaRegenWhileHeld = elem.Attribute("enableManaRegen")?.Value == "true";
        PetManaHealWhileHeld = elem.Attribute("enablePetManaHealing")?.Value != "false";
        GenericManaHealWhileHeld = elem.Attribute("enableGenericManaHealing")?.Value != "false";
        ThrowTimeMS = elem.Attribute("throwTime") != null ? (int)(f("throwTime") * 1000) : 1500;
        ImpactDamage = (int)f("impactDamage");
        DamageBoost = elem.Attribute("damageBoost") != null ? f("damageBoost") : 1;
        ArmTimeMS = (int)(f("armTime") * 1000);
        Sensitivity = f("sensitivity");
        BombDamage = (int)f("bombDamage"); BombDelayMS = (int)(f("bombDelay") * 1000); BombRadius = f("bombRadius");
        BombCount = (int)f("bombCount"); BombTriggerCount = (int)f("bombTriggerCount"); BombTriggerPeriodMS = (int)(f("bombTriggerPeriod") * 1000);
        BombCondDurationMS = (int)(f("bombCondEffectDuration") * 1000);
        if (elem.Attribute("bombCondEffect") != null && global::db.ConditionEffect.TryParse(elem.Attribute("bombCondEffect").Value.Split(',')[0], out condition))
            BombCondition = condition;
        TrapCondNone = elem.Attribute("condEffect") != null && ConditionEffect == null;
        DecrDamage = f("decrDamage");
        ArcDegrees = elem.Attribute("arcDegrees") != null ? f("arcDegrees") : 0;
        AoeDamage = (int)f("aoeDamage"); AoeRange = f("aoeRange"); AoeMaxTargets = (int)f("aoeMaxTargets");
        AoeTimeMS = (int)(f("aoeTime") * 1000); AoeActivationCount = (int)f("aoeActivationCount");
        AoeArmorPierce = elem.Attribute("aoeArmorPierce")?.Value == "true";
        if (elem.Attribute("aoeEffect") != null && global::db.ConditionEffect.TryParse(elem.Attribute("aoeEffect").Value.Split(',')[0], out condition))
            AoeCondition = condition;
        WisMin = elem.Attribute("wisMin") != null ? f("wisMin") : 50;
        WisDamageBase = f("wisDamageBase"); WisPerTarget = f("wisPerTarget"); WisPerDuration = f("wisPerDuration");
        WisAmountBase = f("wisAmountBase"); WisRangeBase = f("wisRangeBase"); WisPerRad = f("wisPerRad");
        string col = (elem.Attribute("color")?.Value ?? "").Trim().ToLowerInvariant();
        if (col.StartsWith("0x")) col = col.Substring(2);
        uint rgb;
        if (col != "" && !col.StartsWith('-') && uint.TryParse(col, System.Globalization.NumberStyles.HexNumber, inv, out rgb)) Color = rgb & 0xffffff;
    }

    private static readonly HashSet<ActivateEffects> rangeKinds = new HashSet<ActivateEffects>
        { ActivateEffects.ConditionEffectAura, ActivateEffects.HealNova, ActivateEffects.MagicNova, ActivateEffects.StatBoostAura };

    public ActivateEffect ScaledFor(float statValue)
    {
        float over = Scaling != null ? Scaling.Over(statValue) : 0;
        if (over <= 0) return this;
        var e = (ActivateEffect)MemberwiseClone();
        Func<string, float> add = name => Scaling.Mod(name) * over;
        Func<string, int> whole = name => (int)Math.Floor(add(name) + 1e-4f);
        switch (Effect)
        {
            case ActivateEffects.Shoot:
            case ActivateEffects.BulletNova:
            case ActivateEffects.ShurikenAbility:
            case ActivateEffects.Decoy:
            case ActivateEffects.BulletCreate:
            case ActivateEffects.RaiseDead:
            case ActivateEffects.SpawnCreep:
                e.DamageBonus = whole("statModDamage");
                break;
            case ActivateEffects.DamageNova:
                e.MinDamage += whole("statModDamage");
                e.MaxDamage += whole("statModDamage");
                e.ActivationCount += whole("statModActivationCount");
                e.TimeMS += (int)(add("statModTime") * 1000);
                break;
            case ActivateEffects.HealNova:
                e.Damage += whole("statModDamage");
                break;
            case ActivateEffects.Trap:
                e.TotalDamage += whole("statModTrapDamage");
                e.Radius += add("statModTrapRadius");
                e.EffectDuration += add("statModTrapCondDuration");
                e.BombDamage += whole("statModBombDamage");
                e.BombRadius += add("statModBombRadius");
                e.BombCount += whole("statModBombCount");
                e.BombCondDurationMS += (int)(add("statModBombCondDuration") * 1000);
                break;
            case ActivateEffects.PoisonGrenade:
                e.TotalDamage += whole("statModDamage");
                e.ImpactDamage += whole("statModImpactDamage");
                e.DamageBoost += add("statModDamageBoost");
                break;
            case ActivateEffects.Lightning:
                e.TotalDamage += whole("statModDamage");
                e.AoeRange += add("statModRadius");
                if (Scaling.Mod("statModPerTarget") >= 1) e.MaxTargetsBonus = (int)(over / Scaling.Mod("statModPerTarget"));
                break;
            case ActivateEffects.DetonateHex:
                e.BaseDamage += add("statModBaseDamage");
                e.StackDamage += add("statModStackDamage");
                break;
            default:
                e.TotalDamage += whole("statModDamage");
                break;
        }
        if (NumShots > 0) e.NumShots += whole("statModNumShots");
        e.Amount += whole("statModAmount");
        if (Effect == ActivateEffects.Lightning) { }
        else if (rangeKinds.Contains(Effect)) e.Range += add("statModRadius");
        else e.Radius += add("statModRadius");
        e.DurationMS += (int)(add("statModDuration") * 1000);
        return e;
    }

    public ActivateEffect WisFor(int wis)
    {
        if (WisMin < 0 || WisMin >= 9999 || wis <= WisMin) return this;
        float over = wis - WisMin;
        var e = (ActivateEffect)MemberwiseClone();
        e.Amount += (int)Math.Floor(over * WisAmountBase + 1e-4f);
        e.Range += WisRangeBase > 0 && Range > 0 ? over * WisRangeBase : 0;
        if (WisPerDuration >= 1 && WisPerDuration < 100000)
        {
            if (DurationMS > 0) e.DurationMS += (int)(over / WisPerDuration * 1000);
            if (EffectDuration > 0) e.EffectDuration += over / WisPerDuration;
        }
        if (WisPerRad >= 1 && Radius > 0) e.Radius += over / WisPerRad;
        bool statDamage = Scaling != null && Scaling.Mod("statModDamage") > 0;
        if (WisDamageBase > 0 && !statDamage) e.TotalDamage += (int)(WisDamageBase * over / 50);
        bool statTargets = Scaling != null && Scaling.Mod("statModPerTarget") > 0;
        if (Effect == ActivateEffects.Lightning && WisPerTarget >= 1 && !statTargets) e.MaxTargetsBonus += (int)(over / WisPerTarget);
        return e;
    }

    public StatScaling Scaling { get; private set; }
    public int DamageBonus { get; private set; }
    public int NumShots { get; private set; }
    public float DecoySpeed { get; private set; }
    public float DecoyDistance { get; private set; }
    public float PosOffset { get; private set; }
    public bool TrapPierces { get; private set; }
    public ushort TrapObject { get; private set; }

    public int MinDamage { get; private set; }
    public int MaxDamage { get; private set; }
    public int ActivationCount { get; private set; }
    public int TimeMS { get; private set; }
    public int Damage { get; private set; }
    public bool IgnoreDef { get; private set; }
    public float IgnoreDefAmount { get; private set; }
    public int TransformSkin { get; private set; }
    public float IgnoreFlat { get; private set; }
    public float IgnorePerc { get; private set; }
    public int MaxWaitMS { get; private set; }
    public int[] ClassIds { get; private set; }
    public int Heal { get; private set; }
    public float HealRange { get; private set; }
    public int HitsForSelfPuri { get; private set; }
    public int HitsForGroupPuri { get; private set; }
    public int HitsForSelfEffect { get; private set; }
    public ConditionEffectIndex? AllyCondEffect { get; private set; }
    public int AllyCondDurationMS { get; private set; }
    public int CancelTimeMS { get; private set; }
    public int ChannelTimeMS { get; private set; }
    public float MinDistance { get; private set; }
    public float MaxDistance { get; private set; }
    public float DashSpeed { get; private set; }
    public float Width { get; private set; }
    public int PostCondDurationMS { get; private set; }
    public int EffectDurationMS { get; private set; }
    public int CooldownMS { get; private set; }
    public float[] AmountPerEnemy { get; private set; }
    public bool Multiplied { get; private set; }
    public uint? Color { get; private set; }
    public bool AtPlayer { get; private set; }
    public ProcEffect Proc { get; private set; }
    public int[] ScaleProjs { get; private set; }

    public ActivateEffects Effect { get; private set; }
    public string Name { get; private set; }
    public int Stats { get; private set; }
    public int Amount { get; private set; }
    public float Range { get; private set; }
    public int DurationMS { get; private set; }
    public string Channel { get; private set; }
    public string OnlyIn { get; private set; }
    public ConditionEffectIndex? ConditionEffect { get; private set; }
    public float EffectDuration { get; private set; }
    public int MaximumDistance { get; private set; }
    public float Radius { get; private set; }
    public int TotalDamage { get; private set; }
    public string ObjectId { get; private set; }
    public int AngleOffset { get; private set; }
    public int MaxTargets { get; private set; }
    public string Id { get; private set; }
    public string DungeonName { get; private set; }
    public string TargetId { get; private set; }
    public string NewId { get; private set; }
    public string OnlyInArea { get; private set; }
    public string PredefinedDungeonMods { get; private set; }
    public bool InheritDungeonMods { get; private set; }
    public bool ReadOnlyMods { get; private set; }
    public string CustomString { get; private set; }
    public bool RetainItem { get; private set; }
    public string MaterialType { get; private set; }
    public string StorageSlot { get; private set; }
    public string DustType { get; private set; }
    public string AcceleratorId { get; private set; }
    public string AcceleratorLabels { get; private set; }
    public string DustTypes { get; private set; }
    public bool TimeStack { get; private set; }
    public string DisplayText { get; private set; }
    public int SkinType { get; private set; }
    public int TitleType { get; private set; }
    public int GravestoneType { get; private set; }

    public float Mult { get; private set; }
    public bool AuraSelf { get; private set; }
    public float BaseDamage { get; private set; }
    public float StackDamage { get; private set; }
    public float StackMultiplier { get; private set; }
    public ConditionEffectIndex? CheckExistingEffect { get; private set; }
    public float SpeedBoost { get; private set; }
    public float LifeBoost { get; private set; }
    public bool SelfOnly { get; private set; }
    public string Target { get; private set; }
    public string Center { get; private set; }
    public int VisualEffect { get; private set; }
    public bool UseWisMod { get; private set; }
    public bool HeldEffectNamed { get; private set; }
    public bool ManaRegenWhileHeld { get; private set; }
    public bool PetManaHealWhileHeld { get; private set; }
    public bool GenericManaHealWhileHeld { get; private set; }
    public int ThrowTimeMS { get; private set; }
    public int ImpactDamage { get; private set; }
    public float DamageBoost { get; private set; }
    public int ArmTimeMS { get; private set; }
    public float Sensitivity { get; private set; }
    public int BombDamage { get; private set; }
    public int BombDelayMS { get; private set; }
    public float BombRadius { get; private set; }
    public int BombCount { get; private set; }
    public int BombTriggerCount { get; private set; }
    public int BombTriggerPeriodMS { get; private set; }
    public ConditionEffectIndex? BombCondition { get; private set; }
    public int BombCondDurationMS { get; private set; }
    public bool TrapCondNone { get; private set; }
    public float DecrDamage { get; private set; }
    public float ArcDegrees { get; private set; }
    public int AoeDamage { get; private set; }
    public float AoeRange { get; private set; }
    public int AoeMaxTargets { get; private set; }
    public int AoeTimeMS { get; private set; }
    public int AoeActivationCount { get; private set; }
    public bool AoeArmorPierce { get; private set; }
    public ConditionEffectIndex? AoeCondition { get; private set; }
    public float WisMin { get; private set; }
    public float WisDamageBase { get; private set; }
    public float WisPerTarget { get; private set; }
    public float WisPerDuration { get; private set; }
    public float WisAmountBase { get; private set; }
    public float WisRangeBase { get; private set; }
    public float WisPerRad { get; private set; }
    public int MaxTargetsBonus { get; private set; }
}

public class AbilityDesc
{
    public AbilityDesc(XElement elem, int firstProcIndex, int itemMpCost)
    {
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        Func<string, float> secs = name => elem.Element(name) != null ? float.Parse(elem.Element(name).Value, inv) : 0;
        Name = elem.Attribute("name")?.Value ?? "";
        AttackIndex = elem.Attribute("attackIndex") != null ? int.Parse(elem.Attribute("attackIndex").Value) : 0;
        ActivateEffects = elem.Elements("Activate").Select(i => new ActivateEffect(i)).ToArray();
        var procs = new List<ProcEffect>();
        foreach (XElement i in elem.Elements())
            if (ProcEffect.IsFamily(i.Name.LocalName))
                procs.Add(new ProcEffect(i, firstProcIndex + procs.Count));
        Procs = procs.ToArray();
        MpCost = elem.Element("MpCost") != null ? Utils.FromString(elem.Element("MpCost").Value) : itemMpCost;
        MpEndCost = elem.Element("MpEndCost") != null ? Utils.FromString(elem.Element("MpEndCost").Value) : -1;
        MpCostPerSecond = elem.Element("MpCostPerSecond") != null ? secs("MpCostPerSecond") : -1;
        SwitchTimeMS = (int)(secs("SwitchTime") * 1000);
        AbilityTimeMS = (int)(secs("AbilityTime") * 1000);
        CooldownMS = (int)(secs("Cooldown") * 1000);
        FullChange = elem.Element("FullChange") != null;
        NoChange = elem.Element("NoChange") != null;
        MaxProjSpawnDist = secs("MaxProjSpawnDist");
    }

    public float MaxProjSpawnDist { get; private set; }

    public string Name { get; private set; }
    public int AttackIndex { get; private set; }
    public ActivateEffect[] ActivateEffects { get; private set; }
    public ProcEffect[] Procs { get; private set; }
    public int MpCost { get; private set; }
    public int MpEndCost { get; private set; }
    public float MpCostPerSecond { get; private set; }
    public int SwitchTimeMS { get; private set; }
    public int AbilityTimeMS { get; private set; }
    public int CooldownMS { get; private set; }
    public bool FullChange { get; private set; }
    public bool NoChange { get; private set; }
}

public class PortalDesc
{
    public PortalDesc(ushort type, XElement elem)
    {
        XElement n;
        ObjectType = type;
        ObjectId = elem.Attribute("id").Value;
        if (elem.Element("NexusPortal") != null)
            NexusPortal = true;
        Party = elem.Element("Party") != null;
        if (elem.Element("DungeonName") != null)
            DungeonName = elem.Element("DungeonName").Value;
        if (DungeonName != null && Array.IndexOf(KeyNamed, ObjectId) < 0)
            DisplayId = (n = elem.Element("DisplayId")) != null && n.Value.Trim().Length > 0 ? n.Value.Trim() : DungeonName;
        Size = (n = elem.Element("Size")) != null ? Utils.FromString(n.Value) : 100;
        TimeoutTime = 30;
    }

    private static readonly string[] KeyNamed = { "Vault Portal", "Pet Yard Portal", "Portal to Nexus" };

    public ushort ObjectType { get; private set; }
    public string DisplayId { get; private set; }
    public string ObjectId { get; private set; }
    public string DungeonName { get; private set; }
    public int TimeoutTime { get; private set; }
    public int Size { get; private set; }
    public bool NexusPortal { get; private set; }
    public bool Party { get; private set; }
}

public class Item
{
    private const string StarRule = "only be used once you have ";
    private static readonly System.Text.RegularExpressions.Regex StarPattern =
        new System.Text.RegularExpressions.Regex(@"[^.!\n]*only be used once you have (\d+) or more stars!?", System.Text.RegularExpressions.RegexOptions.None, System.TimeSpan.FromSeconds(1));

    public Item(ushort type, XElement elem)
    {
        XElement n;
        ObjectType = type;
        ObjectId = elem.Attribute(XName.Get("id")).Value;
        if ((n = elem.Element("Class")) != null)
            Class = n.Value;
        SlotType = elem.Element("SlotType") != null ? Utils.FromString(elem.Element("SlotType").Value) : 0;
        if ((n = elem.Element("Tier")) != null)
        {
            try
            {
                Tier = Utils.FromString(n.Value);
            }
            catch
            {
                Tier = -1;
            }
        }
        else
            Tier = -1;
        if ((n = elem.Element("ItemTier")) != null) { int itemTier; if (int.TryParse(n.Value, out itemTier)) ItemTier = itemTier; }
        Description = (n = elem.Element("Description")) != null ? n.Value : "";
        SeasonEndSwap = (n = elem.Element("SwapOnSeasonEnd")) != null ? Convert.ToInt32(n.Value.Trim())
            : elem.Element("SeasonalOnly") != null && (Description.Contains("destroyed at the end of the season") || Description.Contains("disappear once the season ends")) ? 0xffff : -1;
        SeasonalOnly = elem.Element("SeasonalOnly") != null;
        foreach (var text in new[] { Description }.Concat(elem.Elements("ExtraTooltipData").Elements("EffectInfo").Select(e => (string)e.Attribute("description") ?? "")))
        {
            if (text.IndexOf(StarRule, StringComparison.Ordinal) < 0) continue;
            var stars = StarPattern.Match(text.Replace("\\n", "\n"));
            if (stars.Success) { MinStars = int.Parse(stars.Groups[1].Value); MinStarsText = stars.Value.Trim(); break; }
        }
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        var subattacks = new List<Subattack>();
        foreach (XElement i in elem.Elements("Subattack"))
            subattacks.Add(new Subattack(i, elem));
        Subattacks = subattacks.ToArray();
        Subattack first = subattacks.Find(s => s.ProjectileId == 0) ?? (subattacks.Count > 0 ? subattacks[0] : null);
        if ((n = elem.Element("RateOfFire")) != null)
            RateOfFire = float.Parse(n.Value, inv);
        else
            RateOfFire = first != null ? first.RateOfFire : 1;
        Usable = elem.Element("Usable") != null;
        if ((n = elem.Element("BagType")) != null)
            BagType = Utils.FromString(n.Value);
        else
            BagType = 0;
        if ((n = elem.Element("MpCost")) != null)
            MpCost = Utils.FromString(n.Value);
        else
            MpCost = 0;
        if ((n = elem.Element("MpEndCost")) != null)
            MpEndCost = Utils.FromString(n.Value);
        else
            MpEndCost = 0;
        MpCostPerSecond = (n = elem.Element("MpCostPerSecond")) != null ? float.Parse(n.Value, System.Globalization.CultureInfo.InvariantCulture) : 0;
        if ((n = elem.Element("FameBonus")) != null)
            FameBonus = Utils.FromString(n.Value);
        else
            FameBonus = 0;
        if ((n = elem.Element("NumProjectiles")) != null)
            NumProjectiles = Utils.FromString(n.Value);
        else
            NumProjectiles = first != null ? first.NumProjectiles : 1;
        if ((n = elem.Element("ArcGap")) != null)
            ArcGap = float.Parse(n.Value, inv);
        else
            ArcGap = first != null && first.ArcGap >= 0 ? first.ArcGap : 11.25f;
        MaxProjSpawnDist = (n = elem.Element("MaxProjSpawnDist")) != null ? float.Parse(n.Value, inv) : 0;
        Consumable = elem.Element("Consumable") != null;
        Potion = elem.Element("Potion") != null;
        Sealed = elem.Element("Sealed") != null;
        AddsQuickslot = elem.Element("AddsQuickslot") != null;
        var quick = elem.Element("QuickslotAllowed");
        QuickSlotOnly = elem.Element("OnlyUsableFromQuickslot") != null;
        n = elem.Element("SharedCooldownChannel");
        if (n != null) SharedCooldown = Utils.FromString(n.Attribute("id").Value);
        QuickslotMax = quick == null ? 0 : quick.Attribute("maxstack") != null ? Utils.FromString(quick.Attribute("maxstack").Value) : 1;
        ForbidUseOnMaxHP = elem.Element("ForbidUseOnMaxHP") != null;
        ForbidUseOnMaxMP = elem.Element("ForbidUseOnMaxMP") != null;
        var pack = elem.Element("Backpack");
        BackpackSlots = pack == null ? 0 : pack.Attribute("slots") != null ? Utils.FromString(pack.Attribute("slots").Value) : 8;
        var bag = elem.Element("Saddlebag");
        SaddlebagSlots = bag == null ? 0 : bag.Attribute("slots") != null ? Utils.FromString(bag.Attribute("slots").Value) : 1;
        if ((n = elem.Element("DisplayId")) != null)
            DisplayId = n.Value;
        else
            DisplayId = null;
        if ((n = elem.Element("Doses")) != null)
            Doses = Utils.FromString(n.Value);
        else
            Doses = 0;
        if ((n = elem.Element("SuccessorId")) != null)
            SuccessorId = n.Value;
        else
            SuccessorId = null;
        Soulbound = elem.Element("Soulbound") != null;
        AdminOnly = elem.Element("AdminOnly") != null;
        if ((n = elem.Element("XpBoost")) != null)
            XpBoost = string.IsNullOrWhiteSpace(n.Value) ? 1 : Utils.FromString(n.Value);
        else
            XpBoost = null;
        LootDropBoosted = elem.Element("LDBoosted") != null;
        LootTierBoosted = elem.Element("LTBoosted") != null;
        BoostTimer = (LootDropBoosted || LootTierBoosted) && (n = elem.Element("Timer")) != null ? Utils.FromString(n.Value) : 0;
        if ((n = elem.Element("Cooldown")) != null)
            Cooldown = float.Parse(n.Value);
        else
            Cooldown = 0;
        Resurrects = elem.Element("Resurrects") != null;

        int quantity;
        int x = ObjectId.LastIndexOf(" x", StringComparison.Ordinal);
        if ((n = elem.Element("Quantity")) != null && int.TryParse(n.Value.Trim(), out quantity) && quantity > 0 && x > 0)
        {
            Quantity = quantity;
            StackKind = ObjectId.Substring(0, x);
            StackPrefix = ObjectId.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
            var limit = elem.Elements("ExtraTooltipData").Elements("EffectInfo").FirstOrDefault(e => (string)e.Attribute("name") == "Stack limit");
            int l;
            StackLimit = limit != null && int.TryParse((string)limit.Attribute("description"), out l) ? l : quantity;
        }

        Texture1 = (n = elem.Element("Tex1")) != null ? Convert.ToInt32(n.Value, 16) : 0;
        Texture2 = (n = elem.Element("Tex2")) != null ? Convert.ToInt32(n.Value, 16) : 0;

        if ((n = elem.Element("Price")) != null)
            Price = Utils.FromString(n.Value);
        else
            Price = 0;

        PowerLevel = (n = elem.Element("PowerLevel")) != null ? float.Parse(n.Value, inv) : 0;
        XpBonus = (n = elem.Element("XPBonus")) != null ? Utils.FromString(n.Value) : 0;
        Labels = (n = elem.Element("Labels")) != null ? n.Value.Split(',') : new string[0];
        InventoryAnimation = elem.Element("InventoryAnimation") != null;

        var stats = new List<KeyValuePair<int, int>>();
        var relative = new List<RelativeBoost>();
        var equipEffects = new List<string>();
        AbilityDiscount = 1;
        foreach (XElement i in elem.Elements("ActivateOnEquip"))
        {
            string kind = i.Value.Trim();
            int stat = StatNames.Id(i.Attribute("stat") != null ? i.Attribute("stat").Value : null);
            int relativeTo = StatNames.Id(i.Attribute("statRelativeTo") != null ? i.Attribute("statRelativeTo").Value : null);
            if (kind == "IncrementStat" && stat >= 0 && i.Attribute("amount") != null)
                stats.Add(new KeyValuePair<int, int>(stat, (int)float.Parse(i.Attribute("amount").Value, inv)));
            else if ((kind == "IncrementStatRelative" || kind == "BonusStatRelative") && stat >= 0 && relativeTo >= 0 && i.Attribute("amount") != null)
                relative.Add(new RelativeBoost(stat, relativeTo, float.Parse(i.Attribute("amount").Value, inv), kind == "BonusStatRelative"));
            else if (kind == "AbilityUseDiscount" && i.Attribute("multiplier") != null)
                AbilityDiscount *= float.Parse(i.Attribute("multiplier").Value, inv);
            else
                equipEffects.Add(kind);
        }
        StatsBoost = stats.ToArray();
        RelativeBoosts = relative.ToArray();
        EquipEffects = equipEffects.ToArray();

        if ((n = elem.Element("Meter")) != null && n.Attribute("maxValue") != null)
            MeterMax = (int)float.Parse(n.Attribute("maxValue").Value, inv);
        var fills = new List<MeterFill>();
        foreach (XElement i in elem.Elements("OnPlayerKill"))
            if (i.Value.Trim() == "FillMeter")
                fills.Add(new MeterFill(i));
        MeterFills = fills.ToArray();
        if ((n = elem.Element("OnMeterFull")) != null && n.Value.Trim() == "SwapItem" && n.Attribute("newItem") != null)
            MeterFullItem = n.Attribute("newItem").Value;

        var activate = new List<ActivateEffect>();
        foreach (XElement i in elem.Elements("Activate"))
            activate.Add(new ActivateEffect(i));
        ActivateEffects = activate.ToArray();
        StartUseEffects = (elem.Element("StartUse")?.Elements("Activate") ?? Enumerable.Empty<XElement>()).Select(i => new ActivateEffect(i)).ToArray();
        EndUseEffects = (elem.Element("EndUse")?.Elements("Activate") ?? Enumerable.Empty<XElement>()).Select(i => new ActivateEffect(i)).ToArray();
        if (MaxProjSpawnDist == 0 && (n = elem.Element("EndUse")?.Element("MaxProjSpawnDist")) != null)
            MaxProjSpawnDist = float.Parse(n.Value, inv);

        var inert = new List<string>();
        var procs = new List<ProcEffect>();
        foreach (XElement i in elem.Elements())
            if (ProcEffect.IsFamily(i.Name.LocalName))
            {
                var proc = new ProcEffect(i, procs.Count);
                procs.Add(proc);
                bool meterRuns = MeterMax > 0 && (i.Name.LocalName == "OnPlayerKill" && i.Value.Trim() == "FillMeter" || i.Name.LocalName == "OnMeterFull" && i.Value.Trim() == "SwapItem");
                if (!proc.Runs && !meterRuns)
                    inert.Add(i.Name.LocalName + " " + i.Value.Trim());
            }
        Procs = procs.ToArray();
        foreach (var a in ActivateEffects)
            if (a.Effect == global::db.ActivateEffects.Unknown)
                inert.Add("Activate " + a.Name);
        foreach (var a in StartUseEffects.Concat(EndUseEffects))
            if (a.Effect == global::db.ActivateEffects.Unknown)
                inert.Add("Dash: Activate " + a.Name);

        var abilities = new List<AbilityDesc>();
        int procIndex = procs.Count;
        foreach (XElement i in elem.Elements("Ability"))
        {
            var block = new AbilityDesc(i, procIndex, MpCost);
            procIndex += block.Procs.Length;
            abilities.Add(block);
            foreach (var a in block.ActivateEffects)
                if (a.Effect == global::db.ActivateEffects.Unknown)
                    inert.Add(block.Name + ": Activate " + a.Name);
            foreach (var p in block.Procs)
                if (!p.Runs)
                    inert.Add(block.Name + ": " + p.Family + " " + p.Name);
        }
        Abilities = abilities.ToArray();
        Func<string, ProcEffect[]> dashProcs = block =>
        {
            var list = new List<ProcEffect>();
            foreach (XElement i in elem.Element(block)?.Elements() ?? Enumerable.Empty<XElement>())
                if (ProcEffect.IsFamily(i.Name.LocalName))
                {
                    var proc = new ProcEffect(i, procIndex++);
                    list.Add(proc);
                    if (!proc.Runs) inert.Add("Dash: " + i.Name.LocalName + " " + i.Value.Trim());
                }
            return list.ToArray();
        };
        DashStartProcs = dashProcs("StartUse");
        DashEndProcs = dashProcs("EndUse");
        InertEffects = inert.ToArray();

        var prj = new List<ProjectileDesc>();
        foreach (XElement i in elem.Elements("Projectile"))
            prj.Add(new ProjectileDesc(i));
        Projectiles = prj.ToArray();
        foreach (var sub in subattacks)
        {
            var kind = Array.Find(Projectiles, p => p.BulletType == sub.ProjectileId) ?? (sub.ProjectileId < Projectiles.Length ? Projectiles[sub.ProjectileId] : null);
            if (kind != null) kind.Apply(sub);
        }
        if (elem.Element("NumProjectiles") == null && subattacks.Count > 0)
            NumProjectiles = Math.Max(1, Projectiles.Sum(p => p.Shots));
    }

    public ushort ObjectType { get; private set; }
    public string ObjectId { get; private set; }
    public string Class { get; private set; }
    public int SlotType { get; private set; }
    public int Tier { get; private set; }
    public int ItemTier { get; private set; }
    public string Description { get; private set; }
    public bool SeasonalOnly { get; private set; }
    public int SeasonEndSwap { get; private set; }
    public int MinStars { get; private set; }
    public string MinStarsText { get; private set; }
    public float RateOfFire { get; private set; }
    public bool Usable { get; private set; }
    public int BagType { get; private set; }
    public AbilityDesc[] Abilities { get; private set; }
    public int MpCost { get; private set; }
    public int MpEndCost { get; private set; }
    public float MpCostPerSecond { get; private set; }
    public int FameBonus { get; private set; }
    public int NumProjectiles { get; private set; }
    public float ArcGap { get; private set; }
    public float MaxProjSpawnDist { get; private set; }
    public bool Consumable { get; private set; }
    public bool AddsQuickslot { get; private set; }
    public bool Potion { get; private set; }
    public bool Sealed { get; private set; }
    public int QuickslotMax { get; private set; }
    public bool ForbidUseOnMaxHP { get; private set; }
    public bool ForbidUseOnMaxMP { get; private set; }
    public int BackpackSlots { get; private set; }
    public int SaddlebagSlots { get; private set; }
    public string DisplayId { get; private set; }
    public int Doses { get; set; }
    public string SuccessorId { get; private set; }
    public bool Soulbound { get; private set; }
    public bool AdminOnly { get; private set; }
    public float Cooldown { get; private set; }
    public bool QuickSlotOnly { get; private set; }
    public int SharedCooldown { get; private set; }
    public bool Resurrects { get; private set; }
    public int Texture1 { get; private set; }
    public int Texture2 { get; private set; }
    public int? XpBoost { get; private set; }
    public bool LootDropBoosted { get; private set; }
    public bool LootTierBoosted { get; private set; }
    public int BoostTimer { get; private set; }
    public int Price { get; private set; }
    public int Quantity { get; private set; }
    public string StackKind { get; private set; }
    public string StackPrefix { get; private set; }
    public string StackName(int n) { return StackPrefix + n; }
    public int StackLimit { get; private set; }

    public KeyValuePair<int, int>[] StatsBoost { get; private set; }
    public ActivateEffect[] ActivateEffects { get; private set; }
    public ActivateEffect[] StartUseEffects { get; private set; }
    public ActivateEffect[] EndUseEffects { get; private set; }
    public ProcEffect[] DashStartProcs { get; private set; }
    public ProcEffect[] DashEndProcs { get; private set; }
    public ProjectileDesc[] Projectiles { get; private set; }

    public float PowerLevel { get; private set; }
    public int XpBonus { get; private set; }
    public string[] Labels { get; private set; }
    public bool InventoryAnimation { get; private set; }
    public Subattack[] Subattacks { get; private set; }
    private ShotBudget budget;
    public ShotBudget Budget { get { return budget ?? (budget = new ShotBudget(this)); } }

    public ProjectileDesc ProjectileOfKind(int kind)
    {
        return Array.Find(Projectiles, p => p.BulletType == kind) ?? (kind >= 0 && kind < Projectiles.Length ? Projectiles[kind] : null);
    }
    public RelativeBoost[] RelativeBoosts { get; private set; }
    public float AbilityDiscount { get; private set; }
    public int MeterMax { get; private set; }
    public MeterFill[] MeterFills { get; private set; }
    public string MeterFullItem { get; private set; }
    public string[] EquipEffects { get; private set; }
    public string[] InertEffects { get; private set; }
    public ProcEffect[] Procs { get; private set; }
    public bool IsST { get { return Array.IndexOf(Labels, "ST") >= 0; } }
}

public class SpawnCount
{
    public SpawnCount(XElement elem)
    {
        Mean = Utils.FromString(elem.Element("Mean").Value);
        StdDev = Utils.FromString(elem.Element("StdDev").Value);
        Min = Utils.FromString(elem.Element("Min").Value);
        Max = Utils.FromString(elem.Element("Max").Value);
    }

    public int Mean { get; private set; }
    public int StdDev { get; private set; }
    public int Min { get; private set; }
    public int Max { get; private set; }
}

public class ObjectDesc
{
    public ObjectDesc(ushort type, XElement elem)
    {
        XElement n;
        ObjectType = type;
        ObjectId = elem.Attribute("id").Value;
        Class = elem.Element("Class").Value;
        if ((n = elem.Element("Group")) != null)
            Group = n.Value;
        else
            Group = null;
        if ((n = elem.Element("DisplayId")) != null)
            DisplayId = n.Value;
        else
            DisplayId = null;
        Player = elem.Element("Player") != null;
        Enemy = elem.Element("Enemy") != null;
        OccupySquare = elem.Element("OccupySquare") != null;
        FullOccupy = elem.Element("FullOccupy") != null;
        EnemyOccupySquare = elem.Element("EnemyOccupySquare") != null;
        BlockEnemyMovement = elem.Element("BlockEnemyMovement") != null;
        Static = elem.Element("Static") != null;
        NoMiniMap = elem.Element("NoMiniMap") != null;
        ProtectFromGroundDamage = elem.Element("ProtectFromGroundDamage") != null;
        ProtectFromGroundEffects = elem.Element("ProtectFromGroundEffects") != null;
        ProtectFromSink = elem.Element("ProtectFromSink") != null;
        Flying = elem.Element("Flying") != null;
        BlocksSight = elem.Element("BlocksSight") != null;
        NoCover = elem.Element("NoCover") != null;
        BlockProjectiles = elem.Element("BlockProjectiles") != null;
        AlwaysPositiveHealth = elem.Element("AlwaysPositiveHealth") != null;
        if (elem.Element("BleedMax") != null) BleedMax = float.Parse(elem.Element("BleedMax").Value, System.Globalization.CultureInfo.InvariantCulture);
        LeachHealth = elem.Element("LeachHealth") != null;
        Invincible = elem.Element("Invincible") != null;
        HitboxScale = 1f;
        if ((n = elem.Element("CustomHitbox")) != null && n.Attribute("scale") != null)
            HitboxScale = float.Parse(n.Attribute("scale").Value, System.Globalization.CultureInfo.InvariantCulture);

        if (Class != "Wall")
        {
            if ((n = elem.Element("Size")) != null)
            {
                MinSize = MaxSize = Utils.FromString(n.Value);
                SizeStep = 0;
            }
            else
            {
                if ((n = elem.Element("MinSize")) != null)
                    MinSize = Utils.FromString(n.Value);
                else
                    MinSize = 100;
                if ((n = elem.Element("MaxSize")) != null)
                    MaxSize = Utils.FromString(n.Value);
                else
                    MaxSize = 100;
                if ((n = elem.Element("SizeStep")) != null)
                    SizeStep = Utils.FromString(n.Value);
                else
                    SizeStep = 5;
            }
        }

        var prj = new List<ProjectileDesc>();
        foreach (XElement i in elem.Elements("Projectile"))
            prj.Add(new ProjectileDesc(i));
        Projectiles = prj.ToArray();

        if ((n = elem.Element("MaxHitPoints")) != null)
            MaxHP = Utils.FromString(n.Value);
        if ((n = elem.Element("Defense")) != null)
            Defense = Utils.FromString(n.Value);
        if ((n = elem.Element("Terrain")) != null)
            Terrain = n.Value;
        if ((n = elem.Element("Spawn")) != null)
            Spawn = new SpawnCount(n);

        God = elem.Element("God") != null;
        Cube = elem.Element("Cube") != null;
        Quest = elem.Element("Quest") != null;
        HealthBarBoss = elem.Element("HealthBarBoss") != null;
        Labels = (n = elem.Element("Labels")) != null ? n.Value.Split(',').Select(l => l.Trim()).ToArray() : new string[0];
        foreach (var s in elem.Elements("SpecialSpawn"))
        {
            string cat = (string)s.Attribute("category"), id = s.Value.Trim();
            if (!string.IsNullOrEmpty(cat) && id.Length > 0 && !SpecialSpawns.ContainsKey(cat)) SpecialSpawns[cat] = id;
        }
        if ((n = elem.Element("Level")) != null)
            Level = Utils.FromString(n.Value);
        else
            Level = null;

        ExaltationBannerStat = -1;
        if (ObjectId != null && (ObjectId.StartsWith("ExaltationBanner") || (ObjectId.StartsWith("Moonlight ") && ObjectId.EndsWith(" Exaltation"))))
            foreach (var tag in BannerTags)
                if (elem.Element(tag.Key) != null) { ExaltationBannerStat = tag.Value; break; }

        StasisImmune = elem.Element("StasisImmune") != null;
        StunImmune = elem.Element("StunImmune") != null;
        ParalyzedImmune = elem.Element("ParalyzeImmune") != null;
        SlowedImmune = elem.Element("SlowImmune") != null;
        DazedImmune = elem.Element("DazedImmune") != null;
        PetrifiedImmune = elem.Element("PetrifyImmune") != null;
        CurseImmune = elem.Element("CurseImmune") != null;
        ArmorBrokenImmune = elem.Element("ArmorBreakImmune") != null;
        Oryx = elem.Element("Oryx") != null;
        Hero = elem.Element("Hero") != null;
        Encounter = elem.Element("Encounter") != null;
        if ((n = elem.Element("MaxHitPoints")) != null)
        {
            MaxHitPoints = n.Attribute("max") != null ? Utils.FromString(n.Attribute("max").Value) : -1;
            MaxHP = Utils.FromString(n.Value);
        }
        if ((n = elem.Element("MaxMagicPoints")) != null)
            MaxMagicPoints = n.Attribute("max") != null ? Utils.FromString(n.Attribute("max").Value) : -1;

        if ((n = elem.Element("Attack")) != null)
            MaxAttack = n.Attribute("max") != null ? Utils.FromString(n.Attribute("max").Value) : -1;
        if ((n = elem.Element("Dexterity")) != null)
            MaxDexterity = n.Attribute("max") != null ? Utils.FromString(n.Attribute("max").Value) : -1;
        if ((n = elem.Element("Speed")) != null)
            MaxSpeed = n.Attribute("max") != null ? Utils.FromString(n.Attribute("max").Value) : -1;
        if ((n = elem.Element("HpRegen")) != null)
            MaxHpRegen = n.Attribute("max") != null ? Utils.FromString(n.Attribute("max").Value) : -1;
        if ((n = elem.Element("MpRegen")) != null)
            MaxMpRegen = n.Attribute("max") != null ? Utils.FromString(n.Attribute("max").Value) : -1;

        if ((n = elem.Element("Defense")) != null)
        {
            Defense = Utils.FromString(n.Value);
            MaxDefense = n.Attribute("max") != null ? Utils.FromString(n.Attribute("max").Value) : -1;
        }

        if ((n = elem.Element("PerRealmMax")) != null)
            PerRealmMax = Utils.FromString(n.Value);
        else
            PerRealmMax = null;
        if ((n = elem.Element("SpawnIfGlobalTag")) != null)
            SpawnIfGlobalTag = n.Value.Trim();
        if ((n = elem.Element("AliveMax")) != null)
            AliveMax = Utils.FromString(n.Value);
        if ((n = elem.Element("RealmScore")) != null)
            SetRealmScore(Utils.FromString(n.Value), (string)n.Attribute("biome"));
        if ((n = elem.Element("XpMult")) != null)
            ExpMultiplier = float.Parse(n.Value);
        else
            ExpMultiplier = null;
        if ((n = elem.Element("Exp")) != null)
            Exp = float.Parse(n.Value, System.Globalization.CultureInfo.InvariantCulture);
        if ((n = elem.Element("BXP")) != null)
            Bxp = float.Parse(n.Value, System.Globalization.CultureInfo.InvariantCulture);
    }

    public int MaxHitPoints { get; private set; }
    public int MaxMagicPoints { get; private set; }
    public int MaxAttack { get; private set; }
    public int MaxDefense { get; private set; }
    public int MaxSpeed { get; private set; }
    public int MaxDexterity { get; private set; }
    public int MaxHpRegen { get; private set; }
    public int MaxMpRegen { get; private set; }
    public ushort ObjectType { get; private set; }
    public string ObjectId { get; private set; }
    public string DisplayId { get { return WinterName != null && WinterNow() ? WinterName : displayId; } private set { displayId = value; } }
    private string displayId;
    public string WinterName { get; internal set; }
    public static Func<bool> WinterNow { get; set; } = () => false;
    public string Group { get; private set; }
    public string Class { get; private set; }
    public bool Player { get; private set; }
    public bool Enemy { get; private set; }
    public bool OccupySquare { get; private set; }
    public bool FullOccupy { get; private set; }
    public bool EnemyOccupySquare { get; private set; }
    public bool BlockEnemyMovement { get; private set; }
    public bool Static { get; private set; }
    public bool NoMiniMap { get; private set; }
    public bool ProtectFromGroundDamage { get; private set; }
    public bool ProtectFromGroundEffects { get; private set; }
    public bool ProtectFromSink { get; private set; }
    public bool Flying { get; private set; }
    public bool BlocksSight { get; private set; }
    public bool NoCover { get; private set; }
    public bool BlockProjectiles { get; private set; }
    public bool AlwaysPositiveHealth { get; private set; }
    public float BleedMax { get; private set; }
    public bool LeachHealth { get; private set; }
    public bool Invincible { get; private set; }
    public bool StopsShots { get { return (OccupySquare && !NoCover) || (BlockProjectiles && Static); } }
    public bool ShotStops(bool playersShot, bool passesCover) { return ExaltedSanctum.Protocol.ShotCover.ObjectStops(OccupySquare, EnemyOccupySquare, NoCover, BlockProjectiles, Static, Enemy, playersShot, passesCover); }
    public int ShotStopMask { get { return ExaltedSanctum.Protocol.ShotCover.StopMask(OccupySquare, EnemyOccupySquare, NoCover, BlockProjectiles, Static, Enemy); } }
    public float HitboxScale { get; private set; }
    public int MinSize { get; private set; }
    public int MaxSize { get; private set; }
    public int SizeStep { get; private set; }
    public int ExaltationBannerStat { get; private set; }
    private static readonly KeyValuePair<string, int>[] BannerTags =
    {
        new KeyValuePair<string, int>("PowerUpLife", 0), new KeyValuePair<string, int>("PowerUpMana", 1), new KeyValuePair<string, int>("PowerUpAtt", 2),
        new KeyValuePair<string, int>("PowerUpDef", 3), new KeyValuePair<string, int>("PowerUpSpd", 4), new KeyValuePair<string, int>("PowerUpVit", 5),
        new KeyValuePair<string, int>("PowerUpWis", 6), new KeyValuePair<string, int>("PowerUpDex", 7)
    };
    public ProjectileDesc[] Projectiles { get; private set; }

    public ProjectileDesc ProjectileById(int id)
    {
        var all = Projectiles;
        for (int i = 0; i < all.Length; i++)
            if (all[i].BulletType == id) return all[i];
        return null;
    }

    public int MaxHP { get; private set; }
    public int Defense { get; private set; }
    public string Terrain { get; private set; }
    public SpawnCount Spawn { get; private set; }
    public bool Cube { get; private set; }
    public bool God { get; private set; }
    public bool Quest { get; private set; }
    public bool HealthBarBoss { get; private set; }
    public string[] Labels { get; private set; }
    public Dictionary<string, string> SpecialSpawns { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    public bool HasLabel(string label) { return label != null && Array.IndexOf(Labels, label) >= 0; }
    public int? Level { get; private set; }
    public bool StasisImmune { get; private set; }
    public bool StunImmune { get; private set; }
    public bool ParalyzedImmune { get; private set; }
    public bool SlowedImmune { get; private set; }
    public bool DazedImmune { get; private set; }
    public bool PetrifiedImmune { get; private set; }
    public bool CurseImmune { get; private set; }
    public bool ArmorBrokenImmune { get; private set; }

    public bool ImmuneTo(ConditionEffectIndex effect)
    {
        switch (effect)
        {
            case ConditionEffectIndex.Stunned: return StunImmune;
            case ConditionEffectIndex.Stasis: return StasisImmune;
            case ConditionEffectIndex.Paralyzed: return ParalyzedImmune;
            case ConditionEffectIndex.Slowed: return SlowedImmune;
            case ConditionEffectIndex.Dazed: return DazedImmune;
            case ConditionEffectIndex.Petrified: return PetrifiedImmune;
            case ConditionEffectIndex.Curse: return CurseImmune;
            case ConditionEffectIndex.ArmorBroken: return ArmorBrokenImmune;
        }
        return false;
    }
    public bool Oryx { get; private set; }
    public bool Hero { get; private set; }
    public bool Encounter { get; private set; }
    public int? PerRealmMax { get; private set; }
    public string SpawnIfGlobalTag { get; private set; }
    public int AliveMax { get; private set; }
    public int? RealmScore { get; private set; }
    public string[] RealmScoreBiomes { get; private set; } = new string[0];
    public void SetRealmScore(int score, string biomes)
    {
        RealmScore = score;
        RealmScoreBiomes = string.IsNullOrEmpty(biomes) ? new string[0] : biomes.Split(',');
    }
    public float? ExpMultiplier { get; private set; }
    public float? Exp { get; internal set; }
    public float? Bxp { get; internal set; }
}

public class TileDesc
{
    public TileDesc(ushort type, XElement elem)
    {
        XElement n;
        ObjectType = type;
        ObjectId = elem.Attribute("id").Value;
        NoWalk = elem.Element("NoWalk") != null;
        Sink = elem.Element("Sink") != null;
        Sinking = elem.Element("Sinking") != null;
        if ((n = elem.Element("MinDamage")) != null)
        {
            MinDamage = Utils.FromString(n.Value);
            Damaging = true;
        }
        if ((n = elem.Element("MaxDamage")) != null)
        {
            MaxDamage = Utils.FromString(n.Value);
            Damaging = true;
        }
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        Speed = 1;
        if ((n = elem.Element("Speed")) != null)
            Speed = float.Parse(n.Value, inv);
        GroundEffects = elem.Elements("ConditionEffect").Select(e => new ConditionEffect(e)).Where(e => e.Known).ToArray();
        var removes = new List<ConditionEffectIndex>();
        foreach (var e in elem.Elements("RemoveConditionEffect"))
        {
            ConditionEffectIndex c;
            if (ConditionEffect.TryParse(e.Value, out c)) removes.Add(c);
        }
        GroundRemoves = removes.ToArray();
        Push = elem.Element("Push") != null;
        XElement anim = elem.Element("Animate");
        if (Push && anim != null)
        {
            if (anim.Attribute("dx") != null)
                PushX = float.Parse(anim.Attribute("dx").Value, inv);
            if (anim.Attribute("dy") != null)
                PushY = float.Parse(anim.Attribute("dy").Value, inv);
        }
    }

    public ushort ObjectType { get; private set; }
    public string ObjectId { get; private set; }
    public bool NoWalk { get; private set; }
    public bool Sink { get; private set; }
    public bool Sinking { get; private set; }
    public bool Damaging { get; private set; }
    public int MinDamage { get; private set; }
    public int MaxDamage { get; private set; }
    public float Speed { get; private set; }
    public bool Push { get; private set; }
    public ConditionEffect[] GroundEffects { get; private set; }
    public ConditionEffectIndex[] GroundRemoves { get; private set; }
    public float PushX { get; private set; }
    public float PushY { get; private set; }
}

public class SkinDesc
{
    public SkinDesc(ushort type, XElement elem)
    {
        XElement n;
        ObjectType = type;
        ObjectId = elem.Attribute("id").Value;
        if ((n = elem.Element("PlayerClassType")) != null)
        {
            int exalt = Utils.FromString(n.Value.Trim());
            PlayerClassType = exalt == 0xffff ? 0xffff : ProcEffect.OurClass((ushort)exalt);
        }
        else
            PlayerClassType = -1;
        SetSkin = (string)elem.Element("UnlockSpecial") == "Set Skin";
        UnlockSpecial = ((string)elem.Element("UnlockSpecial") ?? "").Trim();
        int level;
        UnlockLevel = int.TryParse(((string)elem.Element("UnlockLevel") ?? "").Trim(), out level) ? level : -1;
        NoSkinSelect = elem.Element("NoSkinSelect") != null;
    }

    public ushort ObjectType { get; private set; }
    public string ObjectId { get; private set; }
    public int PlayerClassType { get; private set; }
    public bool SetSkin { get; private set; }
    public string UnlockSpecial { get; private set; }
    public int UnlockLevel { get; private set; }
    public bool NoSkinSelect { get; private set; }
}
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
