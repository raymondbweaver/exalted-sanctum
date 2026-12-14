using wServer.networking;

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

        public override World GetInstance(Client Client)
        {
            return Manager.AddWorld(new Market());
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
