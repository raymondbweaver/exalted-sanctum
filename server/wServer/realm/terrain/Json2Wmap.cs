#region

using db;
using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

#endregion

namespace wServer.realm.terrain
{
    public class Json2Wmap
    {
        public static void Convert(RealmManager manager, string from, string to)
        {
            byte[] x = Convert(manager, File.ReadAllText(from));
            File.WriteAllBytes(to, x);
        }

        public static byte[] Convert(RealmManager manager, string json)
        {
            json_dat obj = JsonConvert.DeserializeObject<json_dat>(json);
            byte[] dat = Zlib.Decompress(obj.data);

            Dictionary<ushort, TerrainTile> tileDict = new Dictionary<ushort, TerrainTile>();
            for (int i = 0; i < obj.dict.Length; i++)
            {
                MapLoc o = obj.dict[i];
                tileDict[(ushort)i] = new TerrainTile
                {
                    TileId = o.ground == null ? (ushort)0xff : manager.GameData.IdToTileType[o.ground],
                    TileObj = o.objs == null ? null : o.objs[0].id,
                    Name = o.objs == null ? "" : o.objs[0].name ?? "",
                    Terrain = TerrainType.None,
                    Region =
                        o.regions == null
                            ? TileRegion.None
                            : (TileRegion)Enum.Parse(typeof(TileRegion), o.regions[0].id.Replace(' ', '_'))
                };
            }

            int w = obj.width, h = obj.height;
            if ((long)w * h * 2 > dat.Length) throw new EndOfStreamException("map data: " + dat.Length + " bytes for " + w + "x" + h);
            var remap = new short[65536];
            for (int i = 0; i < remap.Length; i++) remap[i] = -1;
            var order = new List<TerrainTile>();
            var index = new Dictionary<TerrainTile, short>(WorldMapExporter.SameTile);
            var squares = new byte[w * h * 3];
            for (int k = 0, o = 0; k < w * h; k++, o += 3)
            {
                int j = (dat[2 * k] << 8) | dat[2 * k + 1];
                short e = remap[j];
                if (e < 0)
                {
                    TerrainTile tile = tileDict[(ushort)j];
                    if (!index.TryGetValue(tile, out e))
                    {
                        e = (short)order.Count;
                        order.Add(tile);
                        index.Add(tile, e);
                    }
                    remap[j] = e;
                }
                squares[o] = (byte)(e & 0xff);
                squares[o + 1] = (byte)(e >> 8);
            }
            return WorldMapExporter.Write(order, w, h, squares, false);
        }

        private struct json_dat
        {
            public byte[] data { get; set; }
            public MapLoc[] dict { get; set; }
            public int height { get; set; }
            public int width { get; set; }
        }

        private struct MapLoc
        {
            public string ground { get; set; }
            public MapObj[] objs { get; set; }
            public MapObj[] regions { get; set; }
        }

        private struct MapObj
        {
            public string id { get; set; }
            public string name { get; set; }
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
