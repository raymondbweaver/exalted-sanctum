using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;

namespace wServer.realm.worlds
{
    public static class SpiderDenMapGenerator
    {
        public const int Width = 128, Height = 128;
        public const int Chambers = 8;
        public const string Boss = "Arachna the Spider Queen", Egg = "Spider Egg Sac", Chest = "Spider Webbed Chest";
        public const string Clean = "Spider Dirt Clean", Dirt = "Spider Dirt", WebGround = "Spider Dirt Web", WebDecoration = "Spider Ground Web";
        private const int RoomFloor = 17;

        private const double Rocks = 112 / 3144.0, Remnants = 32 / 3144.0, Foliage = 27 / 3144.0, Webs = 42 / 3144.0, Blood = 6 / 3144.0;
        private const double Eggs = 84 / 3144.0, FreeSpiders = 34 / 3144.0, WebShare = 446 / 3144.0;

        private static readonly double[] SpawnRadii = { 5, 6.5, 6.5 };
        private static readonly double[] MiddleRadii = { 8, 7.5, 6.5, 6.5, 6.5, 7.5, 6.5, 5, 7, 6, 6, 6.5, 9.5, 6.5, 9 };
        private static readonly double[] SeventhRadii = { 9, 9, 8 };
        private static readonly double[] LastRadii = { 8, 8.5, 8 };
        private const double NeckHalf = 2.75;
        private const double Rock = 4.5;

        private static readonly string[] EggStyles = { null, null, null, null, null, null, null, null, "SetAlt1", "SetAlt2", "SetAlt3", "SetAlt4" };
        private static readonly string[] Spiders = { "Black Den Spider", "Black Spotted Den Spider", "Brown Den Spider", "Red Spotted Den Spider" };

        public sealed class Summary
        {
            public int SpawnX, SpawnY, BossX, BossY, Walk, Floor, Eggs, Spiders, Chests;
            public int[][] Chain;
        }

        private sealed class Chamber
        {
            public int X, Y;
            public double Radius;
        }

        public static JmMap Generate(int seed)
        {
            Summary summary;
            return Generate(seed, out summary);
        }

        public static JmMap Generate(int seed, out Summary summary)
        {
#pragma warning disable S2245
            double[] radii = Radii(new Random(seed));
#pragma warning restore S2245
            for (int attempt = 0; attempt < 400; attempt++)
            {
                var random = new Random(unchecked(seed + attempt * 7919));
                JmMap map = TryBuild(random, radii, out summary);
                if (map != null) return map;
            }
            throw new InvalidOperationException("The Spider Den found no layout for seed " + seed + ".");
        }

        private static double[] Radii(Random random)
        {
            var radii = new double[Chambers];
            radii[0] = SpawnRadii[random.Next(SpawnRadii.Length)];
            for (int i = 1; i < Chambers - 2; i++) radii[i] = MiddleRadii[random.Next(MiddleRadii.Length)];
            radii[Chambers - 2] = SeventhRadii[random.Next(SeventhRadii.Length)];
            radii[Chambers - 1] = LastRadii[random.Next(LastRadii.Length)];
            return radii;
        }

        private static JmMap TryBuild(Random random, double[] radii, out Summary summary)
        {
            summary = null;
            int r = SpiderDenPrefabs.Radius;
            int bx = random.Next(r + 2, Width - r - 2), by = random.Next(r + 2, Height - r - 2);
            double a = random.NextDouble() * Math.PI * 2, d = 72 + random.NextDouble() * 7;
            int sx = (int)Math.Round(bx + Math.Cos(a) * d), sy = (int)Math.Round(by + Math.Sin(a) * d);
            if (sx < 10 || sy < 10 || sx >= Width - 10 || sy >= Height - 10) return null;

            List<Chamber> chambers = null;
            for (int tries = 0; chambers == null && tries < 3000; tries++)
                chambers = Chain(random, radii, sx, sy, bx, by);
            if (chambers == null) return null;

            var floor = new bool[Width, Height];
            foreach (Chamber c in chambers)
                Disc(floor, c.X, c.Y, c.Radius);
            for (int i = 1; i < chambers.Count; i++)
                Neck(floor, chambers[i - 1].X, chambers[i - 1].Y, chambers[i].X, chambers[i].Y);
            Chamber last = chambers[chambers.Count - 1];
            double ld = Dist(last.X, last.Y, bx, by);
            int ex = (int)Math.Round(bx + (last.X - bx) / ld * (RoomFloor - 2)), ey = (int)Math.Round(by + (last.Y - by) / ld * (RoomFloor - 2));
            var entry = new bool[Width, Height];
            Neck(entry, last.X, last.Y, ex, ey);

            var ground = new string[Width, Height];
            var objects = new string[Width, Height];
            var room = new bool[Width, Height];
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    int x = bx + dx, y = by + dy;
                    string[] cell = SpiderDenPrefabs.Cell(dx, dy).Split('|');
                    if (cell[0].Length == 0 && cell[1].Length == 0)
                    {
                        if (Math.Sqrt(dx * dx + dy * dy) < RoomFloor) { floor[x, y] = true; ground[x, y] = Clean; room[x, y] = true; }
                        continue;
                    }
                    room[x, y] = true;
                    floor[x, y] = cell[0].Length > 0;
                    ground[x, y] = cell[0].Length > 0 ? cell[0] : null;
                    objects[x, y] = cell[1].Length > 0 ? cell[1] : null;
                }

            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    if (entry[x, y])
                    {
                        floor[x, y] = true;
                        if (ground[x, y] == null) ground[x, y] = Clean;
                        if (objects[x, y] != null && objects[x, y].StartsWith("Spider Wall")) objects[x, y] = null;
                    }

            int walk = Walk(floor, sx, sy, bx, by);
            if (walk < 115 || walk > 150) return null;

            var map = new JmMap(Width, Height);
            summary = new Summary { SpawnX = sx, SpawnY = sy, BossX = bx, BossY = by, Walk = walk };
            summary.Chain = chambers.ConvertAll(c => new[] { c.X, c.Y, (int)c.Radius }).ToArray();
            Paint(map, floor, ground, objects, room, chambers, random, summary);
            return map;
        }

        private static void Paint(JmMap map, bool[,] floor, string[,] ground, string[,] objects, bool[,] room, List<Chamber> chambers,
            Random random, Summary summary)
        {
            double ox = random.NextDouble() * 1000, oy = random.NextDouble() * 1000;
            var cave = new List<int[]>();
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    if (floor[x, y] && !room[x, y])
                    {
                        ground[x, y] = Noise(x / 5.0 + ox, y / 5.0 + oy) > 0 ? Clean : Dirt;
                        cave.Add(new[] { x, y });
                    }
            summary.Floor = cave.Count;

            int webs = (int)Math.Round(cave.Count * WebShare), made = 0;
            for (int tries = 0; made < webs && tries < 2000; tries++)
            {
                int[] t = cave[random.Next(cave.Count)];
                if (!NearRock(floor, t[0], t[1], 1) || ground[t[0], t[1]] == WebGround) continue;
                var grow = new List<int[]> { t };
                int size = 8 + random.Next(13);
                for (int k = 0; k < grow.Count && made < webs && size > 0; k++)
                {
                    int x = grow[k][0], y = grow[k][1];
                    if (ground[x, y] == WebGround) continue;
                    ground[x, y] = WebGround;
                    objects[x, y] = WebDecoration;
                    made++;
                    size--;
                    foreach (int[] n in Shuffle(random, new[] { new[] { x + 1, y }, new[] { x - 1, y }, new[] { x, y + 1 }, new[] { x, y - 1 } }))
                        if (In(n[0], n[1]) && floor[n[0], n[1]] && !room[n[0], n[1]] && random.NextDouble() < 0.75) grow.Add(n);
                }
            }

            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    if (!floor[x, y] && objects[x, y] == null && NearFloor(floor, x, y))
                    {
                        int w = random.Next(576);
                        objects[x, y] = w < 342 ? "Spider Wall" : w < 496 ? "Spider Wall Decor" : "Spider Wall Eyes";
                        ground[x, y] = null;
                    }

            Chamber spawn = chambers[0];
            Func<int, int, bool> free = (x, y) => floor[x, y] && !room[x, y] && objects[x, y] == null
                && Dist(x, y, spawn.X, spawn.Y) > spawn.Radius + 1;
            Scatter(cave, random, Rocks, "Spider Ground Rocks", objects, free);
            Scatter(cave, random, Remnants, "Spider Remnants", objects, free);
            Scatter(cave, random, Foliage, "Spider Foliage", objects, free);
            Scatter(cave, random, Webs, "Spider Web", objects, free);
            Scatter(cave, random, Blood, "Spider Ground Blood", objects, free);

            var names = new string[Width, Height];
            var eggs = new List<int[]>();
            int eggCount = (int)Math.Round(cave.Count * Eggs);
            for (int tries = 0; eggs.Count < eggCount && tries < 5000; tries++)
            {
                int[] t = cave[random.Next(cave.Count)];
                if (!free(t[0], t[1]) || eggs.Exists(e => Dist(e[0], e[1], t[0], t[1]) < 2)) continue;
                eggs.Add(t);
                objects[t[0], t[1]] = Egg;
                string style = EggStyles[random.Next(EggStyles.Length)];
                if (style != null) names[t[0], t[1]] = "style:" + style + ";size:100";
            }
            summary.Eggs = eggs.Count;

            int spiders = (int)Math.Round(cave.Count * FreeSpiders) / 2;
            for (int tries = 0; summary.Spiders < spiders * 2 && tries < 3000; tries++)
            {
                int[] t = cave[random.Next(cave.Count)];
                int px = t[0] + random.Next(-3, 4), py = t[1] + random.Next(-3, 4);
                if (!free(t[0], t[1]) || !In(px, py) || !free(px, py) || (px == t[0] && py == t[1])) continue;
                string kind = Spiders[random.Next(Spiders.Length)];
                objects[t[0], t[1]] = kind;
                objects[px, py] = kind;
                summary.Spiders += 2;
            }

            for (int i = 1; i < chambers.Count; i++)
            {
                if (random.Next(21) >= 5) continue;
                Chamber c = chambers[i];
                int half = (int)c.Radius - 1;
                for (int tries = 0; tries < 30; tries++)
                {
                    int x = c.X + random.Next(-half, half + 1), y = c.Y + random.Next(-half, half + 1);
                    if (!In(x, y) || !free(x, y)) continue;
                    objects[x, y] = Chest;
                    summary.Chests++;
                    break;
                }
            }

            objects[summary.BossX, summary.BossY] = Boss;
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int i = map.Index(x, y);
                    map.Ground[i] = ground[x, y];
                    map.Object[i] = objects[x, y];
                    map.ObjectName[i] = names[x, y];
                }
            int s = map.Index(summary.SpawnX, summary.SpawnY);
            map.Object[s] = "Portal of Cowardice";
            map.ObjectName[s] = null;
            map.Region[s] = "Spawn";
        }

        private static List<Chamber> Chain(Random random, double[] radii, int sx, int sy, int bx, int by)
        {
            var chambers = new List<Chamber> { new Chamber { X = sx, Y = sy, Radius = radii[0] } };
            int axis = random.Next(4);
            double heading = 0;
            for (int i = 1; i < Chambers; i++)
            {
                Chamber prev = chambers[i - 1];
                Chamber c;
                double radius = radii[i];
                if (i < Chambers - 1)
                {
                    if (i > 1 && random.Next(18) < 7) axis = (axis + (random.Next(2) == 0 ? 1 : 3)) % 4;
                    heading = axis * Math.PI / 2 + (random.NextDouble() - 0.5) * 2 * (25 * Math.PI / 180);
                    double step = prev.Radius + radius + 1 + random.NextDouble() * 3;
                    c = new Chamber
                    {
                        X = (int)Math.Round(prev.X + Math.Cos(heading) * step),
                        Y = (int)Math.Round(prev.Y + Math.Sin(heading) * step),
                        Radius = radius
                    };
                    if (Dist(c.X, c.Y, bx, by) - 19 - c.Radius < Rock) return null;
                }
                else
                {
                    double r1 = 19 + radius + 2 + random.NextDouble() * 2, r2 = prev.Radius + radius + 1 + random.NextDouble() * 3;
                    double dx = prev.X - bx, dy = prev.Y - by, d = Math.Sqrt(dx * dx + dy * dy);
                    if (d > r1 + r2 || d < Math.Abs(r1 - r2)) return null;
                    double along = (d * d + r1 * r1 - r2 * r2) / (2 * d), across = Math.Sqrt(Math.Max(0, r1 * r1 - along * along));
                    if (random.Next(2) == 0) across = -across;
                    c = new Chamber
                    {
                        X = (int)Math.Round(bx + (dx * along - dy * across) / d),
                        Y = (int)Math.Round(by + (dy * along + dx * across) / d),
                        Radius = radius
                    };
                    double toRoom = Dist(c.X, c.Y, bx, by) - 19 - c.Radius;
                    if (toRoom < 2 || toRoom > 4.5) return null;
                    double turn = Math.Atan2(c.Y - prev.Y, c.X - prev.X) - heading;
                    while (turn > Math.PI) turn -= 2 * Math.PI;
                    while (turn < -Math.PI) turn += 2 * Math.PI;
                    if (Math.Abs(turn) > Math.PI / 2 + 25 * Math.PI / 180) return null;
                }
                if (c.X - c.Radius < 3 || c.Y - c.Radius < 3 || c.X + c.Radius >= Width - 3 || c.Y + c.Radius >= Height - 3) return null;
                for (int k = 0; k < i - 1; k++)
                    if (Dist(c.X, c.Y, chambers[k].X, chambers[k].Y) < c.Radius + chambers[k].Radius + Rock) return null;
                chambers.Add(c);
            }
            return chambers;
        }

        private static void Neck(bool[,] floor, int x0, int y0, int x1, int y1)
        {
            double lx = x1 - x0, ly = y1 - y0, length = Math.Sqrt(lx * lx + ly * ly);
            if (length == 0) return;
            double ox = x0 + 0.5, oy = y0 + 0.5;
            for (int y = Math.Min(y0, y1) - 4; y <= Math.Max(y0, y1) + 4; y++)
                for (int x = Math.Min(x0, x1) - 4; x <= Math.Max(x0, x1) + 4; x++)
                {
                    if (x < 2 || y < 2 || x >= Width - 2 || y >= Height - 2) continue;
                    double px = x - ox, py = y - oy, t = (px * lx + py * ly) / length;
                    if (t < 0 || t > length) continue;
                    if (Math.Abs(px * ly - py * lx) / length <= NeckHalf) floor[x, y] = true;
                }
        }

        private static void Disc(bool[,] floor, double cx, double cy, double radius)
        {
            for (int y = (int)Math.Floor(cy - radius); y <= (int)Math.Ceiling(cy + radius); y++)
                for (int x = (int)Math.Floor(cx - radius); x <= (int)Math.Ceiling(cx + radius); x++)
                    if (x >= 2 && y >= 2 && x < Width - 2 && y < Height - 2 && Dist(x, y, cx, cy) <= radius)
                        floor[x, y] = true;
        }

        private static void Scatter(List<int[]> cave, Random random, double density, string name, string[,] objects, Func<int, int, bool> free)
        {
            int count = (int)Math.Round(cave.Count * density);
            for (int tries = 0; count > 0 && tries < count * 20; tries++)
            {
                int[] t = cave[random.Next(cave.Count)];
                if (!free(t[0], t[1])) continue;
                objects[t[0], t[1]] = name;
                count--;
            }
        }

        private static int Walk(bool[,] floor, int sx, int sy, int bx, int by)
        {
            var seen = new int[Width, Height];
            var queue = new Queue<int[]>();
            queue.Enqueue(new[] { sx, sy });
            seen[sx, sy] = 1;
            while (queue.Count > 0)
            {
                int[] p = queue.Dequeue();
                if (Dist(p[0], p[1], bx, by) < 18) return seen[p[0], p[1]] - 1;
                foreach (int[] n in new[] { new[] { p[0] + 1, p[1] }, new[] { p[0] - 1, p[1] }, new[] { p[0], p[1] + 1 }, new[] { p[0], p[1] - 1 } })
                    if (In(n[0], n[1]) && floor[n[0], n[1]] && seen[n[0], n[1]] == 0)
                    {
                        seen[n[0], n[1]] = seen[p[0], p[1]] + 1;
                        queue.Enqueue(n);
                    }
            }
            return -1;
        }

        private static bool NearFloor(bool[,] floor, int x, int y)
        {
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    if (In(x + dx, y + dy) && floor[x + dx, y + dy]) return true;
            return false;
        }

        private static bool NearRock(bool[,] floor, int x, int y, int range)
        {
            for (int dy = -range; dy <= range; dy++)
                for (int dx = -range; dx <= range; dx++)
                    if (!In(x + dx, y + dy) || !floor[x + dx, y + dy]) return true;
            return false;
        }

        private static IEnumerable<int[]> Shuffle(Random random, int[][] items)
        {
            for (int i = items.Length - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                int[] t = items[i];
                items[i] = items[j];
                items[j] = t;
            }
            return items;
        }

        private static double Noise(double x, double y)
        {
            int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
            double fx = x - x0, fy = y - y0;
            fx = fx * fx * (3 - 2 * fx);
            fy = fy * fy * (3 - 2 * fy);
            double a = Hash(x0, y0), b = Hash(x0 + 1, y0), c = Hash(x0, y0 + 1), d = Hash(x0 + 1, y0 + 1);
            return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
        }

        private static double Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263);
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xffff) / 32767.5 - 1;
            }
        }

        private static bool In(int x, int y) { return x >= 0 && y >= 0 && x < Width && y < Height; }
        private static double Dist(double x0, double y0, double x1, double y1) { return Math.Sqrt((x0 - x1) * (x0 - x1) + (y0 - y1) * (y0 - y1)); }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
