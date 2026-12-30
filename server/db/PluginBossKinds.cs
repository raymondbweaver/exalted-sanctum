using System.Collections.Generic;

namespace db
{
    public sealed class PluginStepKind
    {
        public readonly string Main;
        public readonly bool TakesTime;
        public PluginParam[] Params { get; }
        public string Since { get; internal set; }
        internal PluginStepKind(string main, bool takesTime, params PluginParam[] ps) { Main = main; TakesTime = takesTime; Params = ps; }
    }

    public static partial class PluginBossKinds
    {
        private const double Far = 40;

        private static PluginParam P(string name, PluginParamType type, bool required, double min = 0, double max = 0, object normal = null) { return new PluginParam(name, type, required, min, max, normal); }
        private static PluginParam Sum(string name, double min, double max, object normal = null) { return P(name, PluginParamType.Sum, normal == null, min, max, normal); }
        private static PluginParam Whole(string name, double min, double max, object normal = null) { return P(name, PluginParamType.WholeSum, normal == null, min, max, normal); }
        private static PluginParam Angle(string name) { return P(name, PluginParamType.Angle, false, normal: 0.0); }
        private static PluginParam Flag(string name, bool normal = false) { return P(name, PluginParamType.Flag, false, normal: normal); }

        private static readonly PluginParam Shot = P("shot", PluginParamType.NamedShot, true);
        private static readonly PluginParam From = P("from", PluginParamType.At, false, normal: "self");
        private static readonly PluginParam Gap = Sum("gap", 0, 360, 0.0);

        internal static readonly PluginParam[] Boss =
        {
            P("wakeAt", PluginParamType.Number, false, 0, Far, 10.0),
            P("room", PluginParamType.Number, false, 2, 60, 25.0),
            P("wipeMs", PluginParamType.Whole, false, 200, 60000, 3000),
            P("hpPerPlayer", PluginParamType.Number, false, 0, 2),
            New(P("area", PluginParamType.Area, false)),
            New(P("empty", PluginParamType.Empty, false))
        };

        internal static readonly PluginParam[] Until =
        {
            P("hpBelow", PluginParamType.Number, false, 0.001, 1),
            P("ms", PluginParamType.Whole, false, 200, 3600000),
            P("done", PluginParamType.Flag, false),
            P("gone", PluginParamType.Enemy, false),
            New(P("killed", PluginParamType.Enemy, false)),
            New(P("kills", PluginParamType.Whole, false, 1, 100)),
            New(P("marked", PluginParamType.Marked, false)),
            New(P("times", PluginParamType.Whole, false, 1, 100)),
            New(P("order", PluginParamType.Order, false)),
            New(P("after", PluginParamType.Whole, false, 1, 60000))
        };

        public static PluginParam[] Blow { get; } =
        {
            Whole("damage", 0, 10000), P("effect", PluginParamType.Ailment, false), P("effectMs", PluginParamType.Whole, false, 0, 60000, 0),
            Flag("armorPiercing"), P("color", PluginParamType.Colour, false, normal: "0xff0000")
        };

        public static PluginParam[] Spot { get; } = { P("from", PluginParamType.Place, true), Angle("angle"), Sum("distance", 0, Far) };

        internal const string Self = "self", Home = "home", Nearest = "nearestPlayer", AnyPlayer = "randomPlayer", Every = "everyPlayer";
        internal static readonly string[] Places = { Self, Home, Nearest, AnyPlayer, Every };

        public static readonly IReadOnlyDictionary<string, PluginStepKind> Steps = new Dictionary<string, PluginStepKind>
        {
            { "wait", new PluginStepKind("ms", true, Sum("ms", 50, 60000)) },
            { "repeat", new PluginStepKind("steps", true, P("steps", PluginParamType.Steps, true), P("times", PluginParamType.WholeSum, false, 1, 1000)) },
            { "beside", new PluginStepKind("steps", false, P("steps", PluginParamType.Steps, true)) },
            { "shoot", new PluginStepKind(null, false, Shot, Whole("count", 1, 60, 1), Gap, P("angle", PluginParamType.Angle, false), Angle("offset"), Sum("range", 0.1, Far, 20.0), From, Aim, Marks, Needs, WholeBatch) },
            { "ring", new PluginStepKind(null, false, Shot, Whole("count", 1, 60), Angle("turn"), From, Aim, Marks, Needs, WholeBatch) },
            { "sweep", new PluginStepKind(null, true, Shot, Whole("count", 1, 60, 1), Gap, Sum("start", -3600, 3600), Sum("end", -3600, 3600),
                Whole("ms", 200, 60000), Whole("every", 100, 60000), Flag("aimed"), From, Aim, Marks, Needs) },
            { "warn", new PluginStepKind("shape", true, P("shape", PluginParamType.Shape, true), P("at", PluginParamType.At, true), Sum("radius", 0.5, 15),
                Whole("ms", 200, 10000), P("throw", PluginParamType.Colour, false), P("then", PluginParamType.Blow, false), Marks, Needs, WarnName) },
            { "move", new PluginStepKind("to", true, P("to", PluginParamType.At, true), Sum("speed", 0.1, 30), Marks, Needs) },
            { "spawn", new PluginStepKind("child", false, P("child", PluginParamType.Enemy, true), Whole("count", 1, 20, 1), P("at", PluginParamType.At, false, normal: "self"),
                Sum("spread", 0, 15, 0.0), P("most", PluginParamType.Whole, false, 1, 100, 20), Flag("withPhase"), Flag("credit")) },
            { "condition", new PluginStepKind("effect", false, P("effect", PluginParamType.Self, true), Flag("on", true)) },
            { "say", new PluginStepKind("text", false, P("text", PluginParamType.Texts, true)) },
            { "flash", new PluginStepKind(null, false, P("color", PluginParamType.Colour, true), P("period", PluginParamType.Number, true, 0.05, 60), P("repeats", PluginParamType.Whole, true, 1, 1000)) },
            { "tint", new PluginStepKind("color", false, P("color", PluginParamType.Colour, true), P("percent", PluginParamType.Whole, false, 1, 100, 30), P("ms", PluginParamType.Whole, true, 200, 60000)) },
            { "sound", new PluginStepKind("id", false, P("id", PluginParamType.Sound, true)) },
            { "look", new PluginStepKind("index", false, P("index", PluginParamType.Look, true)) },
            { "tiles", new PluginStepKind("name", false, P("name", PluginParamType.Tiles, true), P("to", PluginParamType.TileState, true)) },
            { "set", new PluginStepKind("pair", false, P("pair", PluginParamType.Pair, true)) },
            { "add", new PluginStepKind("pair", false, P("pair", PluginParamType.Pair, true)) },
            { "capture", new PluginStepKind("name", false, P("name", PluginParamType.Capture, true), P("at", PluginParamType.At, true),
                P("most", PluginParamType.Whole, false, 1, PluginEnemyKinds.MaxSaved, 8), Sum("apart", 0, 20, 0.0), Flag("bearings"), Frame, FrameFrom) { Since = SecondFeature } },
            { "pick", Pick },
            { "dash", new PluginStepKind("to", true, P("to", PluginParamType.At, true), Sum("speed", 0.1, 30), Sum("past", 0, 20, 0.0),
                P("trail", PluginParamType.Effect, false), Marks, Needs) { Since = SecondFeature } },
            { "hurt", new PluginStepKind("target", false, P("target", PluginParamType.Thing, true), Sum("share", 0.001, 1), P("floor", PluginParamType.Number, false, 0, 1, 0.0),
                P("most", PluginParamType.Number, false, 0, 1, 0.1), Marks, Needs, Absorbed) { Since = SecondFeature } }
        };
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
