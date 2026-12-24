using System;

namespace wServer.realm.worlds
{
    public class Hive : DungeonWorld
    {
        private readonly int mapSeed;

        public Hive() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal Hive(int mapSeed)
        {
            this.mapSeed = mapSeed;
            Name = "The Hive";
            SetMusic("Matriarchy");
            Background = 0;
            Difficulty = 2;
            AllowTeleport = true;
            FloorFillSight = true;
            SetRemovalMS(60 * 1000);
        }

        protected override void Init()
        {
            var map = HiveMapGenerator.Generate(mapSeed);
            FromGenerated(map);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
