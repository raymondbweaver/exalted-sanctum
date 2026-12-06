using System;
using System.IO;
using wServer.networking;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    public class MagicWoods : World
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
            FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, map.ToJson())));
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

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new MagicWoods());
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
