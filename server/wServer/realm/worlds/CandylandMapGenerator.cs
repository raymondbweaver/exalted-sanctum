using System;
using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;

namespace wServer.realm.worlds
{
    public static class CandylandMapGenerator
    {
        public const int Width = 256, Height = 256;
        public const int Gap = 3;
        public const int Edge = 16;
        public const double TreeChance = 4501 / 7476.0;
        public const int TreeReach = 20;
        public const string Floor = "Candy Grass", Ring = "Candy Grass Dark", Forest = "Candy Grass Dark 2", Water = "Candy Water",
            RingTree = "Candy Peppermint Tree", ForestTree = "Candy Peppermint Tree Big";
        private static readonly string[] Flat = { "Candy Ground Flowers", "Candy Happy Flower 1", "Candy Happy Flower 2" };

        public enum Kind { Spawn, Plain, Boss }

        public sealed class Room
        {
            public Kind Kind;
            public string Prefab;
            public int Turn;
            public bool Mirror;
            public int Parent = -1;
            public int Depth;
            public readonly List<int[]> Tiles = new List<int[]>();
            public readonly List<int[]> Spots = new List<int[]>();
            public readonly List<float[]> Butterflies = new List<float[]>();
            public HashSet<long> FloorSet = new HashSet<long>();
            public int X, Y;
            public int Reach;
            public bool Pond, HasWafer;

            public bool Inside(int x, int y) { return FloorSet.Contains(Key(x, y)); }
        }

        public sealed class Summary
        {
            public readonly List<Room> Rooms = new List<Room>();
            public int SpawnX, SpawnY, BossX, BossY, CowardiceX, CowardiceY;
            public int Ponds, Wafers, Obstacles, FloorTiles, Attempt;
            public bool Fallback;
            public bool[,] Open;
            public Room Spawn { get { return Rooms[0]; } }
            public Room Boss { get { return Rooms.Find(r => r.Kind == Kind.Boss); } }
        }

        internal static long Key(int x, int y) { return ((long)x << 32) | (uint)y; }

        private sealed class Piece
        {
            public CandylandPrefabs.Prefab P;
            public int Turn;
            public bool Mirror;
            public int W, H;

            public void Map(int x, int y, out int ox, out int oy)
            {
                int w = P.Width, h = P.Height;
                if (Mirror) x = w - 1 - x;
                for (int i = 0; i < Turn; i++)
                {
                    int nx = h - 1 - y, ny = x;
                    x = nx; y = ny;
                    int t = w; w = h; h = t;
                }
                ox = x; oy = y;
            }

            public string Side(string s)
            {
                if (Mirror && (s == "E" || s == "W")) s = s == "E" ? "W" : "E";
                const string order = "NESW";
                return order[(order.IndexOf(s) + Turn) % 4].ToString();
            }
        }

        private sealed class Door
        {
            public string Side;
            public double X, Y;
            public string Met;
        }

        private sealed class Placed
        {
            public Piece Piece;
            public int X0, Y0;
            public readonly List<Door> Doors = new List<Door>();
            public readonly HashSet<long> Floor = new HashSet<long>();
            public readonly HashSet<Door> UsedDoors = new HashSet<Door>();
        }

        public static JmMap Generate(int seed, out Summary summary)
        {
            for (int attempt = 0; attempt < 60; attempt++)
            {
                var random = new Random(seed + attempt * 7919);
                var placed = Lay(random, false);
                if (placed == null) continue;
                summary = new Summary { Attempt = attempt };
                return Paint(new Random(seed), placed, summary);
            }
            summary = new Summary { Fallback = true };
            return Paint(new Random(seed), Lay(new Random(seed), true), summary);
        }

        private static List<Placed> Lay(Random random, bool walk)
        {
            var placed = new List<Placed>();
            var spawn = Put(new Piece { P = CandylandPrefabs.Spawn }, CandylandPrefabs.Spawn.CaptureX, CandylandPrefabs.Spawn.CaptureY);
            placed.Add(spawn);
            if (walk)
            {
                foreach (var p in CandylandPrefabs.All)
                    if (p != CandylandPrefabs.Spawn) placed.Add(Put(new Piece { P = p }, p.CaptureX, p.CaptureY));
                return placed;
            }
            var chain = Shuffle(random, new[] { CandylandPrefabs.Pond, CandylandPrefabs.Wafer, CandylandPrefabs.Small });
            var leaves = Shuffle(random, new[] { CandylandPrefabs.Lobe, CandylandPrefabs.Big, CandylandPrefabs.End });
            Placed at = spawn;
            Door from = spawn.Doors.First(d => d.Side == "E");
            if (Attach(random, placed, spawn, spawn.Doors.First(d => d.Side == "S"), leaves[0]) == null) return null;
            foreach (var p in chain)
            {
                var next = Attach(random, placed, at, from, p);
                if (next == null) return null;
                from = Pick(random, next.Doors.Where(d => !Used(next, d)).ToList());
                at = next;
            }
            var hub = Attach(random, placed, at, from, CandylandPrefabs.Hub);
            if (hub == null) return null;
            var open = Shuffle(random, hub.Doors.Where(d => !Used(hub, d)).ToArray());
            if (open.Length < 2) return null;
            var boss = Attach(random, placed, hub, open[0], CandylandPrefabs.Boss);
            if (boss == null) return null;
            if (Attach(random, placed, hub, open[1], leaves[1]) == null) return null;
            var beyond = boss.Doors.Where(d => !Used(boss, d)).ToList();
            if (beyond.Count == 0 || Attach(random, placed, boss, beyond[0], leaves[2]) == null) return null;
            return placed;
        }

        private static bool Used(Placed p, Door d) { return p.UsedDoors.Contains(d); }

        private static void Use(Placed p, Door d) { p.UsedDoors.Add(d); }

        private static T Pick<T>(Random random, List<T> list) { return list.Count == 0 ? default(T) : list[random.Next(list.Count)]; }

        private static T[] Shuffle<T>(Random random, T[] items)
        {
            var a = items.ToArray();
            for (int i = a.Length - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                var t = a[i]; a[i] = a[j]; a[j] = t;
            }
            return a;
        }

        private static Placed Put(Piece piece, int x0, int y0)
        {
            var pl = new Placed { Piece = piece, X0 = x0, Y0 = y0 };
            var p = piece.P;
            int maxX = 0, maxY = 0;
            for (int y = 0; y < p.Height; y++)
                for (int x = 0; x < p.Width; x++)
                {
                    if (!p.Floor(x, y)) continue;
                    int ox, oy;
                    piece.Map(x, y, out ox, out oy);
                    pl.Floor.Add(Key(x0 + ox, y0 + oy));
                    maxX = Math.Max(maxX, ox); maxY = Math.Max(maxY, oy);
                }
            foreach (var d in p.Doors)
            {
                var f = d.Split(',');
                int ax, ay, bx, by;
                piece.Map(int.Parse(f[1]), int.Parse(f[2]), out ax, out ay);
                piece.Map(int.Parse(f[3]), int.Parse(f[4]), out bx, out by);
                pl.Doors.Add(new Door { Side = piece.Side(f[0]), X = x0 + (ax + bx) / 2.0, Y = y0 + (ay + by) / 2.0, Met = f[5] });
            }
            return pl;
        }

        private static Placed Attach(Random random, List<Placed> placed, Placed at, Door open, CandylandPrefabs.Prefab p)
        {
            string want = Opposite(open.Side);
            var options = new List<Placed>();
            for (int turn = 0; turn < 4; turn++)
                foreach (bool mirror in new[] { false, true })
                {
                    var piece = new Piece { P = p, Turn = turn, Mirror = mirror };
                    var trial = Put(piece, 0, 0);
                    foreach (var d in trial.Doors.Where(d => d.Side == want))
                    {
                        int dx = open.Side == "E" ? 1 : open.Side == "W" ? -1 : 0, dy = open.Side == "S" ? 1 : open.Side == "N" ? -1 : 0;
                        int x0 = (int)Math.Round(open.X + dx - d.X), y0 = (int)Math.Round(open.Y + dy - d.Y);
                        var pl = Put(piece, x0, y0);
                        if (Fits(pl, placed, at, open)) options.Add(pl);
                    }
                }
            if (options.Count == 0) return null;
            var chosen = options[random.Next(options.Count)];
            Use(at, open);
            Door near = chosen.Doors.OrderBy(d => Math.Abs(d.X - open.X) + Math.Abs(d.Y - open.Y)).First();
            Use(chosen, near);
            placed.Add(chosen);
            return chosen;
        }

        private static string Opposite(string s) { return s == "N" ? "S" : s == "S" ? "N" : s == "E" ? "W" : "E"; }

        private static bool Fits(Placed pl, List<Placed> placed, Placed at, Door open)
        {
            foreach (long k in pl.Floor)
            {
                int x = (int)(k >> 32), y = (int)k;
                if (x < Edge || y < Edge || x >= Width - Edge || y >= Height - Edge) return false;
                bool nearJoin = Math.Abs(x - open.X) <= Gap + 4 && Math.Abs(y - open.Y) <= Gap + 4;
                foreach (var o in placed)
                {
                    if (o == at && nearJoin) continue;
                    for (int j = -Gap; j <= Gap; j++)
                        for (int i = -Gap; i <= Gap; i++)
                            if (o.Floor.Contains(Key(x + i, y + j))) return false;
                }
            }
            return true;
        }

        private static JmMap Paint(Random random, List<Placed> placed, Summary s)
        {
            var ground = new string[Width, Height];
            var objects = new string[Width, Height];
            var floor = new bool[Width, Height];
            var owner = new int[Width, Height];
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++) { ground[x, y] = Forest; owner[x, y] = -1; }

            for (int n = 0; n < placed.Count; n++)
            {
                var pl = placed[n];
                var p = pl.Piece.P;
                var room = new Room
                {
                    Prefab = p.Name, Turn = pl.Piece.Turn, Mirror = pl.Piece.Mirror,
                    Kind = p == CandylandPrefabs.Spawn ? Kind.Spawn : p == CandylandPrefabs.Boss ? Kind.Boss : Kind.Plain
                };
                for (int y = 0; y < p.Height; y++)
                    for (int x = 0; x < p.Width; x++)
                    {
                        if (!p.Floor(x, y)) continue;
                        int ox, oy;
                        pl.Piece.Map(x, y, out ox, out oy);
                        int wx = pl.X0 + ox, wy = pl.Y0 + oy;
                        if (floor[wx, wy]) continue;
                        var cell = p.Cell(x, y).Split('|');
                        floor[wx, wy] = true;
                        owner[wx, wy] = n;
                        ground[wx, wy] = cell[0];
                        if (cell[1].Length > 0)
                        {
                            objects[wx, wy] = cell[1];
                            if (Array.IndexOf(Flat, cell[1]) < 0) s.Obstacles++;
                        }
                        if (cell[0] == Water) room.Pond = true;
                        if (cell[0] == "Candy Grahm Cracker") room.HasWafer = true;
                        room.Tiles.Add(new[] { wx, wy });
                        room.FloorSet.Add(Key(wx, wy));
                    }
                foreach (var sp in p.Spots)
                {
                    var f = sp.Split(',');
                    int ox, oy;
                    pl.Piece.Map(int.Parse(f[0]), int.Parse(f[1]), out ox, out oy);
                    room.Spots.Add(new[] { pl.X0 + ox, pl.Y0 + oy });
                }
                foreach (var b in p.Butterflies)
                {
                    var f = b.Split(',');
                    float bx = float.Parse(f[0], System.Globalization.CultureInfo.InvariantCulture);
                    float by = float.Parse(f[1], System.Globalization.CultureInfo.InvariantCulture);
                    int ox, oy;
                    pl.Piece.Map((int)bx, (int)by, out ox, out oy);
                    room.Butterflies.Add(new[] { pl.X0 + ox + 0.5f, pl.Y0 + oy + 0.5f });
                }
                if (p.SpotX >= 0)
                {
                    int ox, oy;
                    pl.Piece.Map(p.SpotX, p.SpotY, out ox, out oy);
                    if (room.Kind == Kind.Spawn) { s.SpawnX = pl.X0 + ox; s.SpawnY = pl.Y0 + oy; }
                    else { s.BossX = pl.X0 + ox; s.BossY = pl.Y0 + oy; }
                }
                if (room.Pond) s.Ponds++;
                if (room.HasWafer) s.Wafers++;
                room.X = (int)Math.Round(room.Tiles.Average(t => t[0]));
                room.Y = (int)Math.Round(room.Tiles.Average(t => t[1]));
                room.Reach = (int)Math.Ceiling(room.Tiles.Max(t => Math.Sqrt((t[0] - room.X) * (t[0] - room.X) + (t[1] - room.Y) * (t[1] - room.Y))));
                s.Rooms.Add(room);
            }
            for (int n = 1; n < placed.Count; n++)
            {
                var r = s.Rooms[n];
                for (int m = 0; m < n && r.Parent < 0; m++)
                    if (r.Tiles.Any(t => Touches(owner, t[0], t[1], m))) r.Parent = m;
                if (r.Parent >= 0) r.Depth = s.Rooms[r.Parent].Depth + 1;
            }

            var near = new int[Width, Height];
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++) near[x, y] = floor[x, y] ? 0 : int.MaxValue;
            Distances(near);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    if (floor[x, y]) continue;
                    if (near[x, y] == 1) { ground[x, y] = Ring; objects[x, y] = RingTree; }
                    else if (near[x, y] <= TreeReach && random.NextDouble() < TreeChance) objects[x, y] = ForestTree;
                }

            var map = new JmMap(Width, Height);
            s.Open = new bool[Width, Height];
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int i = map.Index(x, y);
                    map.Ground[i] = ground[x, y];
                    map.Object[i] = objects[x, y];
                    if (floor[x, y]) s.FloorTiles++;
                    s.Open[x, y] = floor[x, y] && ground[x, y] != Water && (objects[x, y] == null || Array.IndexOf(Flat, objects[x, y]) >= 0);
                }
            map.Region[map.Index(s.SpawnX, s.SpawnY)] = "Spawn";
            s.CowardiceX = s.SpawnX;
            s.CowardiceY = s.SpawnY;
            map.Object[map.Index(s.CowardiceX, s.CowardiceY)] = "Portal of Cowardice";
            return map;
        }

        private static bool Touches(int[,] owner, int x, int y, int m)
        {
            for (int j = -1; j <= 1; j++)
                for (int i = -1; i <= 1; i++)
                    if (x + i >= 0 && y + j >= 0 && x + i < Width && y + j < Height && owner[x + i, y + j] == m) return true;
            return false;
        }

        private static void Distances(int[,] d)
        {
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    for (int j = -1; j <= 0; j++)
                        for (int i = -1; i <= 1; i++)
                        {
                            if (j == 0 && i >= 0) continue;
                            int nx = x + i, ny = y + j;
                            if (nx >= 0 && ny >= 0 && nx < Width && d[nx, ny] != int.MaxValue) d[x, y] = Math.Min(d[x, y], d[nx, ny] + 1);
                        }
            for (int y = Height - 1; y >= 0; y--)
                for (int x = Width - 1; x >= 0; x--)
                    for (int j = 0; j <= 1; j++)
                        for (int i = -1; i <= 1; i++)
                        {
                            if (j == 0 && i <= 0) continue;
                            int nx = x + i, ny = y + j;
                            if (nx >= 0 && nx < Width && ny < Height && d[nx, ny] != int.MaxValue) d[x, y] = Math.Min(d[x, y], d[nx, ny] + 1);
                        }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
