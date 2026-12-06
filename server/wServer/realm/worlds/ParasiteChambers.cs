using System;
using System.IO;
using wServer.networking;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    public class ParasiteChambers : World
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
            FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, map.ToJson())));
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new ParasiteChambers());
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
