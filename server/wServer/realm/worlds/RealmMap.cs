using db;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using log4net;
using Newtonsoft.Json;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    internal static partial class RealmMap
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(RealmMap));
        private static readonly object gate = new object();
        private static string loadedName;
        private static byte[] wmap;
        private static Biomes biomes;

#pragma warning disable 0649
        private sealed class Roster
        {
            public int tiles;
            public object[][] enemies;
        }

        public sealed class Beacon
        {
            public string name, biome;
            public int x, y;
        }

        private sealed class Biomes
        {
            public int width, height;
            public string[] biomes;
            public byte[] biome;
            public byte[] own;
            public Beacon[] beacons;
            public Dictionary<string, Roster> rosters;
        }
#pragma warning restore 0649

        public const string DefaultMap = "realm.jm";
        public const string Generated = "generated";

        public static string Configured
        {
            get
            {
                string name;
                if (!Program.Settings.TryGetValue("realmMap", out name) || name == null || name.Trim().Length == 0)
                    return DefaultMap;
                name = name.Trim();
                return name.Equals(Generated, StringComparison.OrdinalIgnoreCase) ? null : name;
            }
        }

        public static void LogChoice()
        {
            string name = Configured;
            if (name == null)
                log.Info("Realm: the old generated Realm (realmMap:generated)");
            else if (!File.Exists(Path.Combine(MapStore.Folder, name)))
                log.ErrorFormat("Realm: {0} is not in {1}; realms will fail to open (copy the maps folder, or set realmMap:generated)", name, MapStore.Folder);
            else
                log.InfoFormat("Realm: fixed map {0} from {1}{2}", name, MapStore.Folder, name == DefaultMap ? "" : " (realmMap in wServer.cfg)");
        }

        public static Stream Open(RealmManager manager, string name)
        {
            lock (gate)
            {
                if (wmap == null || loadedName != name)
                {
                    var watch = Stopwatch.StartNew();
                    string path = Path.Combine(MapStore.Folder, name);
                    wmap = Json2Wmap.Convert(manager, File.ReadAllText(path));
                    biomes = ReadBiomes(Path.ChangeExtension(path, ".biomes.json"));
                    decor = ReadDecor(Path.ChangeExtension(path, ".decor.json"));
                    ReadWinter(path);
                    picks = null;
                    loadedName = name;
                    log.InfoFormat("Realm map {0} read and converted in {1} ms", path, watch.ElapsedMilliseconds);
                }
                return new MemoryStream(wmap, 0, wmap.Length, false, true);
            }
        }

        private static Biomes ReadBiomes(string path)
        {
            if (!File.Exists(path))
            {
                log.WarnFormat("{0} is missing: the Realm will have no enemies", path);
                return null;
            }
            var read = JsonConvert.DeserializeObject<Biomes>(File.ReadAllText(path));
            read.biome = Zlib.Decompress(read.biome);
            if (read.own != null) read.own = Zlib.Decompress(read.own);
            return read;
        }

        public static Beacon[] Beacons { get { return biomes?.beacons ?? new Beacon[0]; } }

        private static WmapTerrain TerrainOf(string biome)
        {
            WmapTerrain terrain;
            return Enum.TryParse("Realm" + biome.Replace(" ", ""), out terrain) ? terrain : WmapTerrain.None;
        }

        public static void SetTerrain(World world)
        {
            var watch = Stopwatch.StartNew();
            Biomes b = biomes;
            Wmap map = world.Map;
            if (b == null || b.width != map.Width || b.height != map.Height) return;
            var terrains = Array.ConvertAll(b.biomes, TerrainOf);
            for (int y = 0; y < map.Height; y++)
                for (int x = 0; x < map.Width; x++)
                {
                    WmapTile tile = map[x, y];
                    WmapTerrain terrain = b.own == null || b.own[x + y * b.width] != 0 ? terrains[b.biome[x + y * b.width]] : WmapTerrain.None;
                    if (terrain == tile.Terrain) continue;
                    tile.Terrain = terrain;
                    map[x, y] = tile;
                }
            log.InfoFormat("Realm terrain from biomes in {0} ms", watch.ElapsedMilliseconds);
        }

        public static Dictionary<WmapTerrain, Tuple<int, Tuple<string, double>[]>> Spawns(RealmManager manager)
        {
            var table = new Dictionary<WmapTerrain, Tuple<int, Tuple<string, double>[]>>();
            Biomes b = biomes;
            if (b == null || b.rosters == null) return table;
            foreach (var r in b.rosters)
            {
                WmapTerrain terrain = TerrainOf(r.Key);
                var picks = new List<Tuple<string, double>>();
                foreach (var e in r.Value.enemies)
                {
                    string name = (string)e[0];
                    if (manager.GameData.IdToObjectType.ContainsKey(name)) picks.Add(Tuple.Create(name, Convert.ToDouble(e[1])));
                    else log.WarnFormat("Realm roster of {0}: no enemy called {1} in the data", r.Key, name);
                }
                if (terrain != WmapTerrain.None && picks.Count > 0) table[terrain] = Tuple.Create(Math.Max(1, r.Value.tiles), picks.ToArray());
            }
            return table;
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
