using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using wServer.realm.entities;
using db;

namespace wServer.realm
{
    public sealed class MoveBlockers
    {
        private readonly object sync = new object();
        private readonly Dictionary<long, int> occupied = new Dictionary<long, int>(), full = new Dictionary<long, int>();
        private readonly Dictionary<long, int> enemyOccupied = new Dictionary<long, int>();
        private readonly Dictionary<long, int>[] shots = { new Dictionary<long, int>(), new Dictionary<long, int>(), new Dictionary<long, int>(), new Dictionary<long, int>() };
        private readonly Dictionary<int, long> keyOf = new Dictionary<int, long>();

        private static long Key(int x, int y) { return ((long)x << 32) | (uint)y; }

        [System.Flags] private enum Kind { None = 0, Player = 1, Full = 2, Enemy = 4, Shot = 8 }

        private static Kind Blocks(Entity e)
        {
            var d = e.ObjectDesc;
            if (d == null || !d.Static) return Kind.None;
            var k = Kind.None;
            if (d.OccupySquare || d.FullOccupy) k |= Kind.Player;
            if (d.FullOccupy) k |= Kind.Full;
            if (Passability.Occupies(d.OccupySquare, d.EnemyOccupySquare, d.FullOccupy, d.Class, d.Enemy && d.MaxHP > 0, true)) k |= Kind.Enemy;
            k |= (Kind)(d.ShotStopMask << 3);
            return k;
        }

        private static void Count(Dictionary<long, int> map, long key, int by)
        {
            int n;
            map.TryGetValue(key, out n);
            n += by;
            if (n > 0) map[key] = n; else map.Remove(key);
        }

        private void CountAll(Kind k, long key, int by)
        {
            if ((k & Kind.Player) != 0) Count(occupied, key, by);
            if ((k & Kind.Full) != 0) Count(full, key, by);
            if ((k & Kind.Enemy) != 0) Count(enemyOccupied, key, by);
            for (int i = 0; i < 4; i++)
                if (((int)k & ((int)Kind.Shot << i)) != 0) Count(shots[i], key, by);
        }

        public void Add(Entity e)
        {
            var k = Blocks(e);
            if (k == Kind.None) return;
            long key = Key((int)System.Math.Floor(e.X), (int)System.Math.Floor(e.Y));
            lock (sync)
            {
                if (keyOf.ContainsKey(e.Id)) return;
                keyOf[e.Id] = key;
                CountAll(k, key, 1);
            }
        }

        public void Remove(Entity e)
        {
            var k = Blocks(e);
            if (k == Kind.None) return;
            lock (sync)
            {
                long key;
                if (!keyOf.TryGetValue(e.Id, out key)) return;
                keyOf.Remove(e.Id);
                CountAll(k, key, -1);
            }
        }

        public void Clear()
        {
            lock (sync) { occupied.Clear(); full.Clear(); enemyOccupied.Clear(); foreach (var s in shots) s.Clear(); keyOf.Clear(); }
        }

        public bool Occupied(int x, int y) { lock (sync) return occupied.ContainsKey(Key(x, y)); }
        public List<int> On(int x, int y)
        {
            long key = Key(x, y);
            var ids = new List<int>();
            lock (sync) foreach (var kv in keyOf) if (kv.Value == key) ids.Add(kv.Key);
            return ids;
        }
        public bool Full(int x, int y) { lock (sync) return full.ContainsKey(Key(x, y)); }
        public bool EnemyOccupied(int x, int y) { lock (sync) return enemyOccupied.Count != 0 && enemyOccupied.ContainsKey(Key(x, y)); }
        public bool StopsShot(int x, int y, bool playersShot, bool passesCover)
        {
            var s = shots[ShotCoverIndex(playersShot, passesCover)];
            lock (sync) return s.Count != 0 && s.ContainsKey(Key(x, y));
        }

        private static int ShotCoverIndex(bool playersShot, bool passesCover) { return (playersShot ? 1 : 0) | (passesCover ? 2 : 0); }
    }

    public sealed class WorldMoveMap : MoveCheck.IMap
    {
        private readonly World world;
        public WorldMoveMap(World world) { this.world = world; }

        private TileDesc Ground(int x, int y)
        {
            var map = world.Map;
            if (map == null || x < 0 || y < 0 || x >= map.Width || y >= map.Height) return null;
            var tile = map[x, y];
            if (tile.TileId == 0xff) return null;
            TileDesc desc;
            return world.Manager.GameData.Tiles.TryGetValue(tile.TileId, out desc) ? desc : null;
        }

        private ObjectDesc TileObject(int x, int y)
        {
            var map = world.Map;
            if (map == null || x < 0 || y < 0 || x >= map.Width || y >= map.Height) return null;
            var tile = map[x, y];
            if (tile.ObjType == 0) return null;
            ObjectDesc desc;
            return world.Manager.GameData.ObjectDescs.TryGetValue(tile.ObjType, out desc) && desc.Static ? desc : null;
        }

        public bool Walkable(int x, int y)
        {
            var g = Ground(x, y);
            if (g == null || g.NoWalk || world.Blockers.Occupied(x, y)) return false;
            var o = TileObject(x, y);
            return o == null || !(o.OccupySquare || o.FullOccupy);
        }

        public bool FullOccupy(int x, int y)
        {
            if (Ground(x, y) == null || world.Blockers.Full(x, y)) return true;
            var o = TileObject(x, y);
            return o != null && o.FullOccupy;
        }

        private TileDesc GroundBefore(int x, int y)
        {
            var map = world.Map;
            ushort id;
            if (map == null || x < 0 || y < 0 || x >= map.Width || y >= map.Height || !map.GroundBefore(x, y, out id)) return null;
            TileDesc desc;
            return world.Manager.GameData.Tiles.TryGetValue(id, out desc) ? desc : null;
        }

        public float GroundSpeed(int x, int y)
        {
            var g = Ground(x, y);
            float speed = g == null ? 1f : g.Speed;
            var was = GroundBefore(x, y);
            return was == null ? speed : System.Math.Max(speed, was.Speed);
        }

        public float PushPerMs(int x, int y) { return System.Math.Max(Push(Ground(x, y)), Push(GroundBefore(x, y))); }

        private static float Push(TileDesc g)
        {
            return g == null || !g.Push ? 0f : (float)System.Math.Sqrt(g.PushX * g.PushX + g.PushY * g.PushY) / 1000f;
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
