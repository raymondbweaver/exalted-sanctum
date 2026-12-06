using System;
using System.IO;
using wServer.networking;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    public class SpriteWorld : World
    {
        private readonly int mapSeed;

        public int ArenaX { get; private set; }
        public int ArenaY { get; private set; }

        public SpriteWorld() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal SpriteWorld(int mapSeed)
        {
            this.mapSeed = mapSeed;
            Name = "Sprite World";
            SetMusic("Arc_Sancts");
            Background = 4;
            AllowTeleport = true;
            SetRemovalMS(60 * 1000);
        }

        protected override void Init()
        {
            SpriteWorldMapGenerator.Summary summary;
            var map = SpriteWorldMapGenerator.Generate(mapSeed, out summary);
            ArenaX = summary.ArenaX;
            ArenaY = summary.ArenaY;
            FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, map.ToJson())));
        }

        public override World GetInstance(Client Client)
        {
            return Manager.AddWorld(new SpriteWorld());
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
