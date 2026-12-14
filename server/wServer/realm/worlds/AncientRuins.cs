using System;
using System.IO;
using wServer.networking;
using wServer.realm.entities;
using wServer.realm.terrain;
using db;

namespace wServer.realm.worlds
{
    public class AncientRuins : World
    {
        private readonly int mapSeed;
        private readonly bool? treasure;

        public AncientRuins() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal AncientRuins(int mapSeed, bool? treasure = null)
        {
            this.mapSeed = mapSeed;
            this.treasure = treasure;
            Name = "Ancient Ruins";
            Background = 0;
            AllowTeleport = true;
            FloorFillSight = true;
            SetRemovalMS(60 * 1000);
        }

        internal AncientRuinsMapGenerator.Summary Layout { get; private set; }

        protected override void Init()
        {
            AncientRuinsMapGenerator.Summary summary;
            var map = AncientRuinsMapGenerator.Generate(mapSeed, out summary, treasure);
            Layout = summary;
            FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, map.ToJson())));
            ushort noSink;
            if (!Manager.GameData.IdToTileType.TryGetValue(AncientRuinsMapGenerator.NoSink, out noSink)) return;
            ushort cover = Manager.GameData.IdToObjectType[AncientRuinsMapGenerator.RockCover];
            for (int y = 0; y < Map.Height; y++)
                for (int x = 0; x < Map.Width; x++)
                {
                    var tile = Map[x, y];
                    if (tile.TileId != noSink || tile.ObjType != 0) continue;
                    var clone = tile.Clone();
                    clone.ObjType = cover;
                    ObjectDesc od;
                    Manager.GameData.ObjectDescs.TryGetValue(cover, out od);
                    clone.ObjectDesc = od;
                    Map[x, y] = clone;
                }
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new AncientRuins());
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
