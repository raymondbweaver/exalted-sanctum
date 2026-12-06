using System;
using System.IO;
using wServer.networking;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    public class ForestMaze : World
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
            FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, map.ToJson())));
        }

        public override World GetInstance(Client Client)
        {
            return Manager.AddWorld(new ForestMaze());
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
