using System;

namespace wServer.realm.worlds
{
    public class SnakePit : DungeonWorld
    {
        private readonly int mapSeed;

        public SnakePit() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal SnakePit(int mapSeed)
        {
            this.mapSeed = mapSeed;
            Name = "Snake Pit";
            SetMusic("Viperidae");
            Background = 0;
            AllowTeleport = true;
            FloorFillSight = true;
            SetRemovalMS(60 * 1000);
        }

        protected override void Init()
        {
            var map = SnakePitMapGenerator.Generate(mapSeed);
            FromGenerated(map);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
