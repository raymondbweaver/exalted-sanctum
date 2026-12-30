using System;
using System.Collections.Generic;

namespace db
{
    public static partial class PluginEnemyKinds
    {
        public const string SecondFeature = "enemies.2";

        internal static readonly HashSet<string> Second = new HashSet<string>(StringComparer.Ordinal)
        {
            "Capture", "WarnSaved", "ShootSaved", "HurtOnKill", "HealAlly", "DashSaved", "Formation", "EntityKilledTransition"
        };

        public const int MaxSaved = 20, MaxCaptures = 8;

        internal static readonly string[] CapturePlaces = { "self", "spawn", "nearestPlayer", "randomPlayer", "everyPlayer" };

        private static PluginParam[] CaptureParams => Params(Of("name", PluginParamType.Capture), Of("at", PluginParamType.CapturePlace, false, "nearestPlayer"),
            Num("range", 0.1, Far, 15), Whole("most", 1, MaxSaved, 8), Num("apart", 0, 20, 0), Flag("bearings"), Whole("coolDown", 0, Longest, 0),
            Whole("coolDownOffset", 0, Longest, 0), Frame);

        private static PluginParam[] WarnSavedParams => Params(Of("saved", PluginParamType.Saved), Num("distance", 0, Far, 0), Must("radius", 0.5, 15),
            MustWhole("ms", 200, 10000), MustWhole("damage", 0, 10000), Of("effect", PluginParamType.Ailment, false), Whole("effectMs", 0, 60000, 0),
            Flag("armorPiercing"), Of("color", PluginParamType.Colour, false, "0xff0000"), Whole("coolDown", 0, Longest, 0), Whole("coolDownOffset", 0, Longest, 0),
            Forward, Side, WarnName);

        private static PluginParam[] ShootSavedParams => Params(Of("saved", PluginParamType.Saved), Flag("fromSaved"), Num("distance", 0, Far, 0), Whole("count", 1, 60, 1),
            May("shootAngle", 0, 360), Shot, Num("angleOffset", -360, 360, 0), Whole("coolDown", 0, Longest, 0), Whole("coolDownOffset", 0, Longest, 0),
            Forward, Side);

        private static PluginParam[] HurtOnKillParams => Params(Of("target", PluginParamType.Thing), Must("share", 0.001, 1), Num("floor", 0, 1, 0),
            Num("most", 0, 1, 0.1), Num("range", 0.1, 100, 40), Absorbed);

        private static PluginParam[] HealAllyParams => Params(Of("targets", PluginParamType.Things), Num("range", 0.1, Far, 10), Num("below", 0.01, 1, 0.75),
            Must("share", 0.001, 0.5), Num("most", 0.001, 10, 1), Whole("castMs", 200, 10000, 1500), Num("breakAt", 0, 1, 0),
            Of("color", PluginParamType.Colour, false, "0x40ff80"), Clock(4000));

        private static PluginParam[] DashSavedParams => Params(Of("saved", PluginParamType.Saved), Must("tilesPerSecond", 0.1, 30), Num("past", 0, 20, 0),
            Of("trail", PluginParamType.Effect, false), Whole("coolDownOffset", 0, Longest, 0), Forward, Side);

        private static PluginParam[] FormationParams => Params(Of("leader", PluginParamType.Thing), Must("speed", 0.01, 20), Must("distance", 0, 20),
            Num("angle", -360, 360, 0), Whole("slots", 1, 12, 1), Num("acquireRange", 0.1, Far, 15));

        private static PluginParam[] KilledParams => Params(Of("target", PluginParamType.Thing), Must("dist", 0.1, 100), To);
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
