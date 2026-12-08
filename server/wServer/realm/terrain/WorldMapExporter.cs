using db;
using System;
using System.Collections.Generic;
using System.IO;

namespace wServer.realm.terrain
{
    internal class WorldMapExporter
    {
        public static void Export(TerrainTile[,] tiles, string path)
        {
            File.WriteAllBytes(path, Export(tiles));
        }

        public static byte[] Export(TerrainTile[,] tiles)
        {
            return Export(tiles, true);
        }

        public static byte[] Export(TerrainTile[,] tiles, bool compress)
        {
            var dict = new List<TerrainTile>();
            var index = new Dictionary<TerrainTile, short>(SameTile);

            int w = tiles.GetLength(0);
            int h = tiles.GetLength(1);
            var dat = new byte[w*h*3];
            int idx = 0;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    TerrainTile tile = tiles[x, y];
                    short i;
                    if (!index.TryGetValue(tile, out i))
                    {
                        i = (short) dict.Count;
                        dict.Add(tile);
                        index.Add(tile, i);
                    }
                    dat[idx] = (byte) (i & 0xff);
                    dat[idx + 1] = (byte) (i >> 8);
                    dat[idx + 2] = tile.Elevation;
                    idx += 3;
                }
            return Write(dict, w, h, dat, compress);
        }

        internal static byte[] Write(List<TerrainTile> dict, int w, int h, byte[] dat, bool compress)
        {
            var ms = new MemoryStream(dat.Length + dict.Count * 16 + 16);
            using (var wtr = new BinaryWriter(ms))
            {
                wtr.Write((short) dict.Count);
                foreach (TerrainTile i in dict)
                {
                    wtr.Write(i.TileId);
                    wtr.Write(i.TileObj ?? "");
                    wtr.Write(i.Name ?? "");
                    wtr.Write((byte) i.Terrain);
                    wtr.Write((byte) i.Region);
                }
                wtr.Write(w);
                wtr.Write(h);
                wtr.Write(dat);
                wtr.Flush();
                byte[] buff = compress ? Zlib.Compress(ms.ToArray()) : null;
                int length = compress ? buff.Length : (int)ms.Length;
                var ret = new byte[length + 1];
                Buffer.BlockCopy(compress ? buff : ms.GetBuffer(), 0, ret, 1, length);
                ret[0] = (byte)(compress ? 2 : 3);
                return ret;
            }
        }

        internal static readonly IEqualityComparer<TerrainTile> SameTile = new TileComparer();

        private sealed class TileComparer : IEqualityComparer<TerrainTile>
        {
            public bool Equals(TerrainTile a, TerrainTile b) { return a.Equals(b); }

            public int GetHashCode(TerrainTile t)
            {
                unchecked
                {
                    int hash = t.TileId * 31 + (int)t.Terrain;
                    hash = hash * 31 + (int)t.Region;
                    hash = hash * 31 + (t.TileObj == null ? 0 : t.TileObj.GetHashCode());
                    return hash * 31 + (t.Name == null ? 0 : t.Name.GetHashCode());
                }
            }
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
