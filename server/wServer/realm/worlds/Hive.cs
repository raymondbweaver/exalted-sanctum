using System;
using System.IO;
using wServer.networking;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    public class Hive : World
    {
        private readonly int mapSeed;

        public Hive() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal Hive(int mapSeed)
        {
            this.mapSeed = mapSeed;
            Name = "The Hive";
            SetMusic("Matriarchy");
            Background = 0;
            Difficulty = 2;
            AllowTeleport = true;
            FloorFillSight = true;
            SetRemovalMS(60 * 1000);
        }

        protected override void Init()
        {
            var map = HiveMapGenerator.Generate(mapSeed);
            FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, map.ToJson())));
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new Hive());
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
