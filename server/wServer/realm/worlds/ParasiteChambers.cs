using System;

namespace wServer.realm.worlds
{
    public class ParasiteChambers : DungeonWorld
    {
        private readonly int mapSeed;
        private readonly bool? treasure;

        public ParasiteChambers() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal ParasiteChambers(int mapSeed, bool? treasure = null)
        {
            this.mapSeed = mapSeed;
            this.treasure = treasure;
            Name = "Parasite Chambers";
            SetMusic("Mistenuse");
            Background = 0;
            Difficulty = 5;
            AllowTeleport = true;
            FloorFillSight = true;
            SetRemovalMS(60 * 1000);
        }

        internal int Seed { get { return mapSeed; } }
        internal ParasiteChambersMapGenerator.Summary Layout { get; private set; }

        protected override void Init()
        {
            ParasiteChambersMapGenerator.Summary summary;
            var map = ParasiteChambersMapGenerator.Generate(mapSeed, out summary, treasure);
            Layout = summary;
            FromGenerated(map);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
