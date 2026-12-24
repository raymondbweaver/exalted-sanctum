namespace wServer.realm.worlds
{
    public class Market : World
    {
        public override bool TakesModifiers { get { return false; } }

        public const string MARKETMAP = "wServer.realm.worlds.grandbazaar.jm";

        public Market()
        {
            Id = MARKET_ID;
            Name = "Cloth Bazaar";
            Background = 0;
            AllowTeleport = true;
            SetMusic("Fountains");
            if (Program.Settings.GetValue<bool>("winterNexus", "false")) SetMusic(WinterNexus.MUSIC);
        }
        protected override void Init()
        {
            LoadMap(MARKETMAP, MapType.Json);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
