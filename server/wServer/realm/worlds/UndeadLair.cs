using System;
using System.IO;
using wServer.networking;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    public class UndeadLair : World
    {
        private readonly int mapSeed;

        public UndeadLair() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal UndeadLair(int mapSeed)
        {
            this.mapSeed = mapSeed;
            Name = "Undead Lair";
            SetMusic("Mortuus");
            Background = 0;
            AllowTeleport = true;
            FloorFillSight = true;
            SetRemovalMS(60 * 1000);
        }

        internal UndeadLairMapGenerator.Summary Layout { get; private set; }

        protected override void Init()
        {
            UndeadLairMapGenerator.Summary summary;
            var map = UndeadLairMapGenerator.Generate(mapSeed, out summary);
            Layout = summary;
            FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, map.ToJson())));
        }

        public override World GetInstance(Client Client)
        {
            return Manager.AddWorld(new UndeadLair());
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
