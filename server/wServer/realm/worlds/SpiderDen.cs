using System;
using System.IO;
using wServer.networking;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    public class SpiderDen : World
    {
        private readonly int mapSeed;

        public SpiderDen() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal SpiderDen(int mapSeed)
        {
            this.mapSeed = mapSeed;
            Name = "Spider Den";
            SetMusic("Crits");
            Background = 0;
            Difficulty = 1;
            AllowTeleport = true;
            FloorFillSight = true;
            SetRemovalMS(60 * 1000);
        }

        protected override void Init()
        {
            var map = SpiderDenMapGenerator.Generate(mapSeed);
            FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, map.ToJson())));
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new SpiderDen());
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
