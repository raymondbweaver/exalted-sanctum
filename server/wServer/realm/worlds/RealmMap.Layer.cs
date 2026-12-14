using System;
using wServer.realm.terrain;
using db;

namespace wServer.realm.worlds
{
    internal static partial class RealmMap
    {
        public static string[] BiomeNames { get { return biomes?.biomes ?? new string[0]; } }

        public static int BiomeIndex(int x, int y)
        {
            Biomes b = biomes;
            if (b == null || x < 0 || y < 0 || x >= b.width || y >= b.height) return -1;
            return b.biome[x + y * b.width];
        }

        public static int StrewBox(World world, int x0, int y0, int x1, int y1, Random rng, Func<int, int, bool> skip)
        {
            Biomes b = biomes;
            Wmap map = world.Map;
            if (b == null || decor == null || picks == null || groundPicks == null || b.width != map.Width || b.height != map.Height) return 0;
            var dat = world.Manager.GameData;
            int placed = 0;
            for (int y = Math.Max(0, y0); y <= Math.Min(map.Height - 1, y1); y++)
                for (int x = Math.Max(0, x0); x <= Math.Min(map.Width - 1, x1); x++)
                {
                    WmapTile tile = map[x, y];
                    if (tile.ObjType != 0 || tile.Region != TileRegion.None || skip(x, y)) continue;
                    Pick[] p;
                    if (!picks.TryGetValue(b.biome[x + y * map.Width] << 16 | tile.TileId, out p) && !groundPicks.TryGetValue(tile.TileId, out p)) continue;
                    if (p.Length == 0) continue;
                    double u = rng.NextDouble();
                    if (u >= p[p.Length - 1].Upto) continue;
                    int k = 0;
                    while (p[k].Upto <= u) k++;
                    tile = tile.Clone();
                    tile.ObjType = p[k].Type;
                    tile.ObjId = world.GetNextEntityId();
                    ObjectDesc od;
                    dat.ObjectDescs.TryGetValue(tile.ObjType, out od);
                    tile.ObjectDesc = od;
                    map[x, y] = tile;
                    placed++;
                }
            return placed;
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
