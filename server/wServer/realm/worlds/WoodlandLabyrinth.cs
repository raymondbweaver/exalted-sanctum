using System;

namespace wServer.realm.worlds
{
    public class WoodlandLabyrinth : DungeonWorld
    {
        private readonly int mapSeed;

        public WoodlandLabyrinth() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal WoodlandLabyrinth(int mapSeed)
        {
            this.mapSeed = mapSeed;
            Name = "Woodland Labyrinth";
            SetMusic("Shwoops");
            Background = 0;
            Difficulty = 5;
            AllowTeleport = true;
            FloorFillSight = true;
            SetRemovalMS(60 * 1000);
        }

        internal int Seed { get { return mapSeed; } }
        internal WoodlandLabyrinthMapGenerator.Summary Layout { get; private set; }

        protected override void Init()
        {
            WoodlandLabyrinthMapGenerator.Summary summary;
            var map = WoodlandLabyrinthMapGenerator.Generate(mapSeed, out summary);
            Layout = summary;
            FromGenerated(map);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
