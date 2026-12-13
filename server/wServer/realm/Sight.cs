using System;
using System.Collections.Generic;
using wServer.realm.entities;
using wServer.realm.terrain;

namespace wServer.realm
{
    internal static class Sight
    {
        private static readonly Dictionary<int, IntPoint[]> circleOffsets = new Dictionary<int, IntPoint[]>();

        public static void FillSightCircle(Player player, int radius, List<IntPoint> into)
        {
            IntPoint[] offsets;
            lock (circleOffsets)
            {
                if (!circleOffsets.TryGetValue(radius, out offsets))
                {
                    var list = new List<IntPoint>();
                    for (int y = -radius; y <= radius; y++)
                        for (int x = -radius; x <= radius; x++)
                            if (x * x + y * y <= radius * radius)
                                list.Add(new IntPoint(x, y));
                    circleOffsets[radius] = offsets = list.ToArray();
                }
            }
            into.Clear();
            int px = (int)player.X, py = (int)player.Y;
            for (int i = 0; i < offsets.Length; i++)
                into.Add(new IntPoint(offsets[i].X + px, offsets[i].Y + py));
        }

        private static readonly Dictionary<int, IntPoint[]> enteredOffsets = new Dictionary<int, IntPoint[]>();

        public static void FillSightCircleEntered(Player player, int radius, int fromX, int fromY, List<IntPoint> into)
        {
            int px = (int)player.X, py = (int)player.Y, dx = px - fromX, dy = py - fromY;
            into.Clear();
            IntPoint[] offsets;
            if (dx >= -1 && dx <= 1 && dy >= -1 && dy <= 1)
            {
                int key = radius * 9 + (dy + 1) * 3 + (dx + 1);
                lock (enteredOffsets)
                {
                    if (!enteredOffsets.TryGetValue(key, out offsets))
                    {
                        var list = new List<IntPoint>();
                        foreach (var o in CircleOffsets(radius))
                            if ((o.X + dx) * (o.X + dx) + (o.Y + dy) * (o.Y + dy) > radius * radius) list.Add(o);
                        enteredOffsets[key] = offsets = list.ToArray();
                    }
                }
                for (int i = 0; i < offsets.Length; i++)
                    into.Add(new IntPoint(offsets[i].X + px, offsets[i].Y + py));
                return;
            }
            offsets = CircleOffsets(radius);
            for (int i = 0; i < offsets.Length; i++)
            {
                int ox = offsets[i].X + dx, oy = offsets[i].Y + dy;
                if (ox * ox + oy * oy > radius * radius) into.Add(new IntPoint(offsets[i].X + px, offsets[i].Y + py));
            }
        }

        private static IntPoint[] CircleOffsets(int radius)
        {
            IntPoint[] offsets;
            lock (circleOffsets)
            {
                if (!circleOffsets.TryGetValue(radius, out offsets))
                {
                    var list = new List<IntPoint>();
                    for (int y = -radius; y <= radius; y++)
                        for (int x = -radius; x <= radius; x++)
                            if (x * x + y * y <= radius * radius)
                                list.Add(new IntPoint(x, y));
                    circleOffsets[radius] = offsets = list.ToArray();
                }
            }
            return offsets;
        }

        public static List<IntPoint> GetSightCircle(Player player, int radius)
        {
            List<IntPoint> pts = new List<IntPoint>();
            for (int y = -radius; y <= radius; y++)
                for (int x = -radius; x <= radius; x++)
                {
                    if (x * x + y * y <= radius * radius)
                        pts.Add(new IntPoint(x + (int)player.X, y + (int)player.Y));
                }
            return pts;
        }

        public static void FillFloor(Wmap map, int px, int py, int radius, List<IntPoint> into, HashSet<IntPoint> set,
            HashSet<IntPoint> floor, Queue<IntPoint> queue, IDictionary<int, int> blockers = null)
        {
            into.Clear();
            set.Clear();
            floor.Clear();
            queue.Clear();
            int r2 = radius * radius;
            var start = new IntPoint(px, py);
            if (px >= 0 && py >= 0 && px < map.Width && py < map.Height)
            {
                floor.Add(start);
                queue.Enqueue(start);
            }
            while (queue.Count > 0)
            {
                var q = queue.Dequeue();
                for (int i = 0; i < 4; i++)
                {
                    int x = q.X + (i == 0 ? 1 : i == 1 ? -1 : 0), y = q.Y + (i == 2 ? 1 : i == 3 ? -1 : 0);
                    int dx = x - px, dy = y - py;
                    if (dx * dx + dy * dy > r2 || x < 0 || y < 0 || x >= map.Width || y >= map.Height) continue;
                    var n = new IntPoint(x, y);
                    if (floor.Contains(n) || !Open(map[x, y]) || blockers != null && blockers.ContainsKey(x << 16 | y)) continue;
                    floor.Add(n);
                    queue.Enqueue(n);
                }
            }
            foreach (var q in floor)
                for (int y = q.Y - 1; y <= q.Y + 1; y++)
                    for (int x = q.X - 1; x <= q.X + 1; x++)
                    {
                        if (x < 0 || y < 0 || x >= map.Width || y >= map.Height || (x - px) * (x - px) + (y - py) * (y - py) > r2) continue;
                        var n = new IntPoint(x, y);
                        if (set.Add(n)) into.Add(n);
                    }
        }

        private static readonly Dictionary<int, IntPoint[][]> lineOffsets = new Dictionary<int, IntPoint[][]>();

        private static IntPoint[][] LineOffsets(int radius)
        {
            lock (lineOffsets)
            {
                IntPoint[][] lines;
                if (lineOffsets.TryGetValue(radius, out lines)) return lines;
                var circle = CircleOffsets(radius);
                lines = new IntPoint[circle.Length][];
                var list = new List<IntPoint>();
                for (int i = 0; i < circle.Length; i++)
                {
                    int tx = circle[i].X, ty = circle[i].Y;
                    double len2 = (double)tx * tx + (double)ty * ty;
                    list.Clear();
                    for (int y = Math.Min(0, ty) - 1; y <= Math.Max(0, ty) + 1; y++)
                        for (int x = Math.Min(0, tx) - 1; x <= Math.Max(0, tx) + 1; x++)
                        {
                            if ((x == 0 && y == 0) || (x == tx && y == ty) || len2 <= 0) continue;
                            double t = Math.Max(0, Math.Min(1, (x * tx + y * ty) / len2)), ex = x - t * tx, ey = y - t * ty;
                            if (ex * ex + ey * ey < 0.25) list.Add(new IntPoint(x, y));
                        }
                    lines[i] = list.ToArray();
                }
                lineOffsets[radius] = lines;
                return lines;
            }
        }

        public static void SeeLines(Wmap map, int px, int py, int radius, List<IntPoint> into, HashSet<IntPoint> set,
            HashSet<IntPoint> floor, IDictionary<int, int> blockers = null)
        {
            into.Clear();
            set.Clear();
            floor.Clear();
            var circle = CircleOffsets(radius);
            var lines = LineOffsets(radius);
            for (int i = 0; i < circle.Length; i++)
            {
                int x = px + circle[i].X, y = py + circle[i].Y;
                if (x < 0 || y < 0 || x >= map.Width || y >= map.Height) continue;
                bool hidden = false;
                foreach (var o in lines[i])
                    if (Blocks(map, px + o.X, py + o.Y, blockers)) { hidden = true; break; }
                if (hidden) continue;
                var n = new IntPoint(x, y);
                if (!Blocks(map, x, y, blockers) || (x == px && y == py)) floor.Add(n);
                if (map[x, y].TileId != 0xff && set.Add(n)) into.Add(n);
            }
            int r2 = radius * radius;
            foreach (var q in floor)
                for (int y = q.Y - 1; y <= q.Y + 1; y++)
                    for (int x = q.X - 1; x <= q.X + 1; x++)
                    {
                        if (x < 0 || y < 0 || x >= map.Width || y >= map.Height || (x - px) * (x - px) + (y - py) * (y - py) > r2) continue;
                        var n = new IntPoint(x, y);
                        if (Blocks(map, x, y, blockers) && set.Add(n)) into.Add(n);
                    }
        }

        private static bool Blocks(Wmap map, int x, int y, IDictionary<int, int> blockers)
        {
            if (x < 0 || y < 0 || x >= map.Width || y >= map.Height) return false;
            var tile = map[x, y];
            if (tile.ObjType != 0 && tile.ObjectDesc != null && tile.ObjectDesc.BlocksSight) return true;
            return blockers != null && blockers.ContainsKey(x << 16 | y);
        }

        private static bool Open(WmapTile tile)
        {
            if (tile.TileId == 0xff) return false;
            return tile.ObjType == 0 || tile.ObjectDesc == null || !tile.ObjectDesc.BlocksSight;
        }
    }
}
// Last modified by raymond at 5:17 PM EST December 12th, 2026
