using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;

namespace wServer.realm.worlds
{
    public sealed class DocksRoom
    {
        public string Name;
        public string Capture;
        public int CaptureX, CaptureY;
        public int LandX0, LandY0, LandX1, LandY1;
        public int SpotX, SpotY;
        public Dictionary<char, int[]> Doors;
        public int[][] Cannons;
        public string[] Grounds, Objects, GroundRows, ObjectRows;

        public int Width { get { return GroundRows[0].Length; } }
        public int Height { get { return GroundRows.Length; } }
        public string Ground(int x, int y) { return Grounds[Alphabet.IndexOf(GroundRows[y][x])]; }
        public string Object(int x, int y) { return Objects[Alphabet.IndexOf(ObjectRows[y][x])]; }

        private const string Alphabet = ".ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+-*/=<>()[]{}:;,!?@#$%^&_~";
    }

    public static class DeadwaterDocksMapGenerator
    {
        public const int Width = 256, Height = 256;
        public const int Route = 7;
        public const int MinRooms = 17, MaxRooms = 18;
        public const int Deepest = 9;
        public const int Lane = 3;
        public const int Clearance = 2;
        public const double WaterTo = 4, DarkTo = 6, CaveTo = 7;
        public const int Edge = 8;
        public const int BannerStep = 10;
        public const string Water = "DWD Water", Dark = "DWD Dark Water", Clean = "DWD Water Clean";
        public const string CaveGround = "Composite", Cave = "DWD Cave Wall", Banner = "DWD Banner", VoidCell = "!";
        public const string Jon = "DWD Jon Bilgewater the Pirate King", Booty = "Special Chest A", Stowaway = "Kingdom Stowaway";
        public const string Cowardice = "Portal of Cowardice", Cannon = "DWD Cannon";
        public const int CrabDistance = 25;

        public enum Kind { Spawn, Route, Boss, Booty, Wreck, Side }

        public sealed class Summary
        {
            public int Rooms, Walkways, RouteRooms, Deepest, Seed;
            public int SpawnX, SpawnY, JonX, JonY, BootyX, BootyY, StowawayX, StowawayY;
            public readonly List<int[]> RoomSpots = new List<int[]>();
            public readonly List<string> RoomNames = new List<string>();
            public readonly Dictionary<int, double> CannonAngles = new Dictionary<int, double>();
            public static int Key(int x, int y) { return x << 16 | y; }
        }

        private sealed class Placed
        {
            public DocksRoom Room;
            public Kind Kind;
            public int X, Y;
            public int Depth;
            public readonly HashSet<char> Sides = new HashSet<char>();
            public int Degree;
            public int L0 { get { return X + Room.LandX0; } }
            public int T0 { get { return Y + Room.LandY0; } }
            public int L1 { get { return X + Room.LandX1; } }
            public int T1 { get { return Y + Room.LandY1; } }
        }

        private sealed class Walkway
        {
            public Placed A, B;
            public char Side;
            public int Start;
            public readonly List<int[]> Tiles = new List<int[]>();
        }

        private sealed class Layout
        {
            public readonly List<Placed> Rooms = new List<Placed>();
            public readonly List<Walkway> Walks = new List<Walkway>();
            public readonly int[,] Claim = new int[Width, Height];
        }

        private static readonly char[] Sides = { 'N', 'S', 'W', 'E' };

        private static char Opposite(char side)
        {
            switch (side) { case 'N': return 'S'; case 'S': return 'N'; case 'W': return 'E'; default: return 'W'; }
        }

        private static bool Land(string ground)
        {
            return ground.Length > 0 && ground != VoidCell && ground != Water && ground != Dark && ground != Clean;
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
                Layout layout = Build(random);
                if (layout == null) continue;
                var map = Paint(layout, out summary);
                summary.Seed = seed;
                return map;
            }
            throw new InvalidOperationException("Deadwater Docks found no layout for seed " + seed + ".");
        }

        private static T Pick<T>(IList<T> list, Random random)
        {
            return list[random.Next(list.Count)];
        }

        private static Layout Build(Random random)
        {
            var layout = new Layout();
            var spawn = new Placed { Room = Pick(DeadwaterDocksPrefabs.Spawns, random), Kind = Kind.Spawn };
            int sw = spawn.Room.LandX1 - spawn.Room.LandX0, sh = spawn.Room.LandY1 - spawn.Room.LandY0;
            spawn.X = Edge + random.Next(Width - 2 * Edge - sw) - spawn.Room.LandX0;
            spawn.Y = Edge + random.Next(Height - 2 * Edge - sh) - spawn.Room.LandY0;
            if (!Fits(layout, spawn)) return null;
            Add(layout, spawn);

            var unused = new List<DocksRoom>(DeadwaterDocksPrefabs.Rooms);
            Placed parent = spawn;
            for (int i = 0; i < Route; i++)
            {
                Placed next = null;
                for (int tries = 0; tries < 30 && next == null; tries++)
                    next = Attach(layout, parent, Pick(unused, random), Kind.Route, random);
                if (next == null) return null;
                unused.Remove(next.Room);
                parent = next;
            }
            Placed boss = null;
            for (int tries = 0; tries < 30 && boss == null; tries++)
                boss = Attach(layout, parent, Pick(DeadwaterDocksPrefabs.Bosses, random), Kind.Boss, random);
            if (boss == null) return null;

            int side = random.Next(MinRooms, MaxRooms + 1) - 2 - Route;
            var extra = new List<KeyValuePair<DocksRoom, Kind>>
            {
                new KeyValuePair<DocksRoom, Kind>(Pick(DeadwaterDocksPrefabs.Booties, random), Kind.Booty),
                new KeyValuePair<DocksRoom, Kind>(Pick(DeadwaterDocksPrefabs.Wrecks, random), Kind.Wreck)
            };
            for (int i = 2; i < side; i++)
            {
                var room = Pick(unused, random);
                unused.Remove(room);
                extra.Add(new KeyValuePair<DocksRoom, Kind>(room, Kind.Side));
            }
            foreach (var e in extra)
            {
                Placed placed = null;
                for (int tries = 0; tries < 60 && placed == null; tries++)
                {
                    var from = Pick(layout.Rooms, random);
                    if (from.Kind == Kind.Boss || from.Kind == Kind.Booty || from.Kind == Kind.Wreck || from.Depth >= Deepest) continue;
                    placed = Attach(layout, from, e.Key, e.Value, random);
                }
                if (placed == null) return null;
            }
            return layout;
        }

        private static void Add(Layout layout, Placed room)
        {
            layout.Rooms.Add(room);
            int id = layout.Rooms.Count;
            for (int y = 0; y < room.Room.Height; y++)
                for (int x = 0; x < room.Room.Width; x++)
                    if (room.Room.Ground(x, y).Length > 0) layout.Claim[room.X + x, room.Y + y] = id;
        }

        private static bool Fits(Layout layout, Placed room)
        {
            if (room.L0 < Edge || room.T0 < Edge || room.L1 >= Width - Edge || room.T1 >= Height - Edge) return false;
            if (room.X < 0 || room.Y < 0 || room.X + room.Room.Width > Width || room.Y + room.Room.Height > Height) return false;
            foreach (var other in layout.Rooms)
            {
                int gap = Math.Max(Math.Max(other.L0 - room.L1, room.L0 - other.L1), Math.Max(other.T0 - room.T1, room.T0 - other.T1)) - 1;
                if (gap < Clearance) return false;
                if (other.Kind == Kind.Boss && NearVoid(other, room)) return false;
                if (room.Kind == Kind.Boss && NearVoid(room, other)) return false;
            }
            for (int y = 0; y < room.Room.Height; y++)
                for (int x = 0; x < room.Room.Width; x++)
                    if (room.Room.Ground(x, y).Length > 0 && layout.Claim[room.X + x, room.Y + y] != 0) return false;
            for (int y = room.T0 - 1; y <= room.T1 + 1; y++)
                for (int x = room.L0 - 1; x <= room.L1 + 1; x++)
                    if (layout.Claim[x, y] == -1) return false;
            return true;
        }

        private static bool NearVoid(Placed ship, Placed room)
        {
            int reach = (int)Math.Ceiling(CaveTo);
            for (int y = 0; y < ship.Room.Height; y++)
                for (int x = 0; x < ship.Room.Width; x++)
                {
                    if (ship.Room.Ground(x, y) != VoidCell) continue;
                    int mx = ship.X + x, my = ship.Y + y;
                    if (mx >= room.L0 - reach && mx <= room.L1 + reach && my >= room.T0 - reach && my <= room.T1 + reach) return true;
                }
            return false;
        }

        private static int Depth(DocksRoom room, char side, int line)
        {
            bool across = side == 'W' || side == 'E';
            int lo = across ? room.LandX0 : room.LandY0, hi = across ? room.LandX1 : room.LandY1;
            for (int d = 0; d <= hi - lo; d++)
            {
                int t = side == 'E' || side == 'S' ? hi - d : lo + d;
                string g = across ? room.Ground(t, line) : room.Ground(line, t);
                if (Land(g)) return d;
            }
            return -1;
        }

        private static Placed Attach(Layout layout, Placed from, DocksRoom piece, Kind kind, Random random)
        {
            if (from.Degree >= 4) return null;
            var room = new Placed { Room = piece, Kind = kind, Depth = from.Depth + 1 };
            for (int tries = 0; tries < 8; tries++)
            {
                char side = Sides[random.Next(Sides.Length)];
                char back = Opposite(side);
                if (from.Sides.Contains(side)) continue;
                int[] mine = from.Room.Doors[side], theirs = piece.Doors[back];
                if (mine.Length == 0 || theirs.Length == 0) continue;
                int sm = Middle(mine, random), st = theirs[random.Next(theirs.Length)];
                bool across = side == 'W' || side == 'E';
                int lane = (across ? from.T0 : from.L0) + sm;
                int[] lengths = kind == Kind.Boss ? DeadwaterDocksPrefabs.BossWalkLengths : DeadwaterDocksPrefabs.WalkLengths;
                int length = lengths[random.Next(lengths.Length)];
                int deepMine = 0, deepTheirs = 0;
                for (int k = 0; k < Lane; k++)
                {
                    deepMine = Math.Max(deepMine, Depth(from.Room, side, (across ? from.Room.LandY0 : from.Room.LandX0) + sm + k));
                    deepTheirs = Math.Max(deepTheirs, Depth(piece, back, (across ? piece.LandY0 : piece.LandX0) + st + k));
                }
                int gap = Math.Max(1, length - deepMine - deepTheirs);
                if (across)
                {
                    room.Y = lane - st - piece.LandY0;
                    room.X = side == 'E' ? from.L1 + 1 + gap - piece.LandX0 : from.L0 - 1 - gap - piece.LandX1;
                }
                else
                {
                    room.X = lane - st - piece.LandX0;
                    room.Y = side == 'S' ? from.T1 + 1 + gap - piece.LandY0 : from.T0 - 1 - gap - piece.LandY1;
                }
                if (!Fits(layout, room)) continue;
                var walk = Lay(layout, from, room, side, lane);
                if (walk == null) continue;
                Add(layout, room);
                layout.Walks.Add(walk);
                foreach (var t in walk.Tiles) layout.Claim[t[0], t[1]] = -1;
                from.Sides.Add(side);
                room.Sides.Add(back);
                from.Degree++;
                room.Degree++;
                return room;
            }
            return null;
        }

        private static int Middle(int[] doors, Random random)
        {
            var sorted = new List<int>(doors);
            int mid = (doors[0] + doors[doors.Length - 1]) / 2;
            sorted.Sort((a, b) => Math.Abs(a - mid).CompareTo(Math.Abs(b - mid)));
            return sorted[random.Next(Math.Min(3, sorted.Count))];
        }

        private static Walkway Lay(Layout layout, Placed a, Placed b, char side, int start)
        {
            var walk = new Walkway { A = a, B = b, Side = side, Start = start };
            bool across = side == 'W' || side == 'E';
            int step = side == 'E' || side == 'S' ? 1 : -1;
            for (int k = 0; k < Lane; k++)
            {
                int line = start + k;
                int ea = Outer(a, side, line), eb = Outer(b, Opposite(side), line);
                if (ea < 0 || eb < 0) return null;
                for (int t = ea + step; t != eb; t += step)
                {
                    int x = across ? t : line, y = across ? line : t;
                    if (x < 0 || y < 0 || x >= Width || y >= Height) return null;
                    if (layout.Claim[x, y] != 0) return null;
                    walk.Tiles.Add(new[] { x, y, k });
                }
            }
            if (walk.Tiles.Count == 0) return null;
            foreach (var t in walk.Tiles)
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int x = t[0] + dx, y = t[1] + dy;
                        if (x < 0 || y < 0 || x >= Width || y >= Height) return null;
                        int c = layout.Claim[x, y];
                        if (c == -1) return null;
                        if (c > 0)
                        {
                            var owner = layout.Rooms[c - 1];
                            if (owner != a && x >= owner.L0 && x <= owner.L1 && y >= owner.T0 && y <= owner.T1) return null;
                        }
                    }
            foreach (var other in layout.Rooms)
            {
                if (other == a) continue;
                foreach (var t in walk.Tiles)
                    if (t[0] >= other.L0 - 1 && t[0] <= other.L1 + 1 && t[1] >= other.T0 - 1 && t[1] <= other.T1 + 1) return null;
            }
            return walk;
        }

        private static int Outer(Placed room, char side, int line)
        {
            bool across = side == 'W' || side == 'E';
            int local = line - (across ? room.Y : room.X);
            if (local < 0 || local >= (across ? room.Room.Height : room.Room.Width)) return -1;
            int d = Depth(room.Room, side, local);
            if (d < 0) return -1;
            switch (side)
            {
                case 'E': return room.L1 - d;
                case 'W': return room.L0 + d;
                case 'S': return room.T1 - d;
                default: return room.T0 + d;
            }
        }

        private static JmMap Paint(Layout layout, out Summary summary)
        {
            var ground = new string[Width, Height];
            var objects = new string[Width, Height];
            var hollow = new bool[Width, Height];
            summary = new Summary { Rooms = layout.Rooms.Count, Walkways = layout.Walks.Count };
            foreach (var room in layout.Rooms)
            {
                for (int y = 0; y < room.Room.Height; y++)
                    for (int x = 0; x < room.Room.Width; x++)
                    {
                        string g = room.Room.Ground(x, y), o = room.Room.Object(x, y);
                        int mx = room.X + x, my = room.Y + y;
                        if (g == VoidCell) { hollow[mx, my] = true; continue; }
                        if (g.Length == 0) continue;
                        ground[mx, my] = g;
                        objects[mx, my] = o.Length > 0 ? o : null;
                    }
                foreach (var c in room.Room.Cannons)
                    summary.CannonAngles[Summary.Key(room.X + c[0], room.Y + c[1])] = c[2];
                summary.RoomSpots.Add(new[] { room.X + room.Room.SpotX, room.Y + room.Room.SpotY });
                summary.RoomNames.Add(room.Room.Name);
                summary.Deepest = Math.Max(summary.Deepest, room.Depth);
                if (room.Kind == Kind.Route) summary.RouteRooms++;
            }
            foreach (var walk in layout.Walks)
            {
                bool across = walk.Side == 'W' || walk.Side == 'E';
                string kind = across ? "DWD Horizontal Wood Hallway " : "DWD Vertical Wood Hallway ";
                foreach (var t in walk.Tiles)
                {
                    ground[t[0], t[1]] = kind + "LMR"[t[2]];
                    objects[t[0], t[1]] = null;
                }
                if (walk.B.Kind != Kind.Boss) continue;
                int step = walk.Side == 'E' || walk.Side == 'S' ? 1 : -1;
                foreach (int k in new[] { 0, Lane - 1 })
                {
                    int line = walk.Start + k, at = Outer(walk.B, Opposite(walk.Side), line) - step;
                    foreach (int t in new[] { at, at - step * BannerStep })
                    {
                        int x = across ? t : line, y = across ? line : t;
                        if (ground[x, y] != null && ground[x, y].StartsWith(kind)) objects[x, y] = Banner;
                    }
                }
            }

            var distance = new double[Width, Height];
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    distance[x, y] = double.MaxValue;
            int reach = (int)Math.Ceiling(CaveTo);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    if (ground[x, y] == null || !Seeds(ground, hollow, x, y)) continue;
                    for (int dy = -reach; dy <= reach; dy++)
                        for (int dx = -reach; dx <= reach; dx++)
                        {
                            int nx = x + dx, ny = y + dy;
                            if (nx < 0 || ny < 0 || nx >= Width || ny >= Height || ground[nx, ny] != null || hollow[nx, ny]) continue;
                            double d = Math.Sqrt(dx * dx + dy * dy);
                            if (d < distance[nx, ny]) distance[nx, ny] = d;
                        }
                }
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    if (ground[x, y] != null || hollow[x, y]) continue;
                    double d = distance[x, y];
                    if (d <= WaterTo) ground[x, y] = Water;
                    else if (d <= DarkTo) ground[x, y] = Dark;
                    else if (d <= CaveTo) { ground[x, y] = CaveGround; objects[x, y] = Cave; }
                }
            var close = new List<int[]>();
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    if (ground[x, y] != null) continue;
                    bool open = false;
                    for (int dy = -1; dy <= 1 && !open; dy++)
                        for (int dx = -1; dx <= 1 && !open; dx++)
                        {
                            int nx = x + dx, ny = y + dy;
                            if (nx < 0 || ny < 0 || nx >= Width || ny >= Height) continue;
                            string g = ground[nx, ny];
                            open = g == Water || g == Dark || (g != null && g.StartsWith("DWD ") && g.Contains("Hallway"));
                        }
                    if (open) close.Add(new[] { x, y });
                }
            foreach (var c in close)
            {
                ground[c[0], c[1]] = CaveGround;
                objects[c[0], c[1]] = Cave;
            }

            var map = new JmMap(Width, Height);
            int spawnX = -1, spawnY = -1;
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int i = map.Index(x, y);
                    map.Ground[i] = ground[x, y];
                    map.Object[i] = objects[x, y];
                    switch (objects[x, y])
                    {
                        case Cowardice: spawnX = x; spawnY = y; break;
                        case Jon: summary.JonX = x; summary.JonY = y; break;
                        case Booty: summary.BootyX = x; summary.BootyY = y; break;
                        case Stowaway: summary.StowawayX = x; summary.StowawayY = y; break;
                    }
                }
            summary.SpawnX = spawnX;
            summary.SpawnY = spawnY;
            map.Region[map.Index(spawnX, spawnY)] = "Spawn";
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int i = map.Index(x, y);
                    string g = map.Ground[i];
                    if ((g == "DWD Sand" || g == "DWD Dark Sand") && map.Object[i] == null &&
                        (x - spawnX) * (x - spawnX) + (y - spawnY) * (y - spawnY) >= CrabDistance * CrabDistance)
                        map.Region[i] = "Enemy";
                }
            return map;
        }

        private static bool Seeds(string[,] ground, bool[,] hollow, int x, int y)
        {
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx, ny = y + dy;
                    if (nx >= 0 && ny >= 0 && nx < Width && ny < Height && hollow[nx, ny]) return false;
                }
            return true;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
