using System;

namespace wServer.realm.worlds
{
    public class SpriteWorld : DungeonWorld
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
            FromGenerated(map);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
