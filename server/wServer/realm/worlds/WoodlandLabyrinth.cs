using System;
using System.IO;
using wServer.networking;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    public class WoodlandLabyrinth : World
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
            FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, map.ToJson())));
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new WoodlandLabyrinth());
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
