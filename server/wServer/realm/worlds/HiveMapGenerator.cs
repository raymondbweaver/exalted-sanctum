using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;

namespace wServer.realm.worlds
{
    public static class HiveMapGenerator
    {
        public const int Width = 128, Height = 128;
        public const int Margin = 3;
        public const int Rooms = 17;
        public const string Floor = "TH Floor", Honey = "TH Honey", Wall = "TH Wall", Boss = "TH Queen Bee", Spawn = "Portal of Cowardice";
        private static readonly double[] HallWidths = HivePrefabs.HallWidths, HallLengths = HivePrefabs.HallLengths;
        private static readonly double[] HoneyByEdge = HivePrefabs.HoneyByEdge;

        public sealed class Summary
        {
            public int Rooms, Halls, Enemies;
            public int SpawnX, SpawnY, BossX, BossY;
            public readonly List<string> Names = new List<string>();
        }

        private sealed class Room
        {
            public HivePrefabs.Prefab Prefab;
            public int X, Y, Turn;
            public Room Parent;
            public int Depth, Links;
            public int W { get { return (Turn & 4) != 0 ? Prefab.Height : Prefab.Width; } }
            public int H { get { return (Turn & 4) != 0 ? Prefab.Width : Prefab.Height; } }
            public double CX { get { return X + W / 2.0; } }
            public double CY { get { return Y + H / 2.0; } }

            private void ToPrefab(double mx, double my, out double px, out double py)
            {
                double u = mx, v = my;
                if ((Turn & 4) != 0) { double t = u; u = v; v = t; }
                if ((Turn & 1) != 0) u = Prefab.Width - u;
                if ((Turn & 2) != 0) v = Prefab.Height - v;
                px = u; py = v;
            }

            public bool Open(int x, int y)
            {
                int mx = x - X, my = y - Y;
                if (mx < 0 || my < 0 || mx >= W || my >= H) return false;
                double px, py;
                ToPrefab(mx + 0.5, my + 0.5, out px, out py);
                return Prefab.Open((int)Math.Floor(px), (int)Math.Floor(py));
            }

            public void Place(HivePrefabs.Thing t, out double x, out double y)
            {
                double u = t.X + 0.5, v = t.Y + 0.5;
                if ((Turn & 1) != 0) u = Prefab.Width - u;
                if ((Turn & 2) != 0) v = Prefab.Height - v;
                if ((Turn & 4) != 0) { double s = u; u = v; v = s; }
                x = X + u; y = Y + v;
            }
        }

        public static JmMap Generate(int seed)
        {
            Summary summary;
            return Generate(seed, out summary);
        }

        public static JmMap Generate(int seed, out Summary summary)
        {
            for (int attempt = 0; attempt < 400; attempt++)
            {
                var random = new Random(unchecked(seed + attempt * 7919));
                List<Room> rooms;
                List<Room[]> halls;
                if (BuildLayout(random, out rooms, out halls)) return Paint(random, rooms, halls, out summary);
            }
            throw new InvalidOperationException("The Hive found no layout for seed " + seed + ".");
        }

        private static T Pick<T>(Random random, IList<T> list) { return list[random.Next(list.Count)]; }

        private static bool BuildLayout(Random random, out List<Room> rooms, out List<Room[]> halls)
        {
            rooms = new List<Room>();
            halls = new List<Room[]>();
            var spawns = new List<HivePrefabs.Prefab>();
            var queens = new List<HivePrefabs.Prefab>();
            var plain = new List<HivePrefabs.Prefab>();
            foreach (var p in HivePrefabs.All)
                (p.Kind == HivePrefabs.Kind.Spawn ? spawns : p.Kind == HivePrefabs.Kind.Queen ? queens : plain).Add(p);

            var spawn = new Room { Prefab = Pick(random, spawns), Turn = random.Next(8) };
            spawn.X = random.Next(Margin, Width - Margin - spawn.W);
            spawn.Y = random.Next(Margin, Height - Margin - spawn.H);
            rooms.Add(spawn);
            var unused = new List<HivePrefabs.Prefab>(plain);
            for (int i = 0; i < Rooms - 2; i++)
            {
                var prefab = unused[random.Next(unused.Count)];
                unused.Remove(prefab);
                if (!Attach(random, rooms, halls, prefab, r => r.Links < 4)) return false;
            }
            if (!Attach(random, rooms, halls, Pick(random, queens), r => r.Links < 4)) return false;
            int extra = random.Next(4);
            for (int way = 0; way < extra; way++)
            {
                for (int tries = 0; tries < 40; tries++)
                {
                    Room a = Pick(random, rooms), b = Pick(random, rooms);
                    if (a == b || a.Parent == b || b.Parent == a || a.Links >= 4 || b.Links >= 4) continue;
                    if (a.Prefab.Kind == HivePrefabs.Kind.Queen || b.Prefab.Kind == HivePrefabs.Kind.Queen) continue;
                    double d = Math.Sqrt((a.CX - b.CX) * (a.CX - b.CX) + (a.CY - b.CY) * (a.CY - b.CY));
                    if (d > HallLengths[HallLengths.Length - 1] + 6) continue;
                    if (halls.Exists(h => (h[0] == a && h[1] == b) || (h[0] == b && h[1] == a))) continue;
                    halls.Add(new[] { a, b });
                    a.Links++;
                    b.Links++;
                    break;
                }
            }
            return true;
        }

        private static bool Attach(Random random, List<Room> rooms, List<Room[]> halls, HivePrefabs.Prefab prefab, Func<Room, bool> can)
        {
            var from = rooms.FindAll(r => can(r));
            if (from.Count == 0) return false;
            for (int tries = 0; tries < 60; tries++)
            {
                Room parent = Pick(random, from);
                var room = new Room { Prefab = prefab, Turn = random.Next(8), Parent = parent, Depth = parent.Depth + 1 };
                double angle = random.Next(4) * Math.PI / 2 + (random.NextDouble() * 2 - 1) * Math.PI / 9;
                double reach = Pick(random, HallLengths);
                for (int grow = 0; grow < 16; grow++, reach += 1.5)
                {
                    room.X = (int)Math.Round(parent.CX + Math.Cos(angle) * reach - room.W / 2.0);
                    room.Y = (int)Math.Round(parent.CY + Math.Sin(angle) * reach - room.H / 2.0);
                    if (room.X < Margin || room.Y < Margin || room.X + room.W > Width - Margin || room.Y + room.H > Height - Margin) break;
                    if (Clear(rooms, room))
                    {
                        rooms.Add(room);
                        halls.Add(new[] { parent, room });
                        parent.Links++;
                        room.Links++;
                        return true;
                    }
                }
            }
            return false;
        }

        private static bool Clear(List<Room> rooms, Room room)
        {
            foreach (Room other in rooms)
            {
                if (room.X > other.X + other.W + 3 || other.X > room.X + room.W + 3 || room.Y > other.Y + other.H + 3 || other.Y > room.Y + room.H + 3)
                    continue;
                for (int y = room.Y; y < room.Y + room.H; y++)
                    for (int x = room.X; x < room.X + room.W; x++)
                    {
                        if (!room.Open(x, y)) continue;
                        for (int dy = -3; dy <= 3; dy++)
                            for (int dx = -3; dx <= 3; dx++)
                                if (other.Open(x + dx, y + dy)) return false;
                    }
            }
            return true;
        }

        private static JmMap Paint(Random random, List<Room> rooms, List<Room[]> halls, out Summary summary)
        {
            var open = new bool[Width, Height];
            var inRoom = new bool[Width, Height];
            foreach (Room room in rooms)
                for (int y = room.Y; y < room.Y + room.H; y++)
                    for (int x = room.X; x < room.X + room.W; x++)
                        if (room.Open(x, y)) open[x, y] = inRoom[x, y] = true;
            var hallTiles = new List<int[]>();
            foreach (Room[] h in halls)
                Carve(random, open, inRoom, h[0], h[1], hallTiles);
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++)
                    if (x < 1 || y < 1 || x >= Width - 1 || y >= Height - 1) open[x, y] = false;

            var map = new JmMap(Width, Height);
            summary = new Summary { Rooms = rooms.Count, Halls = halls.Count };
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int i = map.Index(x, y);
                    if (open[x, y])
                    {
                        int edge = Edge(open, x, y);
                        map.Ground[i] = random.NextDouble() < HoneyByEdge[Math.Min(edge, 3)] ? Honey : Floor;
                    }
                    else if (Beside(open, x, y))
                        map.Object[i] = Wall;
                }
            foreach (Room room in rooms)
            {
                summary.Names.Add(room.Prefab.Name);
                foreach (var t in room.Prefab.Things)
                {
                    double fx, fy;
                    room.Place(t, out fx, out fy);
                    int x = (int)Math.Floor(fx), y = (int)Math.Floor(fy);
                    if (x < 0 || y < 0 || x >= Width || y >= Height || !open[x, y]) continue;
                    int i = map.Index(x, y);
                    if (map.Object[i] != null) continue;
                    map.Object[i] = t.Name;
                    if (t.Name == Spawn)
                    {
                        map.Region[i] = "Spawn";
                        summary.SpawnX = x;
                        summary.SpawnY = y;
                    }
                    else if (t.Name == Boss)
                    {
                        summary.BossX = x;
                        summary.BossY = y;
                    }
                    if (t.Name.StartsWith("TH ") && !t.Name.StartsWith("TH Chunk")) summary.Enemies++;
                }
            }
            foreach (int[] tile in hallTiles)
            {
                int i = map.Index(tile[0], tile[1]);
                if (map.Object[i] != null || !open[tile[0], tile[1]]) continue;
                double roll = random.NextDouble();
                foreach (var kv in HivePrefabs.HallDensity)
                {
                    if (roll < kv.Value)
                    {
                        map.Object[i] = kv.Key;
                        if (!kv.Key.StartsWith("TH Chunk")) summary.Enemies++;
                        break;
                    }
                    roll -= kv.Value;
                }
            }
            return map;
        }

        private static void Carve(Random random, bool[,] open, bool[,] inRoom, Room a, Room b, List<int[]> hallTiles)
        {
            double width = Pick(random, HallWidths);
            bool across = random.Next(2) == 0;
            double mx = across ? b.CX : a.CX, my = across ? a.CY : b.CY;
            Segment(open, inRoom, a.CX, a.CY, mx, my, width - 1, hallTiles);
            Segment(open, inRoom, mx, my, b.CX, b.CY, width - 1, hallTiles);
        }

        private static void Segment(bool[,] open, bool[,] inRoom, double x0, double y0, double x1, double y1, double r, List<int[]> hallTiles)
        {
            int left = (int)Math.Floor(Math.Min(x0, x1) - r - 1), right = (int)Math.Ceiling(Math.Max(x0, x1) + r + 1);
            int top = (int)Math.Floor(Math.Min(y0, y1) - r - 1), bottom = (int)Math.Ceiling(Math.Max(y0, y1) + r + 1);
            double vx = x1 - x0, vy = y1 - y0, vv = vx * vx + vy * vy;
            for (int y = Math.Max(1, top); y <= Math.Min(Height - 2, bottom); y++)
                for (int x = Math.Max(1, left); x <= Math.Min(Width - 2, right); x++)
                {
                    double px = x + 0.5, py = y + 0.5;
                    double t = vv > 0 ? Math.Max(0, Math.Min(1, ((px - x0) * vx + (py - y0) * vy) / vv)) : 0;
                    double ex = x0 + vx * t - px, ey = y0 + vy * t - py;
                    if (ex * ex + ey * ey > r * r) continue;
                    if (!open[x, y] && !inRoom[x, y]) hallTiles.Add(new[] { x, y });
                    open[x, y] = true;
                }
        }

        private static int Edge(bool[,] open, int x, int y)
        {
            for (int d = 1; d < 3; d++)
                for (int dy = -d; dy <= d; dy++)
                    for (int dx = -d; dx <= d; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= Width || ny >= Height || !open[nx, ny]) return d;
                    }
            return 3;
        }

        private static bool Beside(bool[,] open, int x, int y)
        {
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx, ny = y + dy;
                    if (nx >= 0 && ny >= 0 && nx < Width && ny < Height && open[nx, ny]) return true;
                }
            return false;
        }
    }
}
// Last modified by raymond at 11:23 AM EST December 11th, 2026
