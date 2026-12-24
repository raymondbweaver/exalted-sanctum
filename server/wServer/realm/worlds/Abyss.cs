using System;

namespace wServer.realm.worlds
{
    public class Abyss : DungeonWorld
    {
        private readonly int mapSeed;

        public Abyss() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal Abyss(int mapSeed)
        {
            this.mapSeed = mapSeed;
            Id = ABYSS;
            Name = "Abyss of Demons";
            SetMusic("Belial");
            Background = 0;
            Difficulty = 4;
            AllowTeleport = true;
            FloorFillSight = true;
            SetRemovalMS(20 * 60 * 1000);
        }

        protected override void Init()
        {
            var map = AbyssMapGenerator.Generate(mapSeed);
            FromGenerated(map);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
