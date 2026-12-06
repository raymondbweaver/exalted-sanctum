using wServer.networking;

namespace wServer.realm.worlds
{
    public class PuppetArena : OryxmaniaArenaWorld
    {
        public const string MAP = "wServer.realm.worlds.puppetarena.jm";
        internal const float BossX = 64f, BossY = 64f;

        public PuppetArena() : this(2) { }

        public PuppetArena(int stage) : base("Puppet", stage) { }

        protected override float TreasureX { get { return 62.5f; } }
        protected override float TreasureY { get { return 63.5f; } }
        protected override float NextX { get { return 64.5f; } }
        protected override float NextY { get { return 63.5f; } }

        protected override void Init()
        {
            LoadMap(MAP, MapType.Json);
            PlaceMarkers();
            Boss = OryxmaniaRumble.Place(this, "Puppet Master v2", BossX, BossY);
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new PuppetArena(Stage));
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
