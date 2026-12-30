namespace db
{
    public static partial class PluginEnemyKinds
    {
        public const string ThirdFeature = "enemies.3";

        public const int MaxGrounds = 8;

        private static PluginParam Newer(PluginParam p) { p.Since = ThirdFeature; return p; }

        private static PluginParam Frame => Newer(Of("frame", PluginParamType.Flag, false));
        private static PluginParam Forward => Newer(May("forward", -Far, Far));
        private static PluginParam Side => Newer(May("side", -Far, Far));
        private static PluginParam WarnName => Newer(Of("name", PluginParamType.Name, false));
        private static PluginParam Absorbed => Newer(May("absorbed", 0, 1));
        private static PluginParam ByEntry => Newer(Of("byEntry", PluginParamType.Flag, false));
        private static PluginParam Least => Newer(May("least", 0, 1));
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
