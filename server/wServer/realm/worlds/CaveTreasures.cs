using System;
using System.IO;
using System.Linq;
using wServer.networking;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    public class CaveTreasures : World
    {
        private const int BoulderMs = 2000;
        private const float BoulderNear = 25;

        private readonly int mapSeed;
        private int boulderClock;

        public CaveTreasures() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal CaveTreasures(int mapSeed)
        {
            this.mapSeed = mapSeed;
            Name = "Cave of A Thousand Treasures";
            Background = 0;
            AllowTeleport = true;
            FloorFillSight = true;
            SetRemovalMS(60 * 1000);
        }

        internal CaveTreasuresMapGenerator.Summary Layout { get; private set; }

        internal int BouldersRolled { get; private set; }

        protected override void Init()
        {
            CaveTreasuresMapGenerator.Summary summary;
            var map = CaveTreasuresMapGenerator.Generate(mapSeed, out summary);
            Layout = summary;
            FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, map.ToJson())));
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            var l = Layout;
            if (l == null || Players.Count == 0) return;
            float midY = (l.BoulderTop + l.BoulderBottom) / 2f;
            if (!Players.Values.Any(p => Math.Abs(p.X - l.BoulderX) < BoulderNear && Math.Abs(p.Y - midY) < BoulderNear)) return;
            boulderClock -= time.thisTickTimes;
            if (boulderClock > 0) return;
            boulderClock += BoulderMs;
            if (boulderClock <= 0) boulderClock = BoulderMs;
            var boulder = Entity.Resolve(Manager, "Boulder");
            if (boulder == null) return;
            boulder.Move(l.BoulderX + 0.5f, l.BoulderTop + 0.5f);
            EnterWorld(boulder);
            BouldersRolled++;
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new CaveTreasures());
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
