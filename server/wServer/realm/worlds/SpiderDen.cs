using System;

namespace wServer.realm.worlds
{
    public class SpiderDen : DungeonWorld
    {
        private readonly int mapSeed;

        public SpiderDen() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal SpiderDen(int mapSeed)
        {
            this.mapSeed = mapSeed;
            Name = "Spider Den";
            SetMusic("Crits");
            Background = 0;
            Difficulty = 1;
            AllowTeleport = true;
            FloorFillSight = true;
            SetRemovalMS(60 * 1000);
        }

        protected override void Init()
        {
            var map = SpiderDenMapGenerator.Generate(mapSeed);
            FromGenerated(map);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
