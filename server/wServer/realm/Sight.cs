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

        private static readonly float[] ringFromX = { 0f, 0.4f, -0.4f, 0f, 0f }, ringFromY = { 0f, 0f, 0f, 0.4f, -0.4f };
        private const int LineR = World.MaxViewRadius, GridR = LineR + 1, LineSide = 2 * GridR + 1;
        private static int[][][] ringLines;
        private static readonly object ringLinesLock = new object();

        public static void Warm() { RingLines(); }

        private static int[][][] RingLines()
        {
            var made = System.Threading.Volatile.Read(ref ringLines);
            if (made != null) return made;
            lock (ringLinesLock)
            {
                if (ringLines != null) return ringLines;
                var circle = CircleOffsets(LineR);
                var all = new int[ringFromX.Length][][];
                var hits = new List<KeyValuePair<double, int>>();
                for (int s = 0; s < ringFromX.Length; s++)
                {
                    all[s] = new int[LineSide * LineSide][];
                    double sx = ringFromX[s], sy = ringFromY[s];
                    foreach (var o in circle)
                    {
                        int tx = o.X, ty = o.Y;
                        hits.Clear();
                        for (int y = Math.Min(0, ty) - 1; y <= Math.Max(0, ty) + 1; y++)
                            for (int x = Math.Min(0, tx) - 1; x <= Math.Max(0, tx) + 1; x++)
                            {
                                if ((x == 0 && y == 0) || (x == tx && y == ty)) continue;
                                double enter;
                                if (SegmentTouches(sx, sy, tx, ty, x, y, out enter)) hits.Add(new KeyValuePair<double, int>(enter, (y + GridR) * LineSide + x + GridR));
                            }
                        hits.Sort((a, b) => a.Key.CompareTo(b.Key));
                        var line = new int[hits.Count];
                        for (int k = 0; k < line.Length; k++) line[k] = hits[k].Value;
                        all[s][(ty + GridR) * LineSide + tx + GridR] = line;
                    }
                }
                System.Threading.Volatile.Write(ref ringLines, all);
                return all;
            }
        }

        private static bool SegmentTouches(double ax, double ay, double bx, double by, int cx, int cy, out double enter)
        {
            double t0 = 0, t1 = 1;
            enter = 0;
            if (!Slab(ax, bx - ax, cx - 0.5, cx + 0.5, ref t0, ref t1)) return false;
            if (!Slab(ay, by - ay, cy - 0.5, cy + 0.5, ref t0, ref t1)) return false;
            enter = t0;
            return true;
        }

        private static bool Slab(double a, double d, double lo, double hi, ref double t0, ref double t1)
        {
            if (Math.Abs(d) < 1e-12) return a >= lo && a <= hi;
            double u = (lo - a) / d, v = (hi - a) / d;
            if (u > v) { double w = u; u = v; v = w; }
            if (u > t0) t0 = u;
            if (v < t1) t1 = v;
            return t0 <= t1;
        }

        public static void SeeRing(Wmap map, int px, int py, int inner, int radius, List<IntPoint> into, HashSet<IntPoint> set,
            HashSet<IntPoint> floor, IDictionary<int, int> blockers, bool innerAll, ref byte[] grid)
        {
            radius = Math.Min(radius, LineR);
            if (radius <= inner) return;
            int box = radius + 1;
            if (grid == null) grid = new byte[LineSide * LineSide];
            for (int dy = -box; dy <= box; dy++) Array.Clear(grid, (dy + GridR) * LineSide + GridR - box, 2 * box + 1);
            if (blockers != null && blockers.Count == 0) blockers = null;
            var circle = CircleOffsets(radius);
            var lines = RingLines();
            int in2 = inner * inner, r2 = radius * radius;
            for (int i = 0; i < circle.Length; i++)
            {
                int ox = circle[i].X, oy = circle[i].Y;
                if (ox * ox + oy * oy <= in2) continue;
                int x = px + ox, y = py + oy;
                if (x < 0 || y < 0 || x >= map.Width || y >= map.Height) continue;
                var tile = map[x, y];
                if (tile.TileId == 0xff && tile.ObjType == 0) continue;
                int at = (oy + GridR) * LineSide + ox + GridR;
                if (Shut(grid, at, map, px, py, blockers) && Shut(grid, at - 1, map, px, py, blockers) && Shut(grid, at + 1, map, px, py, blockers)
                    && Shut(grid, at - LineSide, map, px, py, blockers) && Shut(grid, at + LineSide, map, px, py, blockers)) continue;
                bool seen = false;
                for (int s = 0; s < lines.Length && !seen; s++)
                {
                    var line = lines[s][at];
                    seen = true;
                    for (int k = 0; k < line.Length; k++)
                        if (Shut(grid, line[k], map, px, py, blockers)) { seen = false; break; }
                }
                if (!seen) continue;
                var n = new IntPoint(x, y);
                bool shut = Shut(grid, at, map, px, py, blockers);
                if (!shut) floor.Add(n);
                if (tile.TileId != 0xff && set.Add(n)) into.Add(n);
                if (!shut) AddWalls(map, px, py, x, y, 0, r2, into, set, grid, blockers);
            }
            int edge2 = Math.Max(0, inner - 2) * Math.Max(0, inner - 2);
            foreach (var o in CircleOffsets(inner))
            {
                if (o.X * o.X + o.Y * o.Y <= edge2) continue;
                int x = px + o.X, y = py + o.Y;
                if (x < 0 || y < 0 || x >= map.Width || y >= map.Height || Shut(grid, (o.Y + GridR) * LineSide + o.X + GridR, map, px, py, blockers)) continue;
                if (innerAll || floor.Contains(new IntPoint(x, y))) AddWalls(map, px, py, x, y, in2, r2, into, set, grid, blockers);
            }
        }

        private static void AddWalls(Wmap map, int px, int py, int x, int y, int in2, int r2, List<IntPoint> into, HashSet<IntPoint> set, byte[] grid,
            IDictionary<int, int> blockers)
        {
            for (int wy = y - 1; wy <= y + 1; wy++)
                for (int wx = x - 1; wx <= x + 1; wx++)
                {
                    int ex = wx - px, ey = wy - py, d2 = ex * ex + ey * ey;
                    if (d2 <= in2 || d2 > r2 || wx < 0 || wy < 0 || wx >= map.Width || wy >= map.Height || !Shut(grid, (ey + GridR) * LineSide + ex + GridR, map, px, py, blockers)) continue;
                    var t = map[wx, wy];
                    if (t.TileId == 0xff && t.ObjType == 0) continue;
                    var w = new IntPoint(wx, wy);
                    if (set.Add(w)) into.Add(w);
                }
        }

        private static bool Shut(byte[] grid, int at, Wmap map, int px, int py, IDictionary<int, int> blockers)
        {
            byte s = grid[at];
            if (s == 0)
            {
                int x = px + at % LineSide - GridR, y = py + at / LineSide - GridR;
                bool shut = x < 0 || y < 0 || x >= map.Width || y >= map.Height || !Open(map[x, y]) || blockers != null && blockers.ContainsKey(x << 16 | y);
                grid[at] = s = shut ? (byte)2 : (byte)1;
            }
            return s == 2;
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
// Last modified by raymond at 3:31 PM EST December 19th, 2026
