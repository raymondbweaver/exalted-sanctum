using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm.entities;
using wServer.realm.terrain;
using wServer.realm.worlds;
using db;

namespace wServer.realm
{
    internal partial class Oryx
    {
        public static double GetUniform(Random rand)
        {
            var u = (uint) (rand.NextDouble()*uint.MaxValue);
            return (u + 1.0)*2.328306435454494e-10;
        }

        public static double GetNormal(Random rand)
        {
            double u1 = GetUniform(rand);
            double u2 = GetUniform(rand);
            double r = Math.Sqrt(-2.0*Math.Log(u1));
            double theta = 2.0*Math.PI*u2;
            return r*Math.Sin(theta);
        }

        public static double GetNormal(Random rand, double mean, double standardDeviation)
        {
            return mean + standardDeviation*GetNormal(rand);
        }

        private ushort GetRandomObjType(Tuple<string, double>[] dat)
        {
            double total = 0;
            foreach (var k in dat) total += k.Item2;
            double p = rand.NextDouble()*total;
            double n = 0;
            ushort objType = 0;
            foreach (var k in dat)
            {
                n += k.Item2;
                if (n > p)
                {
                    objType = world.Manager.GameData.IdToObjectType[k.Item1];
                    break;
                }
            }
            return objType;
        }

        private readonly Dictionary<WmapTerrain, List<IntPoint>> spawnPoints = new Dictionary<WmapTerrain, List<IntPoint>>();
        private readonly Dictionary<WmapTerrain, float> spawnSpacing = new Dictionary<WmapTerrain, float>();

        private static bool NearBeacon(int x, int y)
        {
            return worlds.RealmSetpieces.InBeaconArea(x, y);
        }

        private const int PackSpread = 8;

        private bool InSight(int x, int y)
        {
            int r = world.SightRadius + PackSpread;
            foreach (Entity p in world.PlayersCollision.HitTest(x, y, r))
                if ((p.X - x) * (p.X - x) + (p.Y - y) * (p.Y - y) < r * r) return true;
            return false;
        }

        private const int SpawnAttempts = 2000;

        private bool PickSpawnPoint(WmapTerrain terrain, int w, int h, out IntPoint pt)
        {
            List<IntPoint> used;
            if (!spawnPoints.TryGetValue(terrain, out used)) spawnPoints[terrain] = used = new List<IntPoint>();
            float spacing;
            if (!spawnSpacing.TryGetValue(terrain, out spacing)) spacing = 8f;
            float sq = spacing*spacing;
            pt = new IntPoint();
            for (int attempt = 0; ; attempt++)
            {
                if (attempt >= SpawnAttempts) return false;
                pt.X = rand.Next(0, w);
                pt.Y = rand.Next(0, h);
                if (world.Map[pt.X, pt.Y].Terrain != terrain || !world.IsPassable(pt.X, pt.Y) || InSight(pt.X, pt.Y) || NearBeacon(pt.X, pt.Y) ||
                    RealmSetpieces.NoSpawn(world, pt.X, pt.Y))
                    continue;
                bool crowded = false;
                if (attempt < 400)
                    foreach (var u in used)
                    {
                        int dx = u.X - pt.X, dy = u.Y - pt.Y;
                        if (dx*dx + dy*dy < sq) { crowded = true; break; }
                    }
                if (crowded) continue;
                break;
            }
            used.Add(pt);
            if (used.Count > 4000) used.RemoveAt(rand.Next(0, used.Count));
            return true;
        }
        private int Spawn(ObjectDesc desc, WmapTerrain terrain, int w, int h, bool single = false)
        {
            Entity entity;
            int ret = 0;
            IntPoint pt;
            if (desc.Spawn != null && !single)
            {
                var num = (int) GetNormal(rand, desc.Spawn.Mean, desc.Spawn.StdDev);
                if (num > desc.Spawn.Max) num = desc.Spawn.Max;
                else if (num < desc.Spawn.Min) num = desc.Spawn.Min;

                if (!PickSpawnPoint(terrain, w, h, out pt)) return 0;

                for (int k = 0; k < num; k++)
                {
                    entity = Entity.Resolve(world.Manager, desc.ObjectType);
                    float gx = pt.X, gy = pt.Y;
                    for (int tries = 0; tries < 8; tries++)
                    {
                        float tx = pt.X + (float) (rand.NextDouble()*2 - 1)*7, ty = pt.Y + (float) (rand.NextDouble()*2 - 1)*7;
                        if (tx >= 0 && ty >= 0 && tx < w && ty < h && world.IsPassable((int) tx, (int) ty)
                            && world.Map[(int) tx, (int) ty].Terrain == terrain && !NearBeacon((int) tx, (int) ty)
                            && !RealmSetpieces.NoSpawn(world, (int) tx, (int) ty)) { gx = tx; gy = ty; break; }
                    }
                    entity.Move(gx, gy);
                    (entity as Enemy).Terrain = terrain;
                    world.EnterWorld(entity);
                    placedIds.Add(entity.Id);
                    born?.Add(entity.Id);
                    if (RealmSetpieces.HeroNoSpawnCount(world) > 0) lateIds.Add(entity.Id);
                    ret++;
                }
            }
            else
            {
                if (!PickSpawnPoint(terrain, w, h, out pt)) return 0;

                entity = Entity.Resolve(world.Manager, desc.ObjectType);
                entity.Move(pt.X, pt.Y);
                (entity as Enemy).Terrain = terrain;
                world.EnterWorld(entity);
                placedIds.Add(entity.Id);
                born?.Add(entity.Id);
                    if (RealmSetpieces.HeroNoSpawnCount(world) > 0) lateIds.Add(entity.Id);
                ret++;
            }
            return ret;
        }

        public const int RefillMs = 90000;
        private int refillNext;

        public void Refill(WmapTerrain terrain)
        {
            Dictionary<ushort, int> dead;
            if (!died.TryGetValue(terrain, out dead) || dead.Count == 0) return;
            died[terrain] = new Dictionary<ushort, int>();
            var alive = new Dictionary<ushort, int>();
            foreach (var kv in world.Enemies)
                if (kv.Value.Terrain == terrain)
                {
                    int n;
                    alive.TryGetValue(kv.Value.ObjectType, out n);
                    alive[kv.Value.ObjectType] = n + 1;
                }
            int made = 0;
            bool full = false;
            var later = died[terrain];
            foreach (var kv in loadCounts)
            {
                int owed;
                if (kv.Key.Item1 != terrain || !dead.TryGetValue(kv.Key.Item2, out owed)) continue;
                ObjectDesc desc = world.Manager.GameData.ObjectDescs[kv.Key.Item2];
                if (desc.PerRealmMax != null) continue;
                if (desc.Hero && Score >= ScoreGoal) continue;
                int kindMade = 0;
                if (!full)
                {
                    int have;
                    alive.TryGetValue(desc.ObjectType, out have);
                    int want = Math.Min(kv.Value, have + owed);
                    while (have < want)
                    {
                        ObjectDesc alien = StandIn(terrain);
                        int n = alien != null ? SpawnStandIns(alien, desc, terrain, want - have)
                            : Spawn(desc, terrain, world.Map.Width, world.Map.Height, desc.Spawn == null || want - have < desc.Spawn.Max);
                        if (n == 0) { full = true; break; }
                        have += n;
                        kindMade += n;
                    }
                    made += kindMade;
                    if (!full) continue;
                }
                int prev;
                later.TryGetValue(kv.Key.Item2, out prev);
                if (owed - kindMade > 0) later[kv.Key.Item2] = prev + owed - kindMade;
            }
            if (made > 0) Refilled.Add(Tuple.Create(Environment.TickCount64, terrain, made));
            if (Refilled.Count > 200) Refilled.RemoveAt(0);
        }

        private readonly Dictionary<WmapTerrain, Dictionary<ushort, int>> died = new Dictionary<WmapTerrain, Dictionary<ushort, int>>();

        private void Died(Enemy enemy)
        {
            if (RealmMap.Configured == null || enemy.ObjectDesc == null || enemy.Terrain == WmapTerrain.None) return;
            if (!loadCounts.ContainsKey(Tuple.Create(enemy.Terrain, enemy.ObjectType))) return;
            Owe(enemy.Terrain, enemy.ObjectType);
        }

        private void Owe(WmapTerrain terrain, ushort kind)
        {
            Dictionary<ushort, int> dead;
            if (!died.TryGetValue(terrain, out dead)) died[terrain] = dead = new Dictionary<ushort, int>();
            int n;
            dead.TryGetValue(kind, out n);
            dead[kind] = n + 1;
        }

        public int Owed(WmapTerrain terrain)
        {
            Dictionary<ushort, int> dead;
            return died.TryGetValue(terrain, out dead) ? dead.Values.Sum() : 0;
        }

        public readonly List<Tuple<long, WmapTerrain, int>> Refilled = new List<Tuple<long, WmapTerrain, int>>();

        public int RefillPassMs { get { return table.Count == 0 ? RefillMs : RefillMs / table.Count; } }

        public int PassesUntil(WmapTerrain terrain)
        {
            var keys = table.Keys.ToList();
            int i = keys.IndexOf(terrain);
            return i < 0 ? -1 : ((i - refillNext) % keys.Count + keys.Count) % keys.Count;
        }

        public List<Tuple<string, int, int>> KindsIn(WmapTerrain terrain)
        {
            var alive = new Dictionary<ushort, int>();
            foreach (var kv in world.Enemies)
                if (kv.Value.Terrain == terrain) { int n; alive.TryGetValue(kv.Value.ObjectType, out n); alive[kv.Value.ObjectType] = n + 1; }
            var list = new List<Tuple<string, int, int>>();
            foreach (var kv in loadCounts)
                if (kv.Key.Item1 == terrain)
                {
                    int n;
                    alive.TryGetValue(kv.Key.Item2, out n);
                    list.Add(Tuple.Create(world.Manager.GameData.ObjectDescs[kv.Key.Item2].ObjectId, n, kv.Value));
                }
            return list;
        }

        private readonly Dictionary<Tuple<WmapTerrain, ushort>, int> loadCounts = new Dictionary<Tuple<WmapTerrain, ushort>, int>();

        private int PlacedOf(ushort objType)
        {
            int n = 0;
            foreach (var kv in loadCounts)
                if (kv.Key.Item2 == objType) n += kv.Value;
            return n;
        }

        private bool PerRealmFull(ushort objType)
        {
            int? max = world.Manager.GameData.ObjectDescs[objType].PerRealmMax;
            return max != null && PlacedOf(objType) >= max.Value;
        }

        public List<string> Densities(bool verbose = false)
        {
            placedIds.RemoveWhere(id => !world.Enemies.ContainsKey(id));
            var placed = new int[40];
            var made = new int[40];
            var kinds = new Dictionary<WmapTerrain, Dictionary<string, int>>();
            foreach (var kv in world.Enemies)
            {
                Enemy e = kv.Value;
                if (e.Terrain == WmapTerrain.None) continue;
                int idx = (int) e.Terrain - 1;
                if (placedIds.Contains(e.Id)) { placed[idx]++; continue; }
                made[idx]++;
                Dictionary<string, int> k;
                if (!kinds.TryGetValue(e.Terrain, out k)) kinds[e.Terrain] = k = new Dictionary<string, int>();
                string name = e.ObjectDesc?.ObjectId ?? "?";
                int n;
                k.TryGetValue(name, out n);
                k[name] = n + 1;
            }
            var lines = new List<string>();
            foreach (var i in table)
            {
                int idx = (int) i.Key - 1;
                lines.Add(string.Format("{0}: {1} enemies on {2} tiles, {3} tiles an enemy (target {4}), {5} more made by them", i.Key, placed[idx],
                    terrainTiles[idx], placed[idx] > 0 ? terrainTiles[idx] / placed[idx] : 0, i.Value.Item1, made[idx]));
                if (!verbose) continue;
                Dictionary<string, int> k;
                lines.Add(string.Format("  {0} made: {1}", i.Key, kinds.TryGetValue(i.Key, out k)
                    ? string.Join(", ", k.OrderByDescending(x => x.Value).Select(x => x.Key + " " + x.Value)) : "none"));
            }
            return lines;
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
