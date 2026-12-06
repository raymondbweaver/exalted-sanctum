using wServer.networking;

namespace wServer.realm.worlds
{
    public class CrabArena : OryxmaniaArenaWorld
    {
        public const string MAP = "wServer.realm.worlds.crabarena.jm";
        internal const float BossX = 64.5f, BossY = 60.5f;

        public CrabArena() : this(1) { }

        public CrabArena(int stage) : base("Crab", stage) { }

        protected override float TreasureX { get { return 63.5f; } }
        protected override float TreasureY { get { return 61.5f; } }
        protected override float NextX { get { return 65.5f; } }
        protected override float NextY { get { return 61.5f; } }

        protected override void Init()
        {
            LoadMap(MAP, MapType.Json);
            PlaceMarkers();
            Boss = OryxmaniaRumble.Place(this, "DWD Rad Raver", BossX, BossY);
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new CrabArena(Stage));
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
