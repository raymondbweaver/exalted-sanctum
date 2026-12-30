using System;
using System.Collections.Generic;
using System.Linq;

namespace db
{
    public enum PluginParamType
    {
        Number, Whole, Flag, Colour, Texts,
        Self, Ailment,
        Shot, Look,
        State,
        Enemy, Thing, Things,
        Item, Items, Kind,
        Volleys, Loot,
        Effect, Name, Where,
        Sum, WholeSum, Angle,
        NamedShot, Sound,
        At, Place, Shape,
        Steps, Blow, Pair,
        Tiles, TileState,
        Capture, CapturePlace,
        Saved,
        SavedAt,
        Mark, Marked, Needs,
        Order,
        Grounds,
        Empty,
        Area
    }

    public sealed class PluginParam
    {
        public readonly string Name;
        public readonly PluginParamType Type;
        public readonly double Min, Max;
        public readonly object Default;
        public readonly bool Required;
        public string Since { get; internal set; }

        internal PluginParam(string name, PluginParamType type, bool required = false, double min = 0, double max = 0, object normal = null)
        {
            Name = name; Type = type; Required = required; Min = min; Max = max; Default = normal;
        }
    }

    public static partial class PluginEnemyKinds
    {
        private const double Longest = 600000;
        private const double Far = 40;

        private static PluginParam Num(string name, double min, double max, double normal) { return new PluginParam(name, PluginParamType.Number, false, min, max, normal); }
        private static PluginParam Must(string name, double min, double max) { return new PluginParam(name, PluginParamType.Number, true, min, max); }
        private static PluginParam May(string name, double min, double max) { return new PluginParam(name, PluginParamType.Number, false, min, max); }
        private static PluginParam Whole(string name, double min, double max, int normal) { return new PluginParam(name, PluginParamType.Whole, false, min, max, normal); }
        private static PluginParam MustWhole(string name, double min, double max) { return new PluginParam(name, PluginParamType.Whole, true, min, max); }
        private static PluginParam Flag(string name) { return new PluginParam(name, PluginParamType.Flag, false, normal: false); }
        private static PluginParam Of(string name, PluginParamType type, bool required = true, object normal = null) { return new PluginParam(name, type, required, normal: normal); }

        private static readonly PluginParam Shot = Of("projectile", PluginParamType.Shot, false, 0);
        private static readonly PluginParam To = Of("to", PluginParamType.State);
        private static readonly PluginParam Chance = Must("chance", 0.000001, 1);

        private static PluginParam[] Clock(int normal, bool offset = true)
        {
            var clock = new List<PluginParam> { Whole("coolDown", 200, Longest, normal), Whole("coolDownVariance", 0, Longest, 0) };
            if (offset) clock.Add(Whole("coolDownOffset", 0, Longest, 0));
            return clock.ToArray();
        }

        private static PluginParam[] Params(params object[] parts)
        {
            return parts.SelectMany(p => p as PluginParam[] ?? new[] { (PluginParam)p }).ToArray();
        }

        private static PluginParam[] Volley() { return new[] { Must("radius", 0.1, Far), Whole("count", 1, 60, 1), May("shootAngle", 0, 360), Shot }; }

        public static readonly IReadOnlyDictionary<string, PluginParam[]> Behaviors = new Dictionary<string, PluginParam[]>
        {
            { "Shoot", Params(Volley(), May("fixedAngle", -360, 360), Num("angleOffset", -360, 360, 0), May("defaultAngle", -360, 360),
                Num("predictive", 0, 2, 0), Whole("leadMs", 0, 5000, 0), Clock(1000)) },
            { "ShootTurning", Params(Volley(), Num("startAngle", -360, 360, 0), Num("turn", -360, 360, 0), Num("jitter", 0, 180, 0),
                Num("aimCone", 0, 180, 0), Whole("abreast", 1, 9, 1), Flag("scatter"), Flag("randomEach"), Flag("unseen"), Clock(1000)) },
            { "ShootSwing", Params(Volley(), Num("offset", -360, 360, 0), Num("swing", -360, 360, 0), Flag("opposite"), Clock(1000)) },
            { "ShootVolleys", Params(Must("radius", 0.1, Far), Of("volleys", PluginParamType.Volleys), Whole("leadMs", 0, 5000, 0), Flag("beat"), Clock(1000)) },
            { "Grenade", Params(Must("radius", 0.1, 20), MustWhole("damage", 0, 10000), Num("range", 0, Far, 5), May("fixedAngle", -360, 360),
                Whole("flightMs", 100, 10000, 1500), Whole("count", 1, 20, 1), Num("spread", 0, 20, 0), Of("effect", PluginParamType.Ailment, false),
                Whole("effectMs", 0, 60000, 0), Of("armorPiercing", PluginParamType.Flag, false), Of("thrown", PluginParamType.Thing, false), Clock(1000)) },
            { "Spawn", Params(Of("child", PluginParamType.Enemy), Whole("maxChildren", 1, 50, 5), Num("initialSpawn", 0, 1, 0.5), Whole("refill", 0, Longest, 0),
                Clock(1000, false)) },
            { "TossObject", Params(Of("child", PluginParamType.Enemy), Num("range", 0, Far, 5), May("angle", -360, 360), Flag("randomToss"),
                Of("picture", PluginParamType.Thing, false), Clock(1000)) },
            { "ConditionalEffect", Params(Of("effect", PluginParamType.Self), Flag("perm"), Flag("ignoreImmunity")) },
            { "Flash", Params(Of("color", PluginParamType.Colour), Must("period", 0.05, 60), MustWhole("repeats", 1, 1000)) },
            { "Taunt", Params(Of("text", PluginParamType.Texts), Num("probability", 0, 1, 1), Flag("broadcast"), Whole("coolDown", 0, Longest, 0),
                Whole("coolDownVariance", 0, Longest, 0)) },
            { "SetAltTexture", Params(Of("index", PluginParamType.Look)) },
            { "Effect", Params(Of("effect", PluginParamType.Effect), Of("name", PluginParamType.Name, false), Of("at", PluginParamType.Where, false, "self"),
                Of("end", PluginParamType.Where, false), Flag("attached"), Flag("aim"), Num("range", 0.1, Far, 15), Flag("keep"),
                Whole("coolDown", 0, Longest, 0), Whole("coolDownVariance", 0, Longest, 0), Whole("coolDownOffset", 0, Longest, 0)) },
            { "CancelEffect", Params(Of("name", PluginParamType.Name)) },
            { "Suicide", Params() },
            { "MinionHealthScale", Params() },
            { "HeroicHealthScale", Params(Num("sharePerPlayer", 0, 2, 0.5)) },
            { "Capture", CaptureParams }, { "WarnSaved", WarnSavedParams }, { "ShootSaved", ShootSavedParams },
            { "HurtOnKill", HurtOnKillParams }, { "HealAlly", HealAllyParams }
        };

        public static readonly IReadOnlyDictionary<string, PluginParam[]> Movements = new Dictionary<string, PluginParam[]>
        {
            { "Wander", Params(Must("speed", 0.01, 20)) },
            { "Follow", Params(Must("speed", 0.01, 20), Num("acquireRange", 0.1, Far, 10), Num("range", 0, Far, 6), Whole("duration", 0, Longest, 0),
                Whole("coolDown", 0, Longest, 0), Whole("coolDownVariance", 0, Longest, 0)) },
            { "Orbit", Params(Must("speed", 0.01, 20), Must("radius", 0.1, Far), Num("acquireRange", 0.1, Far, 10), Of("target", PluginParamType.Thing, false),
                May("speedVariance", 0, 20), May("radiusVariance", 0, Far), Flag("reverse")) },
            { "StayBack", Params(Must("speed", 0.01, 20), Num("distance", 0.1, Far, 8)) },
            { "StayCloseToSpawn", Params(Must("speed", 0.01, 20), Whole("range", 1, 100, 5), Flag("fromSpawn")) },
            { "Protect", Params(Must("speed", 0.01, 20), Of("protectee", PluginParamType.Thing), Num("acquireRange", 0.1, Far, 10),
                Num("protectionRange", 0.1, Far, 2), Num("reprotectRange", 0.1, Far, 1)) },
            { "Charge", Params(Num("speed", 0.01, 20, 4), Num("range", 0.1, Far, 10), Clock(2000, false)) },
            { "DashSaved", DashSavedParams }, { "Formation", FormationParams }
        };

        public static readonly IReadOnlyDictionary<string, PluginParam[]> Transitions = new Dictionary<string, PluginParam[]>
        {
            { "TimedTransition", Params(MustWhole("time", 0, 3600000), Flag("randomized"), To) },
            { "HpLessTransition", Params(Must("threshold", 0.0001, 1), To) },
            { "PlayerWithinTransition", Params(Must("dist", 0.1, Far), Flag("inGrace"), To) },
            { "NoPlayerWithinTransition", Params(Must("dist", 0.1, Far), Flag("inGrace"), To) },
            { "EntityNotExistsTransition", Params(Of("target", PluginParamType.Thing), Must("dist", 0.1, 100), To) },
            { "EntitiesNotExistsTransition", Params(Of("targets", PluginParamType.Things), Must("dist", 0.1, 100), To) },
            { "EntityKilledTransition", KilledParams }
        };

        public static readonly IReadOnlyDictionary<string, PluginParam[]> Loot = new Dictionary<string, PluginParam[]>
        {
            { "ItemLoot", Params(Of("item", PluginParamType.Item), Chance) },
            { "TierLoot", Params(MustWhole("tier", 0, 20), Of("kind", PluginParamType.Kind), Chance) },
            { "OneOfLoot", Params(Of("items", PluginParamType.Items), Chance) },
            { "Threshold", Params(Must("share", 0, 1), Of("loot", PluginParamType.Loot), ByEntry, Least) }
        };

        internal static readonly PluginParam[] VolleyPart = Params(Shot, Whole("count", 1, 60, 1), Num("gap", 0, 360, 0), Num("angleOffset", -360, 360, 0));

        internal static readonly string[] Places = { "self", "player", "spawn" };

        internal static readonly string[] LootKinds = { "Weapon", "Ability", "Armor", "Ring" };

        internal static readonly ConditionEffectIndex[] OnSelf =
        {
            ConditionEffectIndex.Invulnerable, ConditionEffectIndex.Invincible, ConditionEffectIndex.Invisible, ConditionEffectIndex.Armored,
            ConditionEffectIndex.Berserk, ConditionEffectIndex.Damaging, ConditionEffectIndex.Speedy, ConditionEffectIndex.StunImmune,
            ConditionEffectIndex.StasisImmune, ConditionEffectIndex.SlowedImmune, ConditionEffectIndex.DazedImmune, ConditionEffectIndex.ParalyzedImmune,
            ConditionEffectIndex.PetrifiedImmune, ConditionEffectIndex.ArmorBrokenImmune, ConditionEffectIndex.CurseImmune
        };

        internal static readonly ConditionEffectIndex[] OnPlayers =
        {
            ConditionEffectIndex.Quiet, ConditionEffectIndex.Weak, ConditionEffectIndex.Slowed, ConditionEffectIndex.Sick, ConditionEffectIndex.Dazed,
            ConditionEffectIndex.Stunned, ConditionEffectIndex.Blind, ConditionEffectIndex.Hallucinating, ConditionEffectIndex.Drunk,
            ConditionEffectIndex.Confused, ConditionEffectIndex.Paralyzed, ConditionEffectIndex.Bleeding, ConditionEffectIndex.ArmorBroken,
            ConditionEffectIndex.Hexed, ConditionEffectIndex.Unstable, ConditionEffectIndex.Darkness, ConditionEffectIndex.Petrified,
            ConditionEffectIndex.Curse, ConditionEffectIndex.Silenced, ConditionEffectIndex.Exposed
        };
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
