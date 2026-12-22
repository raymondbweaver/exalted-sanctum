using System;
using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.networking;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public class CnidariaArena : OryxmaniaArenaWorld, IUnderwater, IReefWorld
    {
        public const string MAP = "wServer.realm.worlds.cnidariaarena.jm";
        internal const float CentreX = 64.5f, CentreY = 64.5f;

        internal static readonly float[][] VentSpots =
        {
            new[] { 64.5f, 61.5f }, new[] { 66.5f, 62.5f }, new[] { 67.5f, 64.5f }, new[] { 66.5f, 66.5f },
            new[] { 64.5f, 67.5f }, new[] { 62.5f, 66.5f }, new[] { 61.5f, 64.5f }, new[] { 62.5f, 62.5f }
        };

        internal const float AirReach = 1.6f;
        public double BreathDrainPerSecond { get { return 7.0; } }
        public double BreathFillPerSecond { get { return 43.0; } }

        private readonly List<Entity> vents = new List<Entity>();

        public CnidariaArena() : this(2) { }

        public CnidariaArena(int stage) : base("Cnidaria", stage) { }

        protected override float TreasureX { get { return 63.5f; } }
        protected override float TreasureY { get { return 64.5f; } }
        protected override float NextX { get { return 65.5f; } }
        protected override float NextY { get { return 64.5f; } }

        protected override string TreasureMarker2 { get { return " Treasure Portal"; } }
        protected override string TreasurePortal2 { get { return "Oryxmania Treasure Portal"; } }

        protected override void Init()
        {
            LoadMap(MAP, MapType.Json);
            PlaceMarkers();
            foreach (var v in VentSpots) AddVent(v[0], v[1]);
            Boss = OryxmaniaRumble.Place(this, Reef.KoKing, CentreX, CentreY);
        }

        private void AddVent(float x, float y)
        {
            var vent = OryxmaniaRumble.Place(this, "Ocean Vent", x, y);
            if (vent != null) vents.Add(vent);
        }

        public override void SpawnEntity(Entity entity)
        {
            var v = VentSpots[wServer.logic.Behavior.Random.Next(VentSpots.Length)];
            entity.Move(v[0], v[1]);
        }

        public bool NearAir(float x, float y)
        {
            foreach (var v in vents)
                if ((v.X - x) * (v.X - x) + (v.Y - y) * (v.Y - y) <= AirReach * AirReach) return true;
            return false;
        }

        public string MinionState { get; set; } = "out";
        public float ReefCentreX { get { return CentreX; } }
        public float ReefCentreY { get { return CentreY; } }

        public void BossDied(float x, float y)
        {
            AddVent(x, y);
            OryxmaniaRumble.Place(this, "Realm Portal", CentreX, CentreY);
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new CnidariaArena(Stage));
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
