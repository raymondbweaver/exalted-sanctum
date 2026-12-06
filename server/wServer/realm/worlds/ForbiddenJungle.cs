using System;
using System.IO;
using wServer.networking;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    public class ForbiddenJungle : World
    {
        private readonly int mapSeed;

        public ForbiddenJungle() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal ForbiddenJungle(int mapSeed)
        {
            this.mapSeed = mapSeed;
            Name = "Forbidden Jungle";
            SetMusic("Quil_Willows");
            Background = 0;
            AllowTeleport = true;
            SetRemovalMS(60 * 1000);
        }

        internal ForbiddenJungleMapGenerator.Summary Layout { get; private set; }

        protected override void Init()
        {
            ForbiddenJungleMapGenerator.Summary summary;
            var map = ForbiddenJungleMapGenerator.Generate(mapSeed, out summary);
            Layout = summary;
            FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, map.ToJson())));
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new ForbiddenJungle());
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
