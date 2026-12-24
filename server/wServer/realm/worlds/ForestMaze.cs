using System;

namespace wServer.realm.worlds
{
    public class ForestMaze : DungeonWorld
    {
        private readonly int mapSeed;

        public ForestMaze() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal ForestMaze(int mapSeed)
        {
            this.mapSeed = mapSeed;
            Name = "Forest Maze";
            SetMusic("Nyooms");
            Background = 0;
            Difficulty = 1;
            AllowTeleport = true;
            SetRemovalMS(60 * 1000);
        }

        protected override void Init()
        {
            var map = ForestMazeMapGenerator.Generate(mapSeed);
            FromGenerated(map);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
