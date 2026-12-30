namespace db
{
    public static partial class PluginBossKinds
    {
        public const string SecondFeature = "bosses.2";
        internal const string Saved = "saved", Pause = "pause", Reset = "reset";
        internal const int MaxTests = 8, MaxOrder = 10;

        private static PluginParam New(PluginParam p) { p.Since = SecondFeature; return p; }

        private static PluginParam Marks { get { return New(P("marks", PluginParamType.Mark, false)); } }
        private static PluginParam Needs { get { return New(P("needs", PluginParamType.Needs, false)); } }
        private static PluginParam Aim { get { return New(P("aim", PluginParamType.SavedAt, false)); } }

        public static PluginParam[] SavedSpot
        {
            get
            {
                return new[]
                {
                    P(Saved, PluginParamType.Saved, true), P("index", PluginParamType.WholeSum, false, 0, PluginEnemyKinds.MaxSaved - 1), Angle("angle"), Sum("distance", 0, Far, 0.0), Forward, Side
                };
            }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
