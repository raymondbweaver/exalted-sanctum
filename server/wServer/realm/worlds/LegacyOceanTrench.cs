using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    internal interface IThessalRoom
    {
        float RoomMiddleX { get; }
        float RoomMiddleY { get; }
        float[][] Beasts { get; }
        void ThessalFell(float x, float y);
    }

    public partial class LegacyOceanTrench : World, IUnderwater, IThessalRoom
    {
        public const string MAP = "wServer.realm.worlds.legacyoceantrench.jm";
        internal const float BossX = 17.5f, BossY = 25.5f;

        private static readonly float[][] beastSpots = { new[] { 30.5f, 25.5f }, new[] { 17.5f, 12.5f }, new[] { 4.5f, 25.5f }, new[] { 17.5f, 38.5f } };
        private readonly List<float[]> vents = new List<float[]>();
        internal Entity Thessal { get; private set; }

        public LegacyOceanTrench()
        {
            Name = "Legacy Ocean Trench";
            SetMusic("Ocean Trench");
            Background = 0;
            AllowTeleport = true;
            FloorFillSight = true;
            SetRemovalMS(60 * 1000);
        }

        public double BreathDrainPerSecond { get { return 7.0; } }
        public double BreathFillPerSecond { get { return 43.0; } }

        public bool NearAir(float x, float y)
        {
            foreach (var v in vents)
                if ((v[0] - x) * (v[0] - x) + (v[1] - y) * (v[1] - y) <= ThessalArena.AirReach * ThessalArena.AirReach) return true;
            return false;
        }

        public float RoomMiddleX { get { return BossX; } }
        public float RoomMiddleY { get { return BossY; } }
        public float[][] Beasts { get { return beastSpots; } }

        public void ThessalFell(float x, float y)
        {
            Timers.Add(new WorldTimer(200, (w, t) => Add("Ocean Vent", x, y)));
        }

        protected override void Init()
        {
            LoadMap(MAP, MapType.Json);
            foreach (var line in Spawns)
            {
                var f = line.Split('|');
                var xy = f[1].Split(',');
                Add(f[0], float.Parse(xy[0], CultureInfo.InvariantCulture), float.Parse(xy[1], CultureInfo.InvariantCulture));
            }
            Thessal = Add("Thessal the Mermaid Goddess", BossX, BossY);
        }

        private Entity Add(string name, float x, float y)
        {
            var e = Entity.Resolve(Manager, name);
            e.Move(x, y);
            EnterWorld(e);
            if (name == "Ocean Vent") vents.Add(new[] { x, y });
            return e;
        }

        internal string Info()
        {
            Func<string, int> count = n => Enemies.Values.Count(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == n);
            var boss = Thessal as Enemy;
            return "LEGACYTRENCH thessal=" + (boss == null || boss.Owner != this ? "dead" : boss.HP + "/" + boss.MaxHP)
                + " beasts=" + count("Deep Sea Beast") + " mares=" + count("Sea Mare") + " horses=" + count("Sea Horse")
                + " warriors=" + count("Fishman Warrior") + " fishmen=" + count("Fishman") + " squids=" + count("Giant Squid")
                + " homes=" + count("Sea Slurp Home") + " slurps=" + count("Grey Sea Slurp") + " reefs=" + StaticObjects.Values.Count(o => o.ObjectDesc != null && o.ObjectDesc.ObjectId == "Barrier Reef")
                + " vents=" + vents.Count;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
