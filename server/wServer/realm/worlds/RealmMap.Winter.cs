using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using db;
using Newtonsoft.Json;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    internal static partial class RealmMap
    {
#pragma warning disable 0649
        private sealed class WinterLayer
        {
            public string biome;
            public int x, y, width, height;
            public Dictionary<string, string> key;
            public string[] own;
            public string[] rows;
            public object[][] objects;
            public object[][] decor;
            public Beacon[] beacons;
        }
#pragma warning restore 0649

        private static WinterLayer winter;
        private static Roster winterRoster;

        public static bool HasWinter { get { return winter != null; } }

        private static void ReadWinter(string mapPath)
        {
            string path = Path.ChangeExtension(mapPath, ".winter.json");
            winter = File.Exists(path) ? JsonConvert.DeserializeObject<WinterLayer>(File.ReadAllText(path)) : null;
            string roster = Path.ChangeExtension(mapPath, ".winter.roster.json");
            winterRoster = File.Exists(roster) ? JsonConvert.DeserializeObject<Roster>(File.ReadAllText(roster)) : null;
        }

        public static Beacon[] BeaconsOf(World world)
        {
            var gw = world as GameWorld;
            return gw != null && gw.Winter && winter?.beacons != null ? Beacons.Concat(winter.beacons).ToArray() : Beacons;
        }

        internal static Beacon[] WinterBeacons { get { return winter?.beacons ?? new Beacon[0]; } }

        internal static Beacon[] AllBeacons
        {
            get
            {
                Beacon[] map = biomes?.beacons, frozen = winter?.beacons;
                var all = allBeacons;
                if (all == null || all.Map != map || all.Winter != frozen)
                    allBeacons = all = new BeaconList { Map = map, Winter = frozen, All = (map ?? new Beacon[0]).Concat(frozen ?? new Beacon[0]).ToArray() };
                return all.All;
            }
        }
        private sealed class BeaconList { public Beacon[] Map, Winter, All; }
        private static volatile BeaconList allBeacons;

        public static int LayWinter(World world)
        {
            WinterLayer w = winter;
            Wmap map = world.Map;
            if (w == null) return 0;
            var watch = Stopwatch.StartNew();
            var dat = world.Manager.GameData;
            var grounds = new Dictionary<char, ushort>();
            foreach (var k in w.key)
            {
                ushort t;
                if (dat.IdToTileType.TryGetValue(k.Value, out t)) grounds[k.Key[0]] = t;
                else log.WarnFormat("Realm winter: no ground called {0} in the data", k.Value);
            }
            var own = new HashSet<ushort>((w.own ?? new string[0]).Where(dat.IdToTileType.ContainsKey).Select(n => dat.IdToTileType[n]));
            WmapTerrain terrain;
            if (!Enum.TryParse("Realm" + w.biome.Replace(" ", ""), out terrain)) terrain = WmapTerrain.None;
            int laid = 0, ownTiles = 0;
            for (int r = 0; r < w.rows.Length; r++)
            {
                string row = w.rows[r];
                for (int c = 0; c < row.Length; c++)
                {
                    ushort ground;
                    int x = w.x + c, y = w.y + r;
                    if (row[c] == '.' || !grounds.TryGetValue(row[c], out ground) || x >= map.Width || y >= map.Height) continue;
                    WmapTile tile = map[x, y].Clone();
                    tile.TileId = ground;
                    tile.ObjType = 0;
                    tile.ObjId = 0;
                    tile.ObjectDesc = null;
                    bool isOwn = own.Contains(ground) && !OnWinterBeacon(w, x, y);
                    tile.Terrain = isOwn ? terrain : WmapTerrain.None;
                    map[x, y] = tile;
                    laid++;
                    if (isOwn) ownTiles++;
                }
            }
            foreach (var o in w.objects ?? new object[0][])
                Put(world, (string)o[0], Convert.ToInt32(o[1]), Convert.ToInt32(o[2]));
            int strewn = StrewWinter(world, w, own);
            log.InfoFormat("Realm winter ({0}): {1} tiles laid, {2} of its own ground, {3} decorations strewn, in {4} ms",
                w.biome, laid, ownTiles, strewn, watch.ElapsedMilliseconds);
            return ownTiles;
        }

        private static bool OnWinterBeacon(WinterLayer w, int x, int y)
        {
            return (w.beacons ?? new Beacon[0]).Any(b => x >= b.x - 15 && x <= b.x + 15 && y >= b.y - 18 && y <= b.y + 12);
        }

        private static void Put(World world, string name, int x, int y)
        {
            var dat = world.Manager.GameData;
            ushort type;
            if (!dat.IdToObjectType.TryGetValue(name, out type)) { log.WarnFormat("Realm winter: no object called {0} in the data", name); return; }
            if (x < 0 || y < 0 || x >= world.Map.Width || y >= world.Map.Height) return;
            WmapTile tile = world.Map[x, y].Clone();
            tile.ObjType = type;
            tile.ObjId = world.GetNextEntityId();
            ObjectDesc od;
            dat.ObjectDescs.TryGetValue(type, out od);
            tile.ObjectDesc = od;
            world.Map[x, y] = tile;
        }

        private static int StrewWinter(World world, WinterLayer w, HashSet<ushort> own)
        {
            var dat = world.Manager.GameData;
            var kinds = new List<KeyValuePair<ushort, double>>();
            double upto = 0;
            foreach (var d in w.decor ?? new object[0][])
            {
                ushort type;
                if (!dat.IdToObjectType.TryGetValue((string)d[0], out type)) { log.WarnFormat("Realm winter: no decoration called {0} in the data", d[0]); continue; }
                upto += Convert.ToDouble(d[1]);
                kinds.Add(new KeyValuePair<ushort, double>(type, upto));
            }
            if (kinds.Count == 0) return 0;
            var rng = logic.Behavior.Random;
            int placed = 0;
            for (int y = w.y; y < Math.Min(world.Map.Height, w.y + w.height); y++)
                for (int x = w.x; x < Math.Min(world.Map.Width, w.x + w.width); x++)
                {
                    WmapTile tile = world.Map[x, y];
                    if (tile.ObjType != 0 || tile.Region != TileRegion.None || !own.Contains(tile.TileId) || OnWinterBeacon(w, x, y)) continue;
                    double u = rng.NextDouble();
                    if (u >= upto) continue;
                    int k = 0;
                    while (kinds[k].Value <= u) k++;
                    tile = tile.Clone();
                    tile.ObjType = kinds[k].Key;
                    tile.ObjId = world.GetNextEntityId();
                    ObjectDesc od;
                    dat.ObjectDescs.TryGetValue(tile.ObjType, out od);
                    tile.ObjectDesc = od;
                    world.Map[x, y] = tile;
                    placed++;
                }
            return placed;
        }

        public static void CountWinter(World world, out int snow, out int own, out int decor)
        {
            snow = own = decor = 0;
            WinterLayer w = winter;
            if (w == null) return;
            var dat = world.Manager.GameData;
            var grounds = new HashSet<ushort>((w.own ?? new string[0]).Where(dat.IdToTileType.ContainsKey).Select(n => dat.IdToTileType[n]));
            var kinds = new HashSet<ushort>((w.decor ?? new object[0][]).Select(d => (string)d[0]).Where(dat.IdToObjectType.ContainsKey)
                .Select(n => dat.IdToObjectType[n]));
            for (int y = w.y; y < Math.Min(world.Map.Height, w.y + w.height); y++)
                for (int x = w.x; x < Math.Min(world.Map.Width, w.x + w.width); x++)
                {
                    WmapTile tile = world.Map[x, y];
                    if (grounds.Contains(tile.TileId)) snow++;
                    if (tile.Terrain == WmapTerrain.RealmEternalFrost) own++;
                    if (tile.ObjType != 0 && kinds.Contains(tile.ObjType)) decor++;
                }
        }

        public static void AddWinterSpawns(RealmManager manager, Dictionary<WmapTerrain, Tuple<int, Tuple<string, double>[]>> table)
        {
            WinterLayer w = winter;
            Roster r = winterRoster;
            WmapTerrain terrain;
            if (w == null || r?.enemies == null || !Enum.TryParse("Realm" + w.biome.Replace(" ", ""), out terrain)) return;
            var picks = new List<Tuple<string, double>>();
            foreach (var e in r.enemies)
            {
                string name = (string)e[0];
                if (manager.GameData.IdToObjectType.ContainsKey(name)) picks.Add(Tuple.Create(name, Convert.ToDouble(e[1])));
                else log.InfoFormat("Realm roster of {0}: no enemy called {1} in the data", w.biome, name);
            }
            if (picks.Count > 0) table[terrain] = Tuple.Create(Math.Max(1, r.tiles), picks.ToArray());
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
