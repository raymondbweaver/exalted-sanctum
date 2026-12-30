namespace db
{
    public static partial class PluginBossKinds
    {
        public const string ThirdFeature = "bosses.3";

        private static PluginParam Newer(PluginParam p) { p.Since = ThirdFeature; return p; }

        private static PluginParam Forward { get { return Newer(P("forward", PluginParamType.Sum, false, -Far, Far)); } }
        private static PluginParam Side { get { return Newer(P("side", PluginParamType.Sum, false, -Far, Far)); } }
        private static PluginParam Frame { get { return Newer(P("frame", PluginParamType.Flag, false)); } }
        private static PluginParam FrameFrom { get { return Newer(P("from", PluginParamType.At, false)); } }
        private static PluginParam WholeBatch { get { return Newer(P("whole", PluginParamType.Flag, false)); } }
        private static PluginParam WarnName { get { return Newer(P("name", PluginParamType.Name, false)); } }
        private static PluginParam Absorbed { get { return Newer(P("absorbed", PluginParamType.Number, false, 0, 1)); } }

        private static PluginStepKind Pick
        {
            get
            {
                return new PluginStepKind("name", false, P("name", PluginParamType.Capture, true), Whole("count", 1, PluginEnemyKinds.MaxSaved), Sum("apart", 0, 20, 0.0),
                    P("area", PluginParamType.Area, false), P("grounds", PluginParamType.Grounds, false), P("around", PluginParamType.At, false), Sum("within", 1, Far, 15.0),
                    Sum("crowd", 0.5, 20, 3.0), Marks, Needs) { Since = ThirdFeature };
            }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
