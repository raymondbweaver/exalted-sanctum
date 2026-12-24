using System;

namespace wServer.realm.worlds
{
    public class UndeadLair : DungeonWorld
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
            FromGenerated(map);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
