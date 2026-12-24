using System;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public class Manor : DungeonWorld
    {
        private readonly int mapSeed;

        public Manor() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal Manor(int mapSeed)
        {
            this.mapSeed = mapSeed;
            Name = "Manor of the Immortals";
            SetMusic("Manor");
            Background = 0;
            AllowTeleport = true;
            FloorFillSight = true;
            SetRemovalMS(60 * 1000);
        }

        internal ManorMapGenerator.Summary Layout { get; private set; }

        protected override void Init()
        {
            ManorMapGenerator.Summary summary;
            var map = ManorMapGenerator.Generate(mapSeed, out summary);
            Layout = summary;
            FromGenerated(map);
        }

        internal int EnemiesAlive()
        {
            int n = 0;
            foreach (var e in Enemies.Values)
                if (e.ObjectDesc != null && e.ObjectDesc.ObjectId != ManorMapGenerator.Secret) n++;
            return n;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
