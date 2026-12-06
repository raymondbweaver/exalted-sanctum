using System;
using System.IO;
using wServer.networking;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    public class PirateCave : World
    {
        private readonly int mapSeed;

        public PirateCave() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal PirateCave(int mapSeed)
        {
            this.mapSeed = mapSeed;
            Name = "Pirate Cave";
            SetMusic("Scallywag");
            Background = 0;
            Difficulty = 1;
            AllowTeleport = true;
            SetRemovalMS(20 * 60 * 1000);
        }

        protected override void Init()
        {
            var map = PirateCaveMapGenerator.Generate(mapSeed);
            FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, map.ToJson())));
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new PirateCave());
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
