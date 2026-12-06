namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        public const string TitlesOption = "playerTitles";

        public static bool ShowTitles { get { return Options.Bool(TitlesOption, true); } }

        public static string ShownTitleOf(GameData data, WorldObject o) { return ShowTitles ? TitleOf(data, o) : ""; }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
