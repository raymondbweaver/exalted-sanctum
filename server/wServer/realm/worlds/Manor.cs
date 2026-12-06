using System;
using System.IO;
using wServer.networking;
using wServer.realm.entities;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    public class Manor : World
    {
        private readonly int mapSeed;

        public Manor() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal Manor(int mapSeed)
        {
            this.mapSeed = mapSeed;
            Name = "Manor of the Immortals";
            SetMusic("Manor");
            Background = 0;
            AllowTeleport = true;
            FloorFillSight = true;
            SetRemovalMS(60 * 1000);
        }

        internal ManorMapGenerator.Summary Layout { get; private set; }

        protected override void Init()
        {
            ManorMapGenerator.Summary summary;
            var map = ManorMapGenerator.Generate(mapSeed, out summary);
            Layout = summary;
            FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, map.ToJson())));
        }

        internal int EnemiesAlive()
        {
            int n = 0;
            foreach (var e in Enemies.Values)
                if (e.ObjectDesc != null && e.ObjectDesc.ObjectId != ManorMapGenerator.Secret) n++;
            return n;
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new Manor());
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
