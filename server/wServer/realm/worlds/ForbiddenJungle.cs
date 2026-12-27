using System;

namespace wServer.realm.worlds
{
    public class ForbiddenJungle : DungeonWorld
    {
        private readonly int mapSeed;

        public ForbiddenJungle() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal ForbiddenJungle(int mapSeed)
        {
            this.mapSeed = mapSeed;
            Name = "Forbidden Jungle";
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
            FromGenerated(map);
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
