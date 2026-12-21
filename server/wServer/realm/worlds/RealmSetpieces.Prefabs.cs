using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Newtonsoft.Json;
using wServer.realm.entities;
using wServer.realm.terrain;
using db;

namespace wServer.realm.worlds
{
    internal static partial class RealmSetpieces
    {
        private const int RollTries = 4000;
        internal const string WalkPlace = "Setpiece (walk's place): ";
        private static string prefabsName;
        private static PrefabTable prefabs;
        private static readonly object pieceOwner = new object();
        private static readonly ConditionalWeakTable<World, List<LaidPiece>> laidPieces = new ConditionalWeakTable<World, List<LaidPiece>>();
        private static readonly ConditionalWeakTable<World, List<string>> unlaidPieces = new ConditionalWeakTable<World, List<string>>();
        private static readonly ConditionalWeakTable<World, CountPick> countPicks = new ConditionalWeakTable<World, CountPick>();

        private sealed class CountPick
        {
            public HashSet<Prefab> Resting = new HashSet<Prefab>();
            public Dictionary<KindCount, int> Picked = new Dictionary<KindCount, int>();
        }

        private static string bareName;
        private static byte[] rollBiome;
        private static Dictionary<int, int[]> rollTiles;
        private static bool[] bareRoad;
        private static int bareWidth;
        private static HashSet<ushort> floorTypes;
        private const byte NoRoll = 255;
        private const int RoadMargin = 1;

#pragma warning disable 0649
        private sealed class PrefabTable
        {
            public List<Prefab> pieces;
            public string[] floors;
            [JsonProperty("unlaid fights")] public object[][] unlaid;
            public List<KindCount> counts;
        }

        private sealed class KindCount
        {
            public string[] kinds;
            public int min, max;
        }

        private sealed class Prefab
        {
            public string piece, kind, biome, verdict, fight, roll;
            public int place;
            public bool laid, rotate;
            public int[] origin;
            public object[][] tiles, props;
            public object[][] fights;
            [JsonIgnore] public int[] Cells;
            [JsonIgnore] public int CX0, CY0, CX1, CY1;
            [JsonIgnore] public int[][] TurnCells, TurnBoxes;
            public int Turns { get { return rotate ? 4 : 1; } }
        }

        private static void TurnCell(int dx, int dy, int n, out int x, out int y)
        {
            switch (n & 3)
            {
                case 1: x = -dy - 1; y = dx; break;
                case 2: x = -dx - 1; y = -dy - 1; break;
                case 3: x = dy; y = -dx - 1; break;
                default: x = dx; y = dy; break;
            }
        }

        private static void TurnPoint(double dx, double dy, int n, out double x, out double y)
        {
            switch (n & 3)
            {
                case 1: x = -dy; y = dx; break;
                case 2: x = -dx; y = -dy; break;
                case 3: x = dy; y = -dx; break;
                default: x = dx; y = dy; break;
            }
        }
#pragma warning restore 0649

        internal sealed class LaidPiece
        {
            public string Piece, Kind, Biome, Fight;
            public bool Rolled;
            public int X, Y, FromX, FromY;
            public int Turn;
            public int X0, Y0, X1, Y1;
            public int WX0, WY0, WX1, WY1;
            public List<int[]> Parts;
            public object[][] Carries;
            public bool OffGround;
            public int OnRoad;
            public List<string> Fights = new List<string>();
        }

        private static PrefabTable LoadPrefabs(string mapName)
        {
            lock (gate)
            {
                if (prefabsName == mapName) return prefabs;
                prefabsName = mapName;
                prefabs = null;
                string path = Path.Combine(MapStore.Folder, Path.GetFileNameWithoutExtension(mapName) + ".prefabs.json");
                if (!File.Exists(path))
                {
                    log.WarnFormat("{0} is missing: the Realm's setpieces will not be laid", path);
                    return null;
                }
                var t = JsonConvert.DeserializeObject<PrefabTable>(File.ReadAllText(path), SharedRows.Settings());
                AddBossPieces(t, mapName);
                foreach (Prefab p in t.pieces ?? new List<Prefab>())
                {
                    var cells = (p.tiles ?? new object[0][]).Select(g => new[] { Convert.ToInt32(g[0]), Convert.ToInt32(g[1]) })
                        .Concat((p.props ?? new object[0][]).Select(o => new[] { Convert.ToInt32(o[1]), Convert.ToInt32(o[2]) }))
                        .Distinct(new CellComparer()).ToList();
                    p.Cells = cells.SelectMany(c => c).ToArray();
                    if (cells.Count == 0) continue;
                    p.CX0 = cells.Min(c => c[0]); p.CY0 = cells.Min(c => c[1]);
                    p.CX1 = cells.Max(c => c[0]); p.CY1 = cells.Max(c => c[1]);
                    p.TurnCells = new int[p.Turns][];
                    p.TurnBoxes = new int[p.Turns][];
                    for (int n = 0; n < p.Turns; n++)
                    {
                        var turned = new int[p.Cells.Length];
                        for (int k = 0; k < p.Cells.Length; k += 2) TurnCell(p.Cells[k], p.Cells[k + 1], n, out turned[k], out turned[k + 1]);
                        p.TurnCells[n] = turned;
                        var xs = Enumerable.Range(0, turned.Length / 2).Select(k => turned[2 * k]).ToList();
                        var ys = Enumerable.Range(0, turned.Length / 2).Select(k => turned[2 * k + 1]).ToList();
                        p.TurnBoxes[n] = new[] { xs.Min(), ys.Min(), xs.Max(), ys.Max() };
                    }
                }
                return prefabs = t;
            }
        }

        private sealed class CellComparer : IEqualityComparer<int[]>
        {
            public bool Equals(int[] a, int[] b) { return a[0] == b[0] && a[1] == b[1]; }
            public int GetHashCode(int[] a) { return a[0] * 4099 + a[1]; }
        }

        public static void KeepBareMap(World world, string mapName)
        {
            lock (gate)
            {
                if (bareName == mapName) return;
                Wmap map = world.Map;
                int w = map.Width, h = map.Height, nb = RealmMap.BiomeNames.Length;
                var tileDescs = world.Manager.GameData.Tiles;
                var counts = new Dictionary<int, Dictionary<ushort, int>>();
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        WmapTile tile = map[x, y];
                        int b = RealmMap.BiomeIndex(x, y);
                        if (tile.Terrain == WmapTerrain.None || b < 0) continue;
                        Dictionary<ushort, int> c;
                        if (!counts.TryGetValue(b, out c)) counts[b] = c = new Dictionary<ushort, int>();
                        int n; c.TryGetValue(tile.TileId, out n); c[tile.TileId] = n + 1;
                    }
                var mainOf = new Dictionary<ushort, List<int>>();
                foreach (var kv in counts)
                {
                    ushort main = kv.Value.OrderByDescending(g => g.Value).First().Key;
                    List<int> l;
                    if (!mainOf.TryGetValue(main, out l)) mainOf[main] = l = new List<int>();
                    l.Add(kv.Key);
                }
                var roll = new byte[w * h];
                var roads = new bool[w * h];
                var lists = new Dictionary<int, List<int>>();
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        TileDesc td;
                        roads[x + y * w] = tileDescs.TryGetValue(map[x, y].TileId, out td) && td.ObjectId != null && td.ObjectId.StartsWith("Road");
                    }
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int i = x + y * w;
                        WmapTile tile = map[x, y];
                        int b = RealmMap.BiomeIndex(x, y);
                        if (b < 0 || b >= nb || tile.Terrain == WmapTerrain.None || roads[i] || tile.ObjType != 0 ||
                            tile.Region != TileRegion.None || InBeaconArea(x, y))
                        {
                            roll[i] = NoRoll;
                            continue;
                        }
                        List<int> owners;
                        if (mainOf.TryGetValue(tile.TileId, out owners) && owners.Count == 1) b = owners[0];
                        roll[i] = (byte)b;
                        List<int> l;
                        if (!lists.TryGetValue(b, out l)) lists[b] = l = new List<int>();
                        l.Add(i);
                    }
                rollBiome = roll;
                bareRoad = roads;
                bareWidth = w;
                rollTiles = lists.ToDictionary(kv => kv.Key, kv => kv.Value.ToArray());
                KeepBeaconAreas(world);
                bareName = mapName;
            }
        }

        internal static List<LaidPiece> LaidFor(World world)
        {
            return laidPieces.GetValue(world, _ => new List<LaidPiece>());
        }

        public static void Lay(World world, string mapName)
        {
            PrefabTable t = LoadPrefabs(mapName);
            if (t?.pieces == null || rollBiome == null) return;
            var dat = world.Manager.GameData;
            lock (gate)
                if (floorTypes == null)
                {
                    floorTypes = new HashSet<ushort>();
                    foreach (string g in t.floors ?? new string[0])
                    {
                        ushort type;
                        if (dat.IdToTileType.TryGetValue(g, out type)) floorTypes.Add(type);
                    }
                }
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var taken = Footprints(world);
            var laid = LaidFor(world);
            int seed = Environment.TickCount ^ (world.Id * 7919) ^ Guid.NewGuid().GetHashCode();
            var rand = new Random(seed);
            string[] biomeNames = RealmMap.BiomeNames;
            int tiles = 0, props = 0, moved = 0, stayed = 0;
            var lacking = new Dictionary<string, int>();
            var layable = t.pieces.Where(p => p.laid && p.origin != null && p.Cells != null && p.Cells.Length > 0).ToList();
            foreach (Prefab p in layable.Where(p => p.verdict != "rolled"))
                LayPiece(world, taken, laid, p, p.origin[0], p.origin[1], 0, false, ref tiles, ref props, lacking);

            var keepOut = new object();
            KeepOutHeroes(taken, mapName, keepOut);
            var spotsOut = new object();
            Oryx.KeepSpots(taken, spotsOut);
            CountPick pick = PickCounts(t, rand);
            countPicks.Remove(world);
            countPicks.Add(world, pick);
            List<Prefab> rolled = RolledPieces(t).Where(p => !pick.Resting.Contains(p)).ToList();
            var spots = new Dictionary<Prefab, int[]>();
            var pinned = new List<Prefab>();
            var pinnedOwner = new object();
            var plan = new List<Footprint>();
            for (int round = 0; round < 6; round++)
            {
                plan = new List<Footprint>();
                lock (taken) plan.AddRange(taken);
                spots.Clear();
                foreach (Prefab p in pinned)
                {
                    int x0 = p.origin[0] + p.CX0, y0 = p.origin[1] + p.CY0, x1 = p.origin[0] + p.CX1, y1 = p.origin[1] + p.CY1;
                    if (plan.Any(f => f.Owner != keepOut && f.Owner != pinnedOwner && f.Overlaps(x0, y0, x1, y1)) || NearRoad(x0, y0, x1, y1)) continue;
                    Reserve(plan, p.piece, x0, y0, x1, y1, pinnedOwner);
                    spots[p] = new[] { p.origin[0], p.origin[1], 0 };
                }
                var failed = new List<Prefab>();
                foreach (Prefab p in rolled)
                {
                    if (pinned.Contains(p)) continue;
                    int ox, oy, turn, b = Array.IndexOf(biomeNames, p.roll ?? p.biome);
                    if (b < 0 || !FindPieceSpot(world, plan, p, b, rand, out ox, out oy, out turn)) { failed.Add(p); continue; }
                    int[] tb = p.TurnBoxes[turn];
                    Reserve(plan, p.piece, ox + tb[0], oy + tb[1], ox + tb[2], oy + tb[3], pieceOwner);
                    spots[p] = new[] { ox, oy, turn };
                }
                if (failed.Count == 0) break;
                pinned.AddRange(failed);
            }
            foreach (Prefab p in rolled.Where(p => !spots.ContainsKey(p)))
            {
                int x0 = p.origin[0] + p.CX0, y0 = p.origin[1] + p.CY0, x1 = p.origin[0] + p.CX1, y1 = p.origin[1] + p.CY1;
                if (plan.Any(f => f.Owner != keepOut && f.Owner != pinnedOwner && f.Overlaps(x0, y0, x1, y1)) || NearRoad(x0, y0, x1, y1)) continue;
                Reserve(plan, p.piece, x0, y0, x1, y1, pinnedOwner);
                spots[p] = new[] { p.origin[0], p.origin[1], 0 };
            }
            int missed = 0;
            var unlaid = unlaidPieces.GetValue(world, _ => new List<string>());
            foreach (Prefab p in rolled)
            {
                int[] at;
                if (!spots.TryGetValue(p, out at))
                {
                    log.WarnFormat("Realm prefabs: no spot in {0} for {1} ({2}), and its walk's place is taken or by a road; not laid", p.roll ?? p.biome, p.piece, p.kind);
                    unlaid.Add(string.Format("{0} | {1} | {2} | carries {3}", p.piece, p.kind, p.roll ?? p.biome, p.fights?.Length ?? 0));
                    missed++;
                    continue;
                }
                if (at[0] == p.origin[0] && at[1] == p.origin[1] && at[2] == 0)
                {
                    log.WarnFormat("Realm prefabs: no spot in {0} for {1} ({2}); laid where the walk saw it", p.roll ?? p.biome, p.piece, p.kind);
                    stayed++;
                }
                else moved++;
                LayPiece(world, taken, laid, p, at[0], at[1], at[2], true, ref tiles, ref props, lacking);
            }
            Release(taken, keepOut);
            Release(taken, spotsOut);

            var restrew = new Random(seed ^ 0x5EED);
            int strewn = 0;
            Footprint[] all;
            lock (taken) all = taken.ToArray();
            Func<int, int, bool> blocked = (x, y) => InBeaconArea(x, y) || all.Any(f => f.Overlaps(x, y, x, y));
            foreach (LaidPiece lp in laid.Where(l => l.Rolled && (l.X != l.FromX || l.Y != l.FromY || l.Turn != 0)))
                strewn += RealmMap.StrewBox(world, lp.WX0, lp.WY0, lp.WX1, lp.WY1, restrew, blocked);
            foreach (Prefab p in pick.Resting)
                strewn += RealmMap.StrewBox(world, p.origin[0] + p.CX0, p.origin[1] + p.CY0, p.origin[0] + p.CX1, p.origin[1] + p.CY1, restrew, blocked);
            log.InfoFormat("Realm prefabs: {0} setpieces laid ({1} rolled to new spots, {2} where the walk saw them for want of one, {3} fixed; " +
                "{4} rolled not laid for want of room, {10} resting by the kinds' counts), {5} tiles and {6} props, {7} decorations strewn where they were, seed {8}, in {9} ms",
                laid.Count, moved, stayed, laid.Count - moved - stayed, missed, tiles, props, strewn, seed, watch.ElapsedMilliseconds, pick.Resting.Count);
            LogLacking("Realm prefabs", lacking);
        }

        private static void Lacking(Dictionary<string, int> lacking, string name)
        {
            int n;
            lacking.TryGetValue(name, out n);
            lacking[name] = n + 1;
        }

        private static void LogLacking(string what, Dictionary<string, int> lacking)
        {
            if (lacking.Count == 0) return;
            log.WarnFormat("{0}: {1} cells skipped for {2} grounds and props our data lacks: {3}", what, lacking.Values.Sum(), lacking.Count,
                string.Join(", ", lacking.OrderByDescending(kv => kv.Value).Take(12).Select(kv => kv.Key + " x" + kv.Value)));
        }

        private static IEnumerable<Prefab> RolledPieces(PrefabTable t)
        {
            return t.pieces.Where(p => p.laid && p.origin != null && p.Cells != null && p.Cells.Length > 0 && p.verdict == "rolled")
                .OrderByDescending(p => p.Cells.Length);
        }

        private static CountPick PickCounts(PrefabTable t, Random rand)
        {
            var pick = new CountPick();
            foreach (KindCount c in t.counts ?? new List<KindCount>())
            {
                if (c.kinds == null || c.kinds.Length == 0) continue;
                var members = t.pieces.Where(p => p.laid && p.origin != null && p.Cells != null && p.Cells.Length > 0 && c.kinds.Contains(p.kind)).ToList();
                var rolled = members.Where(p => p.verdict == "rolled").ToList();
                int n = rand.Next(Math.Min(c.min, c.max), Math.Max(c.min, c.max) + 1);
                pick.Picked[c] = n;
                int take = Math.Max(0, Math.Min(rolled.Count, n - (members.Count - rolled.Count)));
                var order = rolled.Select(p => new { p, key = rand.Next() })
                    .OrderByDescending(x => (x.p.fights?.Length ?? 0) > 0).ThenBy(x => x.key).Select(x => x.p).ToList();
                foreach (Prefab p in order.Skip(take)) pick.Resting.Add(p);
            }
            return pick;
        }

        private static bool Free(List<Footprint> taken, int x0, int y0, int x1, int y1)
        {
            lock (taken) return !taken.Any(f => f.Overlaps(x0, y0, x1, y1));
        }

        private static void KeepOutHeroes(List<Footprint> taken, string mapName, object owner)
        {
            HeroTable heroTable = LoadHeroTable(mapName);
            if (heroTable?.places == null) return;
            foreach (HeroPlace hp in heroTable.places)
                foreach (HeroChoice c in hp.roll ?? new List<HeroChoice>())
                {
                    int x0, y0, x1, y1;
                    if (ChoiceSquare(heroTable, c, out x0, out y0, out x1, out y1)) Reserve(taken, hp.place, x0, y0, x1, y1, owner);
                }
        }

        public static string DryRoll(World world)
        {
            PrefabTable t = LoadPrefabs(world.MapName);
            if (t?.pieces == null || rollBiome == null) return "Roll: no library on this map";
            var taken = new List<Footprint>();
            var laid = LaidFor(world);
            foreach (LaidPiece lp in laid.Where(l => !l.Rolled)) Reserve(taken, lp.Piece, lp.X0, lp.Y0, lp.X1, lp.Y1, pieceOwner);
            var keepOut = new object();
            KeepOutHeroes(taken, world.MapName, keepOut);
            Oryx.KeepSpots(taken, keepOut);
            var rand = new Random(Environment.TickCount ^ (world.Id * 7919) ^ Guid.NewGuid().GetHashCode());
            string[] biomeNames = RealmMap.BiomeNames;
            int found = 0, same = 0, total = 0, onBeacon = 0, byRoad = 0;
            CountPick pick = PickCounts(t, rand);
            foreach (Prefab p in RolledPieces(t).Where(p => !pick.Resting.Contains(p)))
            {
                total++;
                int ox, oy, turn, b = Array.IndexOf(biomeNames, p.roll ?? p.biome);
                if (b < 0 || !FindPieceSpot(world, taken, p, b, rand, out ox, out oy, out turn)) continue;
                found++;
                if (laid.Any(l => l.Piece == p.piece && l.X == ox && l.Y == oy && l.Turn == turn)) same++;
                int[] tb = p.TurnBoxes[turn];
                if (TouchesBeacon(ox + tb[0], oy + tb[1], ox + tb[2], oy + tb[3])) onBeacon++;
                if (NearRoad(ox + tb[0], oy + tb[1], ox + tb[2], oy + tb[3])) byRoad++;
                Reserve(taken, p.piece, ox + tb[0], oy + tb[1], ox + tb[2], oy + tb[3], pieceOwner);
            }
            Footprint[] pieces;
            lock (taken) pieces = taken.Where(f => f.Owner != keepOut).ToArray();
            return string.Format("Roll: {0} of {1} rolled pieces found a spot, {2} at this Realm's spot, {3} overlapping pairs, {4} on a beacon area, " +
                "{5} within a tile of a road or beacon area, {6} resting by the kinds' counts", found, total, same, Overlapping(pieces), onBeacon, byRoad, pick.Resting.Count);
        }

        private static bool FindPieceSpot(World world, List<Footprint> taken, Prefab p, int b, Random rand, out int ox, out int oy, out int turn)
        {
            ox = oy = turn = 0;
            int[] pool;
            if (!rollTiles.TryGetValue(b, out pool) || pool.Length == 0) return false;
            int w = world.Map.Width, h = world.Map.Height;
            for (int i = 0; i < RollTries; i++)
            {
                int n = rand.Next(p.Turns);
                int[] cells = p.TurnCells[n], tb = p.TurnBoxes[n];
                int at = pool[rand.Next(pool.Length)];
                int x = at % w - (tb[0] + tb[2]) / 2, y = at / w - (tb[1] + tb[3]) / 2;
                int x0 = x + tb[0], y0 = y + tb[1], x1 = x + tb[2], y1 = y + tb[3];
                if (x0 < 0 || y0 < 0 || x1 >= w || y1 >= h || TouchesBeacon(x0 - RoadMargin, y0 - RoadMargin, x1 + RoadMargin, y1 + RoadMargin)) continue;
                bool free;
                lock (taken) free = !taken.Any(f => f.Overlaps(x0, y0, x1, y1));
                if (!free) continue;
                bool fits = true;
                for (int k = 0; k < cells.Length && fits; k += 2)
                    fits = rollBiome[(x + cells[k]) + (y + cells[k + 1]) * w] == b;
                if (!fits || NearRoad(x0, y0, x1, y1)) continue;
                ox = x;
                oy = y;
                turn = n;
                return true;
            }
            return false;
        }

        private static bool NearRoad(int x0, int y0, int x1, int y1)
        {
            if (TouchesBeacon(x0 - RoadMargin, y0 - RoadMargin, x1 + RoadMargin, y1 + RoadMargin)) return true;
            if (bareRoad == null) return false;
            int w = bareWidth, h = bareRoad.Length / w;
            for (int y = Math.Max(0, y0 - RoadMargin); y <= Math.Min(h - 1, y1 + RoadMargin); y++)
                for (int x = Math.Max(0, x0 - RoadMargin); x <= Math.Min(w - 1, x1 + RoadMargin); x++)
                    if (bareRoad[x + y * w]) return true;
            return false;
        }

        private static int CellsOnRoad(World world, Prefab p, int ox, int oy, int turn)
        {
            int n = 0, w = world.Map.Width;
            int[] cells = p.TurnCells[turn];
            for (int k = 0; k < cells.Length; k += 2)
            {
                int x = ox + cells[k], y = oy + cells[k + 1];
                if (InMap(world, x, y) && (bareRoad[x + y * w] || InBeaconArea(x, y))) n++;
            }
            return n;
        }

        private static void LayPiece(World world, List<Footprint> taken, List<LaidPiece> laid, Prefab p, int ox, int oy, int turn, bool rolled,
            ref int tiles, ref int props, Dictionary<string, int> lacking)
        {
            var dat = world.Manager.GameData;
            int bx0 = int.MaxValue, by0 = int.MaxValue, bx1 = int.MinValue, by1 = int.MinValue;
            Action<int, int> cell = (x, y) => { bx0 = Math.Min(bx0, x); by0 = Math.Min(by0, y); bx1 = Math.Max(bx1, x); by1 = Math.Max(by1, y); };
            var walls = new HashSet<int>();
            foreach (object[] g in p.tiles ?? new object[0][])
            {
                ushort ground;
                int x, y;
                TurnCell(Convert.ToInt32(g[0]), Convert.ToInt32(g[1]), turn, out x, out y);
                x += ox; y += oy;
                if (!InMap(world, x, y) || InBeaconArea(x, y)) continue;
                cell(x, y);
                if (!dat.IdToTileType.TryGetValue((string)g[2], out ground)) { Lacking(lacking, (string)g[2]); continue; }
                WmapTile tile = world.Map[x, y].Clone();
                tile.TileId = ground;
                tile.ObjType = 0;
                if (floorTypes.Contains(ground)) { tile.Terrain = WmapTerrain.None; walls.Add(x << 16 | y); }
                world.Map[x, y] = tile;
                tiles++;
            }
            foreach (object[] o in p.props ?? new object[0][])
            {
                ushort kind;
                int x, y;
                TurnCell(Convert.ToInt32(o[1]), Convert.ToInt32(o[2]), turn, out x, out y);
                x += ox; y += oy;
                if (!InMap(world, x, y) || InBeaconArea(x, y)) continue;
                cell(x, y);
                if (!dat.IdToObjectType.TryGetValue((string)o[0], out kind)) { Lacking(lacking, (string)o[0]); continue; }
                WmapTile tile = world.Map[x, y].Clone();
                tile.ObjType = kind;
                if (tile.ObjId == 0) tile.ObjId = world.GetNextEntityId();
                world.Map[x, y] = tile;
                props++;
                ObjectDesc pd;
                if (dat.ObjectDescs.TryGetValue(kind, out pd) && (pd.FullOccupy || pd.OccupySquare || pd.EnemyOccupySquare || pd.Class == "Wall"))
                    walls.Add(x << 16 | y);
            }
            KeepSpawnsOff(world, walls, bx0, by0, bx1, by1);
            var lp = new LaidPiece
            {
                Piece = p.piece, Kind = p.kind, Biome = p.roll ?? p.biome, Fight = p.fight, Rolled = rolled,
                X = ox, Y = oy, FromX = p.origin[0], FromY = p.origin[1], Turn = turn,
                X0 = bx0, Y0 = by0, X1 = bx1, Y1 = by1,
                WX0 = p.origin[0] + p.CX0, WY0 = p.origin[1] + p.CY0, WX1 = p.origin[0] + p.CX1, WY1 = p.origin[1] + p.CY1,
                Carries = p.fights ?? new object[0][], OffGround = rolled && (ox != p.origin[0] || oy != p.origin[1] || turn != 0) && OffItsGround(world, p, ox, oy, turn),
                OnRoad = rolled ? CellsOnRoad(world, p, ox, oy, turn) : 0,
            };
            if (bx0 > bx1) return;
            laid.Add(lp);
            string name = (rolled && ox == p.origin[0] && oy == p.origin[1] && turn == 0 ? WalkPlace : "Setpiece: ") + p.kind + " " + p.piece;
            if (!TouchesBeacon(bx0, by0, bx1, by1))
            {
                Reserve(taken, name, lp.X0, lp.Y0, lp.X1, lp.Y1, pieceOwner);
                return;
            }
            lp.Parts = OffBeacons(new[] { bx0, by0, bx1, by1 });
            foreach (int[] r in lp.Parts) Reserve(taken, name, r[0], r[1], r[2], r[3], pieceOwner);
        }

        private static List<int[]> OffBeacons(int[] box)
        {
            var parts = new List<int[]> { box };
            foreach (RealmMap.Beacon b in RealmMap.Beacons)
            {
                int ax0, ay0, ax1, ay1;
                BeaconArea(b, out ax0, out ay0, out ax1, out ay1);
                var next = new List<int[]>();
                foreach (int[] r in parts)
                {
                    if (r[0] > ax1 || ax0 > r[2] || r[1] > ay1 || ay0 > r[3]) { next.Add(r); continue; }
                    if (r[1] < ay0) next.Add(new[] { r[0], r[1], r[2], ay0 - 1 });
                    if (r[3] > ay1) next.Add(new[] { r[0], ay1 + 1, r[2], r[3] });
                    int my0 = Math.Max(r[1], ay0), my1 = Math.Min(r[3], ay1);
                    if (r[0] < ax0) next.Add(new[] { r[0], my0, ax0 - 1, my1 });
                    if (r[2] > ax1) next.Add(new[] { ax1 + 1, my0, r[2], my1 });
                }
                parts = next;
            }
            return parts;
        }

        private static LaidPiece PieceOf(World world, Fight f)
        {
            var laid = LaidFor(world);
            string name = (string)f.enemies[0][0];
            double ax = Convert.ToDouble(f.enemies[0][1]), ay = Convert.ToDouble(f.enemies[0][2]);
            return laid.FirstOrDefault(lp => lp.Carries.Any(c => (string)c[0] == f.setpiece && (string)c[1] == name &&
                Math.Abs(Convert.ToDouble(c[2]) - ax) < 0.05 && Math.Abs(Convert.ToDouble(c[3]) - ay) < 0.05));
        }

        private static Fight MovedFight(World world, Fight f)
        {
            if (f.enemies == null || f.enemies.Length == 0) return null;
            LaidPiece lp = PieceOf(world, f);
            if (lp == null) return null;
            Func<object[], object[]> move = e =>
            {
                double x, y;
                TurnPoint(Convert.ToDouble(e[1]) - lp.FromX, Convert.ToDouble(e[2]) - lp.FromY, lp.Turn, out x, out y);
                return new object[] { e[0], x + lp.X, y + lp.Y };
            };
            var moved = new Fight { setpiece = f.setpiece, kind = f.kind, fight = f.fight, enemies = f.enemies.Select(move).ToArray() };
            lp.Fights.Add(f.fight);
            lock (fightPieces) { fightPieces.Remove(moved); fightPieces.Add(moved, lp.Piece); }
            return moved;
        }

        private static readonly ConditionalWeakTable<Fight, string> fightPieces = new ConditionalWeakTable<Fight, string>();

        private static bool OffItsGround(World world, Prefab p, int ox, int oy, int turn)
        {
            int b = Array.IndexOf(RealmMap.BiomeNames, p.roll ?? p.biome), w = world.Map.Width;
            int[] cells = p.TurnCells[turn];
            for (int k = 0; k < cells.Length; k += 2)
            {
                int x = ox + cells[k], y = oy + cells[k + 1];
                if (!InMap(world, x, y) || rollBiome[x + y * w] != b) return true;
            }
            return false;
        }

        public static IEnumerable<string> SetpieceLines(World world)
        {
            var laid = LaidFor(world);
            List<Fight> fights;
            tableFights.TryGetValue(world, out fights);
            var problems = BeaconAreaProblems(world, false);
            string atOpen;
            beaconAtOpen.TryGetValue(world, out atOpen);
            PrefabTable t = LoadPrefabs(world.MapName);
            List<string> unlaid;
            unlaidPieces.TryGetValue(world, out unlaid);
            yield return string.Format("Setpieces: {0} laid, {1} rolled ({2} moved), {3} fixed; {4} fights, {5} of the table's not laid; " +
                "{6} off their biome's ground; {10} rolled cells on a road or beacon area, {11} rolled not laid for want of room; " +
                "beacon areas: {7} of {8} clear now, at open: {9}",
                laid.Count, laid.Count(l => l.Rolled), laid.Count(l => l.Rolled && (l.X != l.FromX || l.Y != l.FromY)), laid.Count(l => !l.Rolled),
                fights?.Count ?? 0, t?.unlaid?.Length ?? 0, laid.Count(l => l.OffGround),
                RealmMap.Beacons.Length - problems.Count, RealmMap.Beacons.Length, atOpen ?? "not checked",
                laid.Sum(l => l.OnRoad), unlaid?.Count ?? 0);
            CountPick pick;
            countPicks.TryGetValue(world, out pick);
            foreach (var g in (t?.pieces ?? new List<Prefab>()).Where(p => p.laid && p.origin != null && p.Cells != null && p.Cells.Length > 0)
                         .GroupBy(p => p.kind).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal))
            {
                KindCount c = t.counts?.FirstOrDefault(k => k.kinds != null && k.kinds.Contains(g.Key));
                string count = "";
                if (c != null)
                {
                    int n;
                    string with = string.Join(", ", c.kinds.Where(k => k != g.Key));
                    count = string.Format("; a Realm lays {0}{1}{2}, this one picked {3}", c.min, c.max != c.min ? " to " + c.max : "",
                        with.Length > 0 ? " with " + with : "", pick != null && pick.Picked.TryGetValue(c, out n) ? n.ToString() : "none");
                }
                yield return string.Format("Kind {0}: {1} laid of {2} in the table ({3}{4})", g.Key, laid.Count(l => l.Kind == g.Key), g.Count(),
                    g.All(p => p.verdict == "rolled") ? "rolled" : g.Any(p => p.verdict == "rolled") ? "rolled and fixed" : "fixed", count);
            }
            foreach (string u in unlaid ?? new List<string>()) yield return "Not laid " + u;
            foreach (Prefab p in (pick?.Resting ?? new HashSet<Prefab>()).OrderBy(p => p.piece, StringComparer.Ordinal))
                yield return string.Format("Resting {0} | {1} | {2} | carries {3}", p.piece, p.kind, p.roll ?? p.biome, p.fights?.Length ?? 0);
            foreach (string p in problems) yield return "Beacon area " + p;
            List<string> atOpenProblems;
            if (beaconProblemsAtOpen.TryGetValue(world, out atOpenProblems))
                foreach (string p in atOpenProblems) yield return "Beacon area at open " + p;
            foreach (LaidPiece lp in laid)
                yield return string.Format("Piece {0} | {1} | {2} | {3} | at {4},{5} | from {6},{7} | box {8} {9} {10} {11}{12}{13}", lp.Piece, lp.Kind,
                    lp.Biome, lp.Rolled ? "rolled" : "fixed", lp.X, lp.Y, lp.FromX, lp.FromY, lp.X0, lp.Y0, lp.X1, lp.Y1,
                    (lp.Parts != null ? " | parts " + string.Join("; ", lp.Parts.Select(r => string.Join(" ", r))) : "") +
                    (lp.Turn != 0 ? " | turned " + lp.Turn * 90 : ""),
                    lp.Fights.Count > 0 ? " | " + string.Join(", ", lp.Fights) : "");
            foreach (Fight f in fights ?? new List<Fight>())
            {
                string on;
                fightPieces.TryGetValue(f, out on);
                yield return string.Format("Fight {0} | {1} | {2} | on {3} | {4}", f.setpiece, f.fight, f.kind, on ?? "nothing",
                    string.Join("; ", f.enemies.Select(e => string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0} {1:0.#} {2:0.#}",
                        e[0], Convert.ToDouble(e[1]), Convert.ToDouble(e[2])))));
            }
        }
    }
}

namespace wServer.realm.commands
{
    internal class SetpiecesCommand : Command
    {
        public SetpiecesCommand() : base("setpieces", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if ((player.Owner as worlds.GameWorld)?.Overseer == null)
            {
                player.SendError("Only in a Realm.");
                return false;
            }
            string a = (args ?? "").Trim();
            if (a == "roll")
            {
                player.SendInfo(worlds.RealmSetpieces.DryRoll(player.Owner));
                return true;
            }
            bool near = a == "near";
            foreach (string line in worlds.RealmSetpieces.SetpieceLines(player.Owner))
            {
                if (near && line.StartsWith("Piece "))
                {
                    var m = System.Text.RegularExpressions.Regex.Match(line, @"\| at (\d+),(\d+) \|");
                    if (m.Success && Math.Abs(int.Parse(m.Groups[1].Value) - player.X) + Math.Abs(int.Parse(m.Groups[2].Value) - player.Y) > 200) continue;
                }
                if (near && line.StartsWith("Fight ")) continue;
                player.SendInfo(line);
            }
            return true;
        }
    }
}
// Last modified by raymond at 2:02 AM EST December 21st, 2026
