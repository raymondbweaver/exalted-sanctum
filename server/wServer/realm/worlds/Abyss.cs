using System;
using System.IO;
using wServer.networking;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    public class Abyss : World
    {
        private readonly int mapSeed;

        public Abyss() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal Abyss(int mapSeed)
        {
            this.mapSeed = mapSeed;
            Id = ABYSS;
            Name = "Abyss of Demons";
            SetMusic("Belial");
            Background = 0;
            Difficulty = 4;
            AllowTeleport = true;
            FloorFillSight = true;
            SetRemovalMS(20 * 60 * 1000);
        }

        protected override void Init()
        {
            var map = AbyssMapGenerator.Generate(mapSeed);
            FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, map.ToJson())));
        }

        public override World GetInstance(Client Client)
        {
            return Manager.AddWorld(new Abyss());
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
