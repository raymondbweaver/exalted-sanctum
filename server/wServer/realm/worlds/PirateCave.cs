using System;

namespace wServer.realm.worlds
{
    public class PirateCave : DungeonWorld
    {
        private readonly int mapSeed;

        public PirateCave() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal PirateCave(int mapSeed)
        {
            this.mapSeed = mapSeed;
            Name = "Pirate Cave";
            SetMusic("Scallywag");
            Background = 0;
            Difficulty = 1;
            AllowTeleport = true;
            SetRemovalMS(20 * 60 * 1000);
        }

        protected override void Init()
        {
            var map = PirateCaveMapGenerator.Generate(mapSeed);
            FromGenerated(map);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
