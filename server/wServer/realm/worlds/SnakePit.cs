using System;
using System.IO;
using wServer.networking;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    public class SnakePit : World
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
            FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, map.ToJson())));
        }

        public override World GetInstance(Client Client)
        {
            return Manager.AddWorld(new SnakePit());
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
