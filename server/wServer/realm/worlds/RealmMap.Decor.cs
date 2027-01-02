using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Newtonsoft.Json;
using wServer.realm.terrain;
using db;

namespace wServer.realm.worlds
{
    internal static partial class RealmMap
    {
#pragma warning disable CS0649
        private sealed class Decor
        {
            public string[] walks;
            public int[][] clear;
            public Dictionary<string, Dictionary<string, GroundDecor>> biomes;
            public Dictionary<string, GroundDecor> grounds;
        }

        private sealed class GroundDecor
        {
            public int tiles;
            public Dictionary<string, double> per_tile;
        }
#pragma warning restore CS0649

        private struct Pick
        {
            public ushort Type;
            public double Upto;
        }

        internal sealed class DecorTally
        {
            public int Seed;
            public string[] Biomes;
            public int[] Tiles;
            public Dictionary<ushort, int>[] Strewn;
        }

        private static Decor decor;
        private static Dictionary<int, Pick[]> picks;
        private static Dictionary<int, Pick[]> groundPicks;
        private static bool[] clear;
        private static readonly ConditionalWeakTable<World, DecorTally> tallies = new ConditionalWeakTable<World, DecorTally>();

        private static Decor ReadDecor(string path)
        {
            if (!File.Exists(path))
            {
                log.WarnFormat("{0} is missing: the Realm will have no strewn decorations", path);
                return null;
            }
            return JsonConvert.DeserializeObject<Decor>(File.ReadAllText(path));
        }

        private static Pick[] ToPicks(XmlData dat, GroundDecor ground)
        {
            var list = new List<Pick>();
            double upto = 0;
            foreach (var kv in ground.per_tile ?? new Dictionary<string, double>())
            {
                ushort type;
                if (!dat.IdToObjectType.TryGetValue(kv.Key, out type)) { log.WarnFormat("Realm decor: no object called {0} in the data", kv.Key); continue; }
                upto += kv.Value;
                list.Add(new Pick { Type = type, Upto = upto });
            }
            return list.ToArray();
        }

        private static void PreparePicks(RealmManager manager, Biomes b, Decor d)
        {
            var dat = manager.GameData;
            var table = new Dictionary<int, Pick[]>();
            foreach (var biome in d.biomes)
            {
                int bi = Array.IndexOf(b.biomes, biome.Key);
                if (bi < 0) { log.WarnFormat("Realm decor: no biome called {0} in the biomes file", biome.Key); continue; }
                foreach (var ground in biome.Value)
                {
                    ushort tileType;
                    if (!dat.IdToTileType.TryGetValue(ground.Key, out tileType)) { log.WarnFormat("Realm decor: no ground called {0} in the data", ground.Key); continue; }
                    table[bi << 16 | tileType] = ToPicks(dat, ground.Value);
                }
            }
            var pooled = new Dictionary<int, Pick[]>();
            foreach (var ground in d.grounds ?? new Dictionary<string, GroundDecor>())
            {
                ushort tileType;
                if (!dat.IdToTileType.TryGetValue(ground.Key, out tileType)) { log.WarnFormat("Realm decor: no ground called {0} in the data", ground.Key); continue; }
                pooled[tileType] = ToPicks(dat, ground.Value);
            }
            var free = new bool[b.width * b.height];
            foreach (var box in d.clear ?? new int[0][])
                for (int y = Math.Max(0, box[1]); y <= Math.Min(b.height - 1, box[3]); y++)
                    for (int x = Math.Max(0, box[0]); x <= Math.Min(b.width - 1, box[2]); x++)
                        free[x + y * b.width] = true;
            foreach (var bc in b.beacons ?? new Beacon[0])
                for (int y = Math.Max(0, bc.y - 18); y <= Math.Min(b.height - 1, bc.y + 12); y++)
                    for (int x = Math.Max(0, bc.x - 15); x <= Math.Min(b.width - 1, bc.x + 15); x++)
                        free[x + y * b.width] = true;
            clear = free;
            groundPicks = pooled;
            picks = table;
        }

        public static void Strew(World world)
        {
            Biomes b = biomes;
            Decor d = decor;
            Wmap map = world.Map;
            if (b == null || d == null || d.biomes == null || b.width != map.Width || b.height != map.Height) return;
            var watch = Stopwatch.StartNew();
            lock (gate)
                if (picks == null) PreparePicks(world.Manager, b, d);
            var table = picks;
            var pooled = groundPicks;
            var free = clear;
            var dat = world.Manager.GameData;
            int seed = (int)Environment.TickCount64 ^ (world.Id * 7919) ^ Guid.NewGuid().GetHashCode();
            var rng = new Random(seed);
            var tally = new DecorTally { Seed = seed, Biomes = b.biomes, Tiles = new int[b.biomes.Length], Strewn = new Dictionary<ushort, int>[b.biomes.Length] };
            for (int i = 0; i < tally.Strewn.Length; i++) tally.Strewn[i] = new Dictionary<ushort, int>();
            int placed = 0, w = map.Width;
            for (int y = 0; y < map.Height; y++)
                for (int x = 0; x < w; x++)
                {
                    if (free[x + y * w]) continue;
                    int bi = b.biome[x + y * w];
                    tally.Tiles[bi]++;
                    WmapTile tile = map[x, y];
                    if (tile.ObjType != 0 || tile.Region != TileRegion.None) continue;
                    Pick[] p;
                    if (!table.TryGetValue(bi << 16 | tile.TileId, out p) && !pooled.TryGetValue(tile.TileId, out p)) continue;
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
                    int n;
                    tally.Strewn[bi].TryGetValue(tile.ObjType, out n);
                    tally.Strewn[bi][tile.ObjType] = n + 1;
                    placed++;
                }
            lock (tallies) { tallies.Remove(world); tallies.Add(world, tally); }
            log.InfoFormat("Realm decorations: {0} strewn (seed {1}) in {2} ms; per biome, strewn/tiles: {3}", placed, seed, watch.ElapsedMilliseconds,
                string.Join(", ", Enumerable.Range(0, b.biomes.Length).Where(i => tally.Tiles[i] > 0)
                    .Select(i => b.biomes[i] + " " + tally.Strewn[i].Values.Sum() + "/" + tally.Tiles[i])));
        }

        internal static DecorTally TallyOf(World world)
        {
            DecorTally t;
            lock (tallies) return tallies.TryGetValue(world, out t) ? t : null;
        }

        private static readonly string[][] Kinds =
        {
            new[] { "tree", "tree", "palm", "pine", "willow", "oak", "stump", "log" },
            new[] { "bush", "bush", "shrub", "hedge", "cactus", "fern", "grass", "weed", "reed", "vine" },
            new[] { "rock", "rock", "boulder", "stone", "pebble", "crystal" },
            new[] { "flower", "flower", "lily", "rose", "tulip", "daisy", "mushroom", "shroom", "blossom" },
        };
        internal static readonly string[] KindNames = { "tree", "bush", "rock", "flower", "other" };

        internal static string KindOf(string name)
        {
            string low = (name ?? "").ToLowerInvariant();
            foreach (var k in Kinds)
                for (int i = 1; i < k.Length; i++)
                    if (low.Contains(k[i])) return k[0];
            return "other";
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
