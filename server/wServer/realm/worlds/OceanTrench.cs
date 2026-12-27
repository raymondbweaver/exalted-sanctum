using System;
using System.Collections.Generic;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public class OceanTrench : DungeonWorld, IUnderwater
    {
        private readonly int mapSeed;

        public OceanTrench() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal OceanTrench(int mapSeed)
        {
            this.mapSeed = mapSeed;
            Name = "Ocean Trench";
            SetMusic("Ocean Trench");
            Background = 0;
            AllowTeleport = true;
            SetRemovalMS(60 * 1000);
            FloorFillSight = true;
        }

        internal OceanTrenchMapGenerator.Summary Layout { get; private set; }

        private readonly List<Entity> vents = new List<Entity>();
        private const float VentReach = 2f;

        public double BreathDrainPerSecond { get { return 7.0; } }
        public double BreathFillPerSecond { get { return 31.0; } }
        public bool NearAir(float x, float y) { return NearVent(x, y); }

        protected override void Init()
        {
            OceanTrenchMapGenerator.Summary summary;
            var map = OceanTrenchMapGenerator.Generate(mapSeed, out summary);
            Layout = summary;
            FromGenerated(map);
            foreach (var e in StaticObjects.Values)
                if (e.ObjectDesc != null && e.ObjectDesc.ObjectId == OceanTrenchMapGenerator.Vent) vents.Add(e);
            foreach (var e in Enemies.Values)
                if (e.ObjectDesc != null && e.ObjectDesc.ObjectId == OceanTrenchMapGenerator.Vent) vents.Add(e);
        }

        internal bool NearVent(float x, float y)
        {
            foreach (var v in vents)
            {
                float dx = v.X - x, dy = v.Y - y;
                if (dx * dx + dy * dy <= VentReach * VentReach) return true;
            }
            return false;
        }

        internal int Vents { get { return vents.Count; } }

        internal Entity NearestVent(float x, float y)
        {
            Entity best = null;
            float d = float.MaxValue;
            foreach (var v in vents)
            {
                float dd = (v.X - x) * (v.X - x) + (v.Y - y) * (v.Y - y);
                if (dd < d) { d = dd; best = v; }
            }
            return best;
        }

        internal Action<Player, string> Listener;

        internal void Hear(Player player, string text)
        {
            Listener?.Invoke(player, text);
        }

        internal string Ending = "random";
        internal const double DyingChance = 0.05;

        internal string Order = "";

        internal string Style = "";

        internal bool RollDying(System.Random random)
        {
            if (Ending == "dying") return true;
            if (Ending == "normal") return false;
            return random.NextDouble() < AlexandersLegacy(this);
        }

        internal static double AlexandersLegacy(World world)
        {
            var mods = world == null ? null : world.Modifiers;
            if (mods == null) return DyingChance;
            return mods.Has("ALEXANDERSLEGACY") ? 1 : mods.Has("ALEXANDERSLEGACY_3") ? 0.75 : mods.Has("ALEXANDERSLEGACY_2") ? 0.5
                : mods.Has("ALEXANDERSLEGACY_1") ? 0.25 : DyingChance;
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
