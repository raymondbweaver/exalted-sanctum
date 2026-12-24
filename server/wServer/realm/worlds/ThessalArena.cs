namespace wServer.realm.worlds
{
    public class ThessalArena : OryxmaniaArenaWorld, IUnderwater, IThessalRoom
    {
        public const string MAP = "wServer.realm.worlds.thessalarena.jm";
        internal const float BossX = 63.3f, BossY = 59.0f;

        internal const float MiddleX = 64.5f, MiddleY = 60.5f;

        internal static readonly float[][] Vents = { new[] { 76.5f, 60.5f }, new[] { 64.5f, 48.5f }, new[] { 52.5f, 60.5f }, new[] { 64.5f, 71.5f } };
        internal static readonly float[][] BeastSpots = { new[] { 77.5f, 60.5f }, new[] { 64.5f, 47.5f }, new[] { 51.5f, 60.5f }, new[] { 64.5f, 72.5f } };

        internal const float AirReach = 1.6f;
        public double BreathDrainPerSecond { get { return 7.0; } }
        public double BreathFillPerSecond { get { return 43.0; } }

        public bool NearAir(float x, float y)
        {
            foreach (var v in Vents)
                if ((v[0] - x) * (v[0] - x) + (v[1] - y) * (v[1] - y) <= AirReach * AirReach) return true;
            return false;
        }

        public float RoomMiddleX { get { return MiddleX; } }
        public float RoomMiddleY { get { return MiddleY; } }
        public float[][] Beasts { get { return BeastSpots; } }
        public void ThessalFell(float x, float y) { }

        public ThessalArena() : this(1) { }

        public ThessalArena(int stage) : base("Thessal", stage) { }

        protected override float TreasureX { get { return 62.5f; } }
        protected override float TreasureY { get { return 59.5f; } }
        protected override float NextX { get { return 67.5f; } }
        protected override float NextY { get { return 59.5f; } }

        protected override void Init()
        {
            LoadMap(MAP, MapType.Json);
            PlaceMarkers();
            foreach (var v in Vents) OryxmaniaRumble.Place(this, "Ocean Vent", v[0], v[1]);
            Boss = OryxmaniaRumble.Place(this, "Thessal the Mermaid Goddess", BossX, BossY);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
