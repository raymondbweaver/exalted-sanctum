using db;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using wServer.realm.entities;
using wServer.realm.terrain;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class DumpWorldCommand : Command
    {
        public DumpWorldCommand() : base("dumpworld", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var world = player.Owner;
            if (world == null || world.Map == null) return false;
            string name = Regex.Replace(args ?? "", "[^A-Za-z0-9_-]", "");
            if (name.Length == 0) name = Regex.Replace(world.Name ?? "world", "[^A-Za-z0-9_-]", "") + "-" + DateTime.Now.ToString("HHmmss");
            var map = world.Map;
            var dat = world.Manager.GameData;
            int w = map.Width, h = map.Height;
            var dict = new List<Dictionary<string, object>>();
            var index = new Dictionary<string, int>();
            var data = new byte[w * h * 2];
            int i = 0;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    WmapTile t = map[x, y];
                    string ground, obj = null;
                    if (!dat.TileTypeToId.TryGetValue(t.TileId, out ground)) ground = "";
                    if (t.ObjType != 0 && !dat.ObjectTypeToId.TryGetValue(t.ObjType, out obj)) obj = "0x" + t.ObjType.ToString("x");
                    string region = t.Region == TileRegion.None ? null : t.Region.ToString();
                    string key = ground + "|" + obj + "|" + region;
                    int n;
                    if (!index.TryGetValue(key, out n))
                    {
                        var e = new Dictionary<string, object> { { "ground", ground } };
                        if (obj != null) e["objs"] = new[] { new Dictionary<string, string> { { "id", obj } } };
                        if (region != null) e["regions"] = new[] { new Dictionary<string, string> { { "id", region } } };
                        index[key] = n = dict.Count;
                        dict.Add(e);
                    }
                    data[i] = (byte)(n >> 8);
                    data[i + 1] = (byte)(n & 0xff);
                    i += 2;
                }
            Directory.CreateDirectory("logs");
            string jmPath = Path.GetFullPath(Path.Combine("logs", name + ".jm"));
            File.WriteAllText(jmPath, JsonConvert.SerializeObject(new { width = w, height = h, dict, data = Zlib.Compress(data) }));
            var enemies = world.Enemies.Values.Select(e => new
            {
                x = Math.Round(e.X, 2), y = Math.Round(e.Y, 2), id = e.ObjectDesc?.ObjectId ?? ("0x" + e.ObjectType.ToString("x")),
                quest = e.ObjectDesc != null && e.ObjectDesc.Quest, hero = e.ObjectDesc != null && e.ObjectDesc.Hero, god = e.ObjectDesc != null && e.ObjectDesc.God
            }).ToList();
            var statics = world.StaticObjects.Values.Select(s => new { x = Math.Round(s.X, 2), y = Math.Round(s.Y, 2), id = s.ObjectDesc?.ObjectId ?? ("0x" + s.ObjectType.ToString("x")) }).ToList();
            File.WriteAllText(Path.ChangeExtension(jmPath, ".entities.json"), JsonConvert.SerializeObject(new { world = world.Name, enemies, statics }));
            player.SendInfo(name + ".jm: " + w + "x" + h + ", " + dict.Count + " tile kinds, " + enemies.Count + " enemies, " + statics.Count + " static entities, in " + Path.GetDirectoryName(jmPath));
            return true;
        }
    }
}
#endif
// Last modified by raymond at 11:41 AM EST December 8th, 2026
