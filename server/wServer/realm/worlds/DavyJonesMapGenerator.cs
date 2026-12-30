using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;

namespace wServer.realm.worlds
{
    public static class DavyJonesMapGenerator
    {
        public const int Width = 256, Height = 256, HallW = 8;
        public const string UnderWall = "Space", Wall = "GhostShip Wall", Column = "GhostShip Column";
        public const string Dark = "GhostGround Dark", Mid = "GhostGround Mid", Light = "GhostGround Light";
        public const string Boss = "Davy Jones", Treasure = "Sunken Treasure", Barrel = "GhostShip Barrel";
        public const double TreasureChance = 4.0 / 27;
        public const double HallEnemiesPerTile = 382.0 / 5788;
        private static readonly string[] Stripe = { Dark, Dark, Mid, Light, Light, Mid, Dark, Dark };
        public static readonly string[] KeyNames = { "Purple Key", "Green Key", "Red Key", "Yellow Key" };
        public const string Colours = "PGRY";
        private static readonly HashSet<string> Dressing = new HashSet<string>
        {
            "Ghost Ship Crate", Barrel, "GhostShip Stool", "GhostShip Weapons", "GhostShip Bones", "Ghost Small Candle", "Ghost Puddle"
        };

        public sealed class Placed
        {
            public string Name;
            public float X, Y;
        }

        public sealed class Room
        {
            public DavyPrefab Prefab;
            public int X, Y;
            public char Colour, Side;
            public string Kind;
            public int DoorX, DoorY;
            public int LockX, LockY;
            public bool HasKey, HasTreasure;
            public int Key = -1;
            public float KeyX, KeyY;
            public int MidX { get { return X + Prefab.Width / 2; } }
            public int MidY { get { return Y + Prefab.Height / 2; } }
            public int[][] DoorTiles()
            {
                bool across = Side == 'S' || Side == 'N';
                var a = new[] { DoorX, DoorY };
                var b = across ? new[] { DoorX + 1, DoorY } : new[] { DoorX, DoorY + 1 };
                return Side == 'N' ? new[] { b, a } : new[] { a, b };
            }
        }

        public sealed class Summary
        {
            public int SpawnX, SpawnY, BossX, BossY;
            public float BossSpotX, BossSpotY;
            public List<Room> Rooms { get; } = new List<Room>();
            public List<Placed> Objects { get; } = new List<Placed>();
            public List<Placed> Pirates { get; } = new List<Placed>();
            public int HallTiles, Treasures;
            public bool[,] Hall;
            public List<int[]> Halls { get; } = new List<int[]>();
            public readonly int[][] KeySpots = new int[4][];
            public Room BossRoom, StartRoom;
        }

        private sealed class Seg
        {
            public bool Horizontal;
            public int X, Y, Len;
            public bool Stub, StubUp, StubDown;
        }

        public static JmMap Generate(int seed, out Summary summary)
        {
            for (int attempt = 0; ; attempt++)
            {
                var map = TryGenerate(seed + attempt * 7919, out summary);
                if (map != null) return map;
                if (attempt > 200) throw new InvalidOperationException("Davy Jones' Locker: no layout from seed " + seed);
            }
        }

        private static JmMap TryGenerate(int seed, out Summary summary)
        {
            var random = new Random(seed);
            summary = new Summary();
            var ground = new string[Width, Height];
            var objects = new string[Width, Height];
            var hall = new bool[Width, Height];
            var used = new bool[Width, Height];

            List<Seg> segs = LayHalls(random);
            if (!PaintHalls(segs, hall, used, ground, objects)) return null;
            int hallTiles = 0;
            foreach (var h in hall) if (h) hallTiles++;
            summary.HallTiles = hallTiles;
            summary.Hall = hall;
            foreach (var s in segs) summary.Halls.Add(new[] { s.X, s.Y, s.Len, s.Horizontal ? 1 : 0 });

            var south = new List<int[]>();
            var east = new List<int[]>();
            var west = new List<int[]>();
            var north = new List<int[]>();
            FindDoors(segs, hall, south, east, west, north);
            Shuffle(random, south);
            Shuffle(random, east);
            Shuffle(random, west);
            Shuffle(random, north);

            var prefabs = DavyJonesPrefabs.Rooms;
            var bossPrefabs = Array.FindAll(prefabs, p => p.Kind == "Boss");
            var startPrefabs = Array.FindAll(prefabs, p => p.Kind == "Start");
            var roomPrefabs = Array.FindAll(prefabs, p => p.Kind == "Room");

            if (!PlaceOne(random, bossPrefabs[random.Next(bossPrefabs.Length)], south, east, west, north, used, summary, "Boss", 'Y')) return null;
            var startOrder = new List<DavyPrefab>(startPrefabs);
            Shuffle(random, startOrder);
            bool started = false;
            foreach (var sp in startOrder)
                if (PlaceOne(random, sp, south, east, west, north, used, summary, "Start", 'P')) { started = true; break; }
            if (!started) return null;
            int target = 15 + random.Next(2);
            int tries = 0;
            while (summary.Rooms.Count - 2 < target && tries++ < 400)
            {
                var p = roomPrefabs[random.Next(roomPrefabs.Length)];
                PlaceOne(random, p, south, east, west, north, used, summary, "Room", ' ');
            }
            int rooms = summary.Rooms.Count - 2;
            if (rooms < 12) return null;

            var normal = summary.Rooms.FindAll(r => r.Kind == "Room");
            Shuffle(random, normal);
            int purple = 4, green = Math.Min(4 + random.Next(2), rooms - 4 - 3 - 2), red = Math.Min(3 + random.Next(3), rooms - 4 - green - 2);
            for (int k = 0; k < normal.Count; k++)
                normal[k].Colour = k < purple ? 'P' : k < purple + green ? 'G' : k < purple + green + red ? 'R' : 'Y';

            StampRooms(summary, ground, objects, hall);

            PlaceKeys(random, normal, summary, ground, objects);
            foreach (var r in normal)
            {
                if (r.HasKey || random.NextDouble() >= TreasureChance) continue;
                r.HasTreasure = true;
                var t = TreasureSpot(r, ground, objects);
                summary.Objects.Add(new Placed { Name = Treasure, X = t[0], Y = t[1] });
                summary.Treasures++;
            }

            Dress(random, segs, hall, ground, objects, summary);
            SpreadEnemies(random, hall, objects, summary);

            var map = new JmMap(Width, Height);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int index = map.Index(x, y);
                    map.Ground[index] = ground[x, y];
                    map.Object[index] = objects[x, y];
                }
            int spawnIndex = map.Index(summary.SpawnX, summary.SpawnY);
            map.Object[spawnIndex] = "Portal of Cowardice";
            map.Region[spawnIndex] = "Spawn";
            return map;
        }

        private static List<Seg> LayHalls(Random random)
        {
            var nx = new int[4];
            var ny = new int[4];
            nx[0] = 34 + random.Next(6);
            ny[0] = 52 + random.Next(6);
            for (int i = 1; i < 4; i++) { nx[i] = nx[i - 1] + 40 + random.Next(11); ny[i] = ny[i - 1] + 34 + random.Next(9); }
            var inTree = new bool[4, 4];
            var segs = new List<Seg>();
            int ci = random.Next(4), cj = 1 + random.Next(2);
            inTree[ci, cj] = true;
            int want = 8 + random.Next(3), have = 1;
            while (have < want)
            {
                var options = new List<int[]>();
                for (int i = 0; i < 4; i++)
                    for (int j = 0; j < 4; j++)
                    {
                        if (!inTree[i, j]) continue;
                        foreach (var d in new[] { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } })
                        {
                            int a = i + d[0], b = j + d[1];
                            if (a < 0 || b < 0 || a > 3 || b > 3 || inTree[a, b]) continue;
                            options.Add(new[] { i, j, a, b });
                        }
                    }
                if (options.Count == 0) break;
                var o = options[random.Next(options.Count)];
                inTree[o[2], o[3]] = true;
                have++;
                int i0 = Math.Min(o[0], o[2]), j0 = Math.Min(o[1], o[3]), i1 = Math.Max(o[0], o[2]), j1 = Math.Max(o[1], o[3]);
                if (j0 == j1) segs.Add(new Seg { Horizontal = true, X = nx[i0], Y = ny[j0], Len = nx[i1] - nx[i0] + HallW });
                else segs.Add(new Seg { Horizontal = false, X = nx[i0], Y = ny[j0], Len = ny[j1] - ny[j0] + HallW });
            }
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < 4; j++)
                {
                    if (!inTree[i, j]) continue;
                    bool up = j > 0 && inTree[i, j - 1] && Linked(segs, nx[i], ny[j - 1], nx[i], ny[j]);
                    bool down = j < 3 && inTree[i, j + 1] && Linked(segs, nx[i], ny[j], nx[i], ny[j + 1]);
                    if (!up && random.NextDouble() < 0.45)
                    {
                        int len = 12 + random.Next(10);
                        segs.Add(new Seg { Horizontal = false, X = nx[i], Y = ny[j] - len, Len = len + HallW, Stub = true, StubUp = true });
                    }
                    else if (!down && j >= 2 && random.NextDouble() < 0.35)
                    {
                        int len = 10 + random.Next(8);
                        segs.Add(new Seg { Horizontal = false, X = nx[i], Y = ny[j], Len = len + HallW, Stub = true, StubDown = true });
                    }
                }
            return segs;
        }

        private static bool PaintHalls(List<Seg> segs, bool[,] hall, bool[,] used, string[,] ground, string[,] objects)
        {
            foreach (var s in segs)
                for (int a = 0; a < s.Len; a++)
                    for (int b = 0; b < HallW; b++)
                    {
                        int x = s.Horizontal ? s.X + a : s.X + b, y = s.Horizontal ? s.Y + b : s.Y + a;
                        if (x < 2 || y < 2 || x >= Width - 2 || y >= Height - 2) return false;
                        if (!hall[x, y]) ground[x, y] = Stripe[b];
                        hall[x, y] = true;
                    }
            for (int x = 1; x < Width - 1; x++)
                for (int y = 1; y < Height - 1; y++)
                {
                    if (hall[x, y]) { used[x, y] = true; continue; }
                    for (int dx = -1; dx <= 1 && !used[x, y]; dx++)
                        for (int dy = -1; dy <= 1; dy++)
                            if (hall[x + dx, y + dy]) { used[x, y] = true; ground[x, y] = UnderWall; objects[x, y] = Wall; break; }
                }
            return true;
        }

        private static void FindDoors(List<Seg> segs, bool[,] hall, List<int[]> south, List<int[]> east, List<int[]> west, List<int[]> north)
        {
            foreach (var s in segs)
            {
                if (s.Horizontal)
                {
                    for (int x = s.X + HallW + 3; x + 4 <= s.X + s.Len - HallW - 3; x++)
                        if (Straight(hall, x - 2, s.Y - 1, 6, true)) south.Add(new[] { x, s.Y - 1 });
                }
                else if (s.StubUp)
                    south.Add(new[] { s.X + 3, s.Y - 1 });
                else if (s.StubDown)
                    north.Add(new[] { s.X + 3, s.Y + s.Len });
                if (!s.Horizontal && !s.Stub)
                    for (int y = s.Y + HallW + 2; y + 3 <= s.Y + s.Len - HallW - 2; y++)
                    {
                        if (Straight(hall, s.X - 1, y - 1, 4, false)) east.Add(new[] { s.X - 1, y });
                        if (Straight(hall, s.X + HallW, y - 1, 4, false)) west.Add(new[] { s.X + HallW, y });
                    }
            }
        }

        private static void StampRooms(Summary summary, string[,] ground, string[,] objects, bool[,] hall)
        {
            foreach (var r in summary.Rooms)
            {
                var p = r.Prefab;
                for (int y = 0; y < p.Height; y++)
                    for (int x = 0; x < p.Width; x++)
                    {
                        var cell = p.Cell(x, y);
                        if (cell == "|") continue;
                        var parts = cell.Split('|');
                        ground[r.X + x, r.Y + y] = parts[0].Length > 0 ? parts[0] : Dark;
                        objects[r.X + x, r.Y + y] = parts[1].Length > 0 ? parts[1] : null;
                    }
                foreach (var t in r.DoorTiles())
                {
                    ground[t[0], t[1]] = Dark;
                    objects[t[0], t[1]] = null;
                }
                Open(r, ground, objects, hall);
                foreach (var o in p.Objects)
                {
                    int at = o.IndexOf('@');
                    var pt = DavyPrefab.Point(o.Substring(at + 1));
                    summary.Objects.Add(new Placed { Name = o.Substring(0, at), X = r.X + pt[0], Y = r.Y + pt[1] });
                }
                if (r.Kind == "Boss")
                {
                    var spot = DavyPrefab.Point(p.Spot);
                    summary.BossSpotX = r.X + spot[0];
                    summary.BossSpotY = r.Y + spot[1];
                    summary.BossX = (int)summary.BossSpotX;
                    summary.BossY = (int)summary.BossSpotY;
                    foreach (var q in p.Pirates)
                    {
                        var pp = DavyPrefab.Point(q);
                        summary.Pirates.Add(new Placed { Name = "Ghost Pirate Sr", X = r.X + pp[0], Y = r.Y + pp[1] });
                    }
                }
                if (r.Kind == "Start")
                {
                    var spot = DavyPrefab.Point(p.Spot);
                    summary.SpawnX = r.X + (int)spot[0];
                    summary.SpawnY = r.Y + (int)spot[1];
                }
            }
        }

        private static void PlaceKeys(Random random, List<Room> normal, Summary summary, string[,] ground, string[,] objects)
        {
            var start = summary.StartRoom;
            SetKey(start, 0, KeySpot(start, ground, objects));
            for (int k = 1; k < 4; k++)
            {
                var pool = normal.FindAll(r => r.Colour == Colours[k - 1] && !r.HasKey);
                var r = pool[random.Next(pool.Count)];
                SetKey(r, k, KeySpot(r, ground, objects));
            }
            for (int k = 0; k < 4; k++)
            {
                var r = summary.Rooms.Find(x => x.Key == k);
                summary.KeySpots[k] = new[] { (int)r.KeyX, (int)r.KeyY };
            }
        }

        private static bool Linked(List<Seg> segs, int x0, int y0, int x1, int y1)
        {
            foreach (var s in segs)
                if (!s.Horizontal && !s.Stub && s.X == x0 && s.Y == y0 && s.Len == y1 - y0 + HallW) return true;
            return false;
        }

        private static bool Straight(bool[,] hall, int x, int y, int n, bool horizontal)
        {
            for (int k = 0; k < n; k++)
            {
                int wx = horizontal ? x + k : x, wy = horizontal ? y : y + k;
                if (wx < 1 || wy < 1 || wx >= Width - 1 || wy >= Height - 1 || hall[wx, wy]) return false;
                bool floorBelow = horizontal ? hall[wx, wy + 1] && !hall[wx, wy - 1] : hall[wx + 1, wy] != hall[wx - 1, wy];
                if (!floorBelow) return false;
            }
            return true;
        }

        private static bool PlaceOne(Random random, DavyPrefab p, List<int[]> south, List<int[]> east, List<int[]> west, List<int[]> north,
            bool[,] used, Summary summary, string kind, char colour)
        {
            var slots = p.Side == 'S' ? south : p.Side == 'E' ? east : p.Side == 'W' ? west : north;
            for (int k = 0; k < slots.Count; k++)
            {
                var s = slots[k];
                int x, y, dx, dy;
                switch (p.Side)
                {
                    case 'S': x = s[0] - p.Door; y = s[1] - p.Height; dx = s[0]; dy = s[1] - 1; break;
                    case 'N': x = s[0] - p.Door; y = s[1] + 1; dx = s[0]; dy = s[1] + 1; break;
                    case 'E': x = s[0] - p.Width; y = s[1] - p.Door; dx = s[0] - 1; dy = s[1]; break;
                    default: x = s[0] + 1; y = s[1] - p.Door; dx = s[0] + 1; dy = s[1]; break;
                }
                if (!Fits(p, x, y, used)) continue;
                for (int a = x - 1; a <= x + p.Width; a++)
                    for (int b = y - 1; b <= y + p.Height; b++)
                        if (a >= 0 && b >= 0 && a < Width && b < Height) used[a, b] = true;
                slots.RemoveAt(k);
                var r = new Room { Prefab = p, X = x, Y = y, Kind = kind, Colour = colour, Side = p.Side, DoorX = dx, DoorY = dy };
                switch (p.Side)
                {
                    case 'S': r.LockX = dx; r.LockY = dy - 1; break;
                    case 'N': r.LockX = dx; r.LockY = dy + 1; break;
                    case 'E': r.LockX = dx - 1; r.LockY = dy + 1; break;
                    default: r.LockX = dx + 1; r.LockY = dy; break;
                }
                summary.Rooms.Add(r);
                if (kind == "Boss") summary.BossRoom = r;
                if (kind == "Start") summary.StartRoom = r;
                return true;
            }
            return false;
        }

        private static bool Fits(DavyPrefab p, int x, int y, bool[,] used)
        {
            if (x < 2 || y < 2 || x + p.Width >= Width - 2 || y + p.Height >= Height - 2) return false;
            for (int a = x - 1; a <= x + p.Width; a++)
                for (int b = y - 1; b <= y + p.Height; b++)
                {
                    bool doorEdge = p.Side == 'S' ? b == y + p.Height : p.Side == 'N' ? b == y - 1 : p.Side == 'E' ? a == x + p.Width : a == x - 1;
                    bool inside = a >= x && a < x + p.Width && b >= y && b < y + p.Height;
                    if (used[a, b] && (inside || !doorEdge)) return false;
                }
            return true;
        }

        private static void Open(Room r, string[,] ground, string[,] objects, bool[,] hall)
        {
            switch (r.Side)
            {
                case 'S':
                case 'N':
                {
                    int wy = r.Side == 'S' ? r.DoorY + 1 : r.DoorY - 1;
                    for (int x = r.DoorX - 1; x <= r.DoorX + 2; x++) { ground[x, wy] = Dark; objects[x, wy] = null; }
                    for (int x = r.DoorX - 2; x <= r.DoorX + 3; x += 5) if (objects[x, wy] != null) objects[x, wy] = Wall;
                    break;
                }
                default:
                {
                    int wx = r.Side == 'E' ? r.DoorX + 1 : r.DoorX - 1;
                    for (int y = r.DoorY; y <= r.DoorY + 1; y++) { ground[wx, y] = Dark; objects[wx, y] = null; }
                    foreach (int y in new[] { r.DoorY - 1, r.DoorY + 2 }) if (objects[wx, y] != null) objects[wx, y] = Column;
                    break;
                }
            }
        }

        private static void SetKey(Room r, int key, float[] at)
        {
            r.HasKey = true;
            r.Key = key;
            r.KeyX = at[0];
            r.KeyY = at[1];
        }

        private static float[] KeySpot(Room r, string[,] ground, string[,] objects)
        {
            var p = r.Prefab;
            if (p.Key != null) { var k = DavyPrefab.Point(p.Key); return Free(r.X + k[0], r.Y + k[1], ground, objects); }
            return FarSpot(r, ground, objects);
        }

        private static float[] TreasureSpot(Room r, string[,] ground, string[,] objects)
        {
            var p = r.Prefab;
            if (p.Treasure != null) { var t = DavyPrefab.Point(p.Treasure); return Free(r.X + t[0], r.Y + t[1], ground, objects); }
            if (p.Key != null) { var k = DavyPrefab.Point(p.Key); return Free(r.X + k[0], r.Y + k[1], ground, objects); }
            return FarSpot(r, ground, objects);
        }

        private static float[] FarSpot(Room r, string[,] ground, string[,] objects)
        {
            var p = r.Prefab;
            switch (r.Side)
            {
                case 'S': return Free(r.DoorX + 1, r.Y + 4.5f, ground, objects);
                case 'N': return Free(r.DoorX + 1, r.Y + p.Height - 4.5f, ground, objects);
                case 'E': return Free(r.X + 4.5f, r.DoorY + 1, ground, objects);
                default: return Free(r.X + p.Width - 4.5f, r.DoorY + 1, ground, objects);
            }
        }

        private static float[] Free(float fx, float fy, string[,] ground, string[,] objects)
        {
            int cx = (int)fx, cy = (int)fy;
            for (int d = 0; d < 8; d++)
                for (int y = cy - d; y <= cy + d; y++)
                    for (int x = cx - d; x <= cx + d; x++)
                    {
                        if (Math.Max(Math.Abs(x - cx), Math.Abs(y - cy)) != d) continue;
                        if (x < 0 || y < 0 || x >= Width || y >= Height) continue;
                        if (ground[x, y] == null || ground[x, y] == UnderWall || objects[x, y] != null) continue;
                        return d == 0 ? new[] { fx, fy } : new[] { x + 0.5f, y + 0.5f };
                    }
            return new[] { fx, fy };
        }

        private static void Dress(Random random, List<Seg> segs, bool[,] hall, string[,] ground, string[,] objects, Summary summary)
        {
            foreach (var s in segs)
            {
                foreach (char side in s.Horizontal ? "NS" : "WE")
                {
                    var runs = side == 'N' ? DavyJonesPrefabs.WallsN : side == 'S' ? DavyJonesPrefabs.WallsS : side == 'W' ? DavyJonesPrefabs.WallsW : DavyJonesPrefabs.WallsE;
                    if (runs.Length < 3) continue;
                    int n = runs.Length / 3;
                    string[] walls = null, deco = null, deco2 = null;
                    int offset = 0;
                    for (int a = 0; a < s.Len; a++)
                    {
                        if (walls == null || offset >= walls.Length)
                        {
                            int pick = random.Next(n);
                            walls = runs[3 * pick];
                            deco = runs[3 * pick + 1];
                            deco2 = runs[3 * pick + 2];
                            offset = random.Next(Math.Max(1, walls.Length / 2));
                        }
                        int fx, fy, wx, wy;
                        switch (side)
                        {
                            case 'N': fx = s.X + a; fy = s.Y; wx = fx; wy = fy - 1; break;
                            case 'S': fx = s.X + a; fy = s.Y + HallW - 1; wx = fx; wy = fy + 1; break;
                            case 'W': fx = s.X; fy = s.Y + a; wx = fx - 1; wy = fy; break;
                            default: fx = s.X + HallW - 1; fy = s.Y + a; wx = fx + 1; wy = fy; break;
                        }
                        string w = walls[offset], d = deco[offset], d2 = deco2[offset];
                        offset++;
                        bool walled = !hall[wx, wy] && objects[wx, wy] != null;
                        if (objects[wx, wy] == Wall && !hall[wx, wy] && WallStraight(hall, wx, wy, side)) objects[wx, wy] = w;
                        if (walled && d.Length > 0 && Dressing.Contains(d) && hall[fx, fy] && objects[fx, fy] == null && QuietRow(hall, objects, ground, fx, fy, side))
                        {
                            if (d == Barrel) summary.Objects.Add(new Placed { Name = Barrel, X = fx + 0.5f, Y = fy + 0.5f });
                            else objects[fx, fy] = d;
                            if (d == Barrel || d == "Ghost Ship Crate")
                            {
                                int sx = side == 'W' ? 1 : side == 'E' ? -1 : 0, sy = side == 'N' ? 1 : side == 'S' ? -1 : 0;
                                int bx = fx + sx, by = fy + sy;
                                if (hall[bx, by] && objects[bx, by] == null && (d2 == Barrel || d2 == "Ghost Ship Crate") && QuietRow(hall, objects, ground, bx, by, side))
                                {
                                    if (d2 == Barrel) summary.Objects.Add(new Placed { Name = Barrel, X = bx + 0.5f, Y = by + 0.5f });
                                    else objects[bx, by] = d2;
                                }
                            }
                        }
                    }
                }
            }
        }

        private static bool WallStraight(bool[,] hall, int wx, int wy, char side)
        {
            int ax = side == 'N' || side == 'S' ? 1 : 0, ay = 1 - ax;
            for (int k = -1; k <= 1; k++)
            {
                int x = wx + k * ax, y = wy + k * ay;
                int ix = side == 'W' ? x + 1 : side == 'E' ? x - 1 : x, iy = side == 'N' ? y + 1 : side == 'S' ? y - 1 : y;
                int ox = side == 'W' ? x - 1 : side == 'E' ? x + 1 : x, oy = side == 'N' ? y - 1 : side == 'S' ? y + 1 : y;
                if (hall[x, y] || !hall[ix, iy] || hall[ox, oy]) return false;
            }
            return true;
        }

        private static bool QuietRow(bool[,] hall, string[,] objects, string[,] ground, int fx, int fy, char side)
        {
            for (int dx = -2; dx <= 2; dx++)
                for (int dy = -2; dy <= 2; dy++)
                {
                    int x = fx + dx, y = fy + dy;
                    if (x < 0 || y < 0 || x >= Width || y >= Height) return false;
                    if (!hall[x, y] && ground[x, y] != null && ground[x, y] != UnderWall) return false;
                }
            return true;
        }

        private static void SpreadEnemies(Random random, bool[,] hall, string[,] objects, Summary summary)
        {
            var kinds = DavyJonesPrefabs.HallEnemies;
            if (kinds.Length == 0) return;
            var spots = new List<int[]>();
            int sx = summary.StartRoom.DoorX, sy = summary.StartRoom.DoorY;
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++)
                    if (hall[x, y] && objects[x, y] == null && (x - sx) * (x - sx) + (y - sy) * (y - sy) > 14 * 14) spots.Add(new[] { x, y });
            int count = (int)Math.Round(summary.HallTiles * HallEnemiesPerTile);
            for (int placed = 0; placed < count && spots.Count > 0;)
            {
                var name = kinds[random.Next(kinds.Length)];
                var at = spots[random.Next(spots.Count)];
                int group = Math.Min(count - placed, 1 + random.Next(3));
                for (int g = 0; g < group; g++, placed++)
                    summary.Objects.Add(new Placed { Name = name, X = at[0] + 0.5f + (float)(random.NextDouble() * 2 - 1), Y = at[1] + 0.5f + (float)(random.NextDouble() * 2 - 1) });
            }
        }

        private static void Shuffle<T>(Random random, IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                var t = list[i];
                list[i] = list[j];
                list[j] = t;
            }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
