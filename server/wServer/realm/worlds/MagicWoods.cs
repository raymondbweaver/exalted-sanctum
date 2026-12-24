using System;

namespace wServer.realm.worlds
{
    public class MagicWoods : DungeonWorld
    {
        private readonly int mapSeed;

        public MagicWoods() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal MagicWoods(int mapSeed)
        {
            this.mapSeed = mapSeed;
            Name = "Magic Woods";
            Background = 0;
            Difficulty = 3;
            AllowTeleport = true;
            SetRemovalMS(60 * 1000);
        }

        protected override void Init()
        {
            var map = MagicWoodsMapGenerator.Generate(mapSeed);
            FromGenerated(map);
            ushort top = Manager.GameData.IdToObjectType["MW Big Fountain Top"];
            foreach (var e in Enemies.Values)
            {
                if (e.ObjectDesc.ObjectId != MagicWoodsMapGenerator.Boss) continue;
                var tile = Map[(int) e.X, (int) e.Y].Clone();
                tile.ObjType = top;
                if (tile.ObjId == 0) tile.ObjId = GetNextEntityId();
                Map[(int) e.X, (int) e.Y] = tile;
            }
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
