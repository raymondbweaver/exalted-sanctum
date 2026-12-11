using wServer.networking;

namespace wServer.realm.worlds
{
    public class OryxmaniaTreasureRoom : World
    {
        public const string MAP = "wServer.realm.worlds.oryxmaniatreasure.jm";
        internal const float ChestX = 28.5f, ChestY = 26.5f, PortalX = 32.5f, PortalY = 27.5f;

        public int Stage { get; private set; }

        public OryxmaniaTreasureRoom() : this(1) { }

        public OryxmaniaTreasureRoom(int stage)
        {
            Stage = stage == 2 ? 2 : 1;
            Name = "Treasure Room";
            Background = 0;
            AllowTeleport = true;
            SetRemovalMS(60 * 1000);
        }

        protected override void Init()
        {
            LoadMap(MAP, MapType.Json);
            OryxmaniaRumble.Place(this, Stage == 2 ? "Oryxmania Treasure Chest 2" : "Oryxmania Treasure Chest", ChestX, ChestY);
            OryxmaniaRumble.Place(this, "Realm Portal", PortalX, PortalY);
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new OryxmaniaTreasureRoom(Stage));
        }
    }
}
// Last modified by raymond at 11:23 AM EST December 11th, 2026
