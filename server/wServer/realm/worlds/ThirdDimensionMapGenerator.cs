using System;
using System.Collections.Generic;
using System.Globalization;
using ExaltedSanctum.Protocol;

namespace wServer.realm.worlds
{
    public static class ThirdDimensionMapGenerator
    {
        public const int Width = 256, Height = 256;
        public const int Margin = 4;
        public const int Lane = 5, Hall = 7;
        public const int BossHallOut = 6;
        public const int CronusNorth = 25;
        public const int Gap1 = 3, Gap2 = 2;
        public const int PortalBack1 = 3, PortalBack2 = 2;
        public const int Way = 4;
        public const int MinBlue = 10, MaxBlue = 14, MinRed = 8, MaxRed = 13;
        public const int BlueDepth = 4, RedDepth = 3;
        public const int MinEnds = 2, MaxEnds = 4;
        public const string Wall = "3D Invisible Wall", Void = "3D Void";
        public const string HallGround = "3D Hall", HallL = "3D Hall L", HallR = "3D Hall R", HallT = "3D Hall T", HallB = "3D Hall B";
        public const string HallAlt = "3D Hall Alt";
        public const string TreasureMark = "3D Mimic Spawner";
        public const int MaxTreasures = 2;
        public static readonly string[] SingleMarks = { "3D Green Cube", "3D Built Block" };

        public sealed class Placed
        {
            public string Name;
            public float X, Y;
        }

        public sealed class Summary
        {
            public int BlueRooms, RedRooms, Halls;
            public int SpawnX, SpawnY, CronusX, CronusY;
            public int Boss1X, Boss1Y, Boss2X, Boss2Y;
            public int Mouth1X, Mouth1Y, Mouth2X, Mouth2Y;
            public int Gate1Y, Gate2Y;
            public int Arena1Bottom, Arena2Bottom;
            public int[] Arena1Box, Arena2Box;
            public List<Placed> Objects { get; } = new List<Placed>();
            public List<int[]> RoomSpots { get; } = new List<int[]>();
            public List<string> RoomNames { get; } = new List<string>();
            public List<int> RoomHalls { get; } = new List<int>();
            public List<int> RoomDepths { get; } = new List<int>();
            public List<string> WayBlue { get; } = new List<string>();
            public List<string> WayRed { get; } = new List<string>();
            public Dictionary<string, int> EnemyCounts { get; } = new Dictionary<string, int>();
        }

        private sealed class Room
        {
            public ThirdDimensionPrefabs.Prefab Prefab;
            public int X, Y, Depth;
            public bool Red;
            public readonly HashSet<string> Used = new HashSet<string>();
            public int W { get { return Prefab.Width; } }
            public int H { get { return Prefab.Height; } }
            public int SpotX { get { return X + Prefab.SpotX; } }
            public int SpotY { get { return Y + Prefab.SpotY; } }
        }

        private struct Rect
        {
            public int X0, Y0, X1, Y1;
            public bool Hits(Rect o, int gap) { return X0 - gap <= o.X1 && o.X0 <= X1 + gap && Y0 - gap <= o.Y1 && o.Y0 <= Y1 + gap; }
        }

        private sealed class HallRun
        {
            public int X0, Y0, X1, Y1;
            public bool Vertical;
        }

        private sealed class Layout
        {
            public readonly List<Room> Rooms = new List<Room>();
            public readonly List<HallRun> Halls = new List<HallRun>();
            public readonly List<Rect> Taken = new List<Rect>();
            public readonly HashSet<ThirdDimensionPrefabs.Prefab> UsedCopies = new HashSet<ThirdDimensionPrefabs.Prefab>();
            public Room Spawn, Cronus, Arena1, Arena2, Approach1, Approach2;
            public readonly List<Room> WayBlue = new List<Room>(), WayRed = new List<Room>();
        }

        public static JmMap Generate(int seed)
        {
            Summary summary;
            return Generate(seed, out summary);
        }

        public static JmMap Generate(int seed, out Summary summary)
        {
            for (int attempt = 0; attempt < 600; attempt++)
            {
                var random = new Random(unchecked(seed + attempt * 7919));
                Layout layout = BuildLayout(random);
                if (layout != null) return Paint(layout, out summary);
            }
            throw new InvalidOperationException("The Third Dimension found no layout for seed " + seed + ".");
        }

        private static char Opposite(char side)
        {
            switch (side) { case 'N': return 'S'; case 'S': return 'N'; case 'W': return 'E'; default: return 'W'; }
        }

        private static IEnumerable<KeyValuePair<char, int>> Doors(ThirdDimensionPrefabs.Prefab p)
        {
            foreach (string d in p.Doors)
                yield return new KeyValuePair<char, int>(d[0], int.Parse(d.Substring(1), CultureInfo.InvariantCulture));
        }

        private static Rect Box(Room r) { return new Rect { X0 = r.X, Y0 = r.Y, X1 = r.X + r.W - 1, Y1 = r.Y + r.H - 1 }; }

        private static bool Inside(Room r)
        {
            return r.X >= Margin && r.Y >= Margin && r.X + r.W <= Width - Margin && r.Y + r.H <= Height - Margin;
        }

        private static bool Fits(Layout layout, Rect box, Rect hall, Room from)
        {
            Rect fromBox = Box(from);
            foreach (Rect t in layout.Taken)
            {
                if (t.Hits(box, 3)) return false;
                bool isFrom = t.X0 == fromBox.X0 && t.Y0 == fromBox.Y0 && t.X1 == fromBox.X1 && t.Y1 == fromBox.Y1;
                if (!isFrom && t.Hits(hall, 1)) return false;
            }
            return true;
        }

        private static Room Attach(Layout layout, Room from, char side, int offset, ThirdDimensionPrefabs.Prefab prefab, Random random)
        {
            var options = new List<int>();
            foreach (var d in Doors(prefab))
                if (d.Key == Opposite(side)) options.Add(d.Value);
            if (options.Count == 0) return null;
            int b = options[random.Next(options.Count)];
            var room = new Room { Prefab = prefab, Red = from.Red, Depth = from.Depth + 1 };
            HallRun hall;
            switch (side)
            {
                case 'N':
                    room.X = from.X + offset - b; room.Y = from.Y - Hall - prefab.Height;
                    hall = new HallRun { X0 = from.X + offset - 2, X1 = from.X + offset + 2, Y0 = from.Y - Hall, Y1 = from.Y - 1, Vertical = true };
                    break;
                case 'S':
                    room.X = from.X + offset - b; room.Y = from.Y + from.H + Hall;
                    hall = new HallRun { X0 = from.X + offset - 2, X1 = from.X + offset + 2, Y0 = from.Y + from.H, Y1 = from.Y + from.H + Hall - 1, Vertical = true };
                    break;
                case 'W':
                    room.Y = from.Y + offset - b; room.X = from.X - Hall - prefab.Width;
                    hall = new HallRun { Y0 = from.Y + offset - 2, Y1 = from.Y + offset + 2, X0 = from.X - Hall, X1 = from.X - 1, Vertical = false };
                    break;
                default:
                    room.Y = from.Y + offset - b; room.X = from.X + from.W + Hall;
                    hall = new HallRun { Y0 = from.Y + offset - 2, Y1 = from.Y + offset + 2, X0 = from.X + from.W, X1 = from.X + from.W + Hall - 1, Vertical = false };
                    break;
            }
            if (!Inside(room)) return null;
            var hallRect = new Rect { X0 = hall.X0, Y0 = hall.Y0, X1 = hall.X1, Y1 = hall.Y1 };
            if (!Fits(layout, Box(room), hallRect, from)) return null;
            from.Used.Add(side + offset.ToString(CultureInfo.InvariantCulture));
            room.Used.Add(Opposite(side) + b.ToString(CultureInfo.InvariantCulture));
            layout.Rooms.Add(room);
            layout.Halls.Add(hall);
            layout.Taken.Add(Box(room));
            layout.Taken.Add(hallRect);
            layout.UsedCopies.Add(prefab);
            return room;
        }

        private static List<KeyValuePair<char, int>> FreeDoors(Room room, char? only = null)
        {
            var sides = new HashSet<char>();
            foreach (string u in room.Used) sides.Add(u[0]);
            var free = new List<KeyValuePair<char, int>>();
            foreach (var d in Doors(room.Prefab))
                if (!sides.Contains(d.Key) && (only == null || d.Key == only)) free.Add(d);
            return free;
        }

        private static List<ThirdDimensionPrefabs.Prefab> Pool(Layout layout, bool red, params ThirdDimensionPrefabs.Role[] roles)
        {
            var had = layout.Rooms.FindAll(r => r.Red == red);
            bool full = had.FindAll(r => IsTreasure(r.Prefab)).Count >= MaxTreasures;
            var pool = new List<ThirdDimensionPrefabs.Prefab>();
            foreach (var p in ThirdDimensionPrefabs.Rooms)
            {
                if (p.Red != red || Array.IndexOf(roles, p.Role) < 0 || layout.UsedCopies.Contains(p) || full && IsTreasure(p)) continue;
                if (Array.Exists(SingleMarks, m => Has(p, m) && had.Exists(r => Has(r.Prefab, m)))) continue;
                pool.Add(p);
            }
            return pool;
        }

        public static bool Has(ThirdDimensionPrefabs.Prefab p, string name)
        {
            return Array.Exists(p.Roster, e => e.StartsWith(name + ",", StringComparison.Ordinal));
        }

        public static bool IsTreasure(ThirdDimensionPrefabs.Prefab p)
        {
            return Has(p, TreasureMark);
        }

        private static void Shuffle<T>(List<T> list, Random random)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                T t = list[i]; list[i] = list[j]; list[j] = t;
            }
        }

        private static Room Grow(Layout layout, Room from, List<ThirdDimensionPrefabs.Prefab> candidates, Random random, Func<ThirdDimensionPrefabs.Prefab, char, bool> ok = null)
        {
            var doors = FreeDoors(from);
            Shuffle(doors, random);
            Shuffle(candidates, random);
            foreach (var d in doors)
                foreach (var p in candidates)
                {
                    if (ok != null && !ok(p, d.Key)) continue;
                    Room r = Attach(layout, from, d.Key, d.Value, p, random);
                    if (r != null) return r;
                }
            return null;
        }

        private static bool HasDoor(ThirdDimensionPrefabs.Prefab p, char side)
        {
            foreach (var d in Doors(p)) if (d.Key == side) return true;
            return false;
        }

        private static int DoorCount(ThirdDimensionPrefabs.Prefab p)
        {
            var sides = new HashSet<char>();
            foreach (var d in Doors(p)) sides.Add(d.Key);
            return sides.Count;
        }

        private static Layout BuildLayout(Random random)
        {
            var layout = new Layout();
            var a1p = ThirdDimensionPrefabs.Arenas1[random.Next(ThirdDimensionPrefabs.Arenas1.Length)];
            var a1 = new Room { Prefab = a1p };
            a1.X = Width / 2 - a1.W / 2 + random.Next(-60, 61);
            a1.Y = Height / 2 - a1.H / 2 + random.Next(-30, 31);
            var cp = ThirdDimensionPrefabs.CronusSpawns[random.Next(ThirdDimensionPrefabs.CronusSpawns.Length)];
            var cronus = new Room { Prefab = cp, Red = true };
            cronus.X = a1.SpotX - cp.SpotX;
            cronus.Y = a1.SpotY - CronusNorth - cp.SpotY;
            if (!Inside(a1) || !Inside(cronus)) return null;
            layout.Arena1 = a1;
            layout.Cronus = cronus;
            layout.Rooms.Add(a1);
            layout.Rooms.Add(cronus);
            layout.Taken.Add(Box(a1));
            layout.Taken.Add(Box(cronus));
            int mouth1 = a1.X + DoorOffset(a1p, 'S');

            var approachCandidates = Pool(layout, false, ThirdDimensionPrefabs.Role.Mid).FindAll(p => HasDoor(p, 'N') && DoorCount(p) >= 2);
            Shuffle(approachCandidates, random);
            Room approach = null;
            foreach (var p in approachCandidates)
            {
                foreach (var d in Doors(p))
                {
                    if (d.Key != 'N') continue;
                    var r = new Room { Prefab = p, X = mouth1 - d.Value, Y = a1.Y + a1.H + BossHallOut, Depth = 0 };
                    var hall = new Rect { X0 = mouth1 - 2, X1 = mouth1 + 2, Y0 = a1.Y + a1.H, Y1 = r.Y - 1 };
                    if (!Inside(r) || !Fits(layout, Box(r), hall, a1)) continue;
                    r.Used.Add("N" + d.Value.ToString(CultureInfo.InvariantCulture));
                    approach = r;
                    break;
                }
                if (approach != null) break;
            }
            if (approach == null) return null;
            layout.Rooms.Add(approach);
            layout.Taken.Add(Box(approach));
            layout.Taken.Add(new Rect { X0 = mouth1 - 2, X1 = mouth1 + 2, Y0 = a1.Y + a1.H, Y1 = approach.Y - 1 });
            layout.UsedCopies.Add(approach.Prefab);
            layout.Approach1 = approach;
            var blueWay = new List<Room> { approach };
            Room at = approach;
            for (int i = 1; i < Way; i++)
            {
                at = Grow(layout, at, Pool(layout, false, WayRole(Way - i)), random, (p, side) => DoorCount(p) >= 2);
                if (at == null) return null;
                blueWay.Add(at);
            }
            Room spawn = Grow(layout, at, new List<ThirdDimensionPrefabs.Prefab>(ThirdDimensionPrefabs.Spawns), random);
            if (spawn == null) return null;
            layout.Spawn = spawn;
            blueWay.Add(spawn);
            blueWay.Reverse();
            layout.WayBlue.AddRange(blueWay);

            var redWay = new List<Room>();
            at = cronus;
            for (int i = 1; i < Way; i++)
            {
                at = Grow(layout, at, Pool(layout, true, WayRole(i)), random, (p, side) => DoorCount(p) >= 2);
                if (at == null) return null;
                redWay.Add(at);
            }
            var a2p = ThirdDimensionPrefabs.Arenas2[random.Next(ThirdDimensionPrefabs.Arenas2.Length)];
            int a2Door = DoorOffset(a2p, 'S');
            Room approach2 = null, a2 = null;
            var pool2 = Pool(layout, true, ThirdDimensionPrefabs.Role.Mid).FindAll(p => HasDoor(p, 'N') && DoorCount(p) >= 2);
            Shuffle(pool2, random);
            foreach (var p in pool2)
            {
                Room r = null;
                string key = null;
                var doors = FreeDoors(at);
                Shuffle(doors, random);
                foreach (var d in doors)
                {
                    if (d.Key == 'S') continue;
                    r = Attach(layout, at, d.Key, d.Value, p, random);
                    if (r != null) { key = d.Key + d.Value.ToString(CultureInfo.InvariantCulture); break; }
                }
                if (r == null) continue;
                var north = FreeDoors(r, 'N');
                if (north.Count == 0) { Undo(layout, at, r, key); continue; }
                int n = north[random.Next(north.Count)].Value;
                var arena = new Room { Prefab = a2p, Red = true };
                arena.X = r.X + n - a2Door;
                arena.Y = r.Y - BossHallOut - a2p.Height;
                var hall = new Rect { X0 = r.X + n - 2, X1 = r.X + n + 2, Y0 = arena.Y + arena.H, Y1 = r.Y - 1 };
                if (!Inside(arena) || !Fits(layout, Box(arena), hall, r)) { Undo(layout, at, r, key); continue; }
                r.Used.Add("N" + n.ToString(CultureInfo.InvariantCulture));
                approach2 = r;
                a2 = arena;
                layout.Rooms.Add(arena);
                layout.Taken.Add(Box(arena));
                layout.Taken.Add(hall);
                break;
            }
            if (approach2 == null) return null;
            redWay.Add(approach2);
            layout.Approach2 = approach2;
            layout.Arena2 = a2;
            layout.WayRed.Add(cronus);
            layout.WayRed.AddRange(redWay);
            foreach (Room r in layout.WayBlue) r.Depth = 0;
            foreach (Room r in layout.WayRed) r.Depth = 0;

            return Branches(layout, false, random) && Branches(layout, true, random) ? layout : null;
        }

        private static void Undo(Layout layout, Room from, Room r, string key)
        {
            layout.Rooms.Remove(r);
            layout.Halls.RemoveAt(layout.Halls.Count - 1);
            layout.Taken.RemoveAt(layout.Taken.Count - 1);
            layout.Taken.RemoveAt(layout.Taken.Count - 1);
            layout.UsedCopies.Remove(r.Prefab);
            from.Used.Remove(key);
        }

        private static int DoorOffset(ThirdDimensionPrefabs.Prefab p, char side)
        {
            foreach (var d in Doors(p)) if (d.Key == side) return d.Value;
            throw new InvalidOperationException(p.Name + " has no " + side + " door");
        }

        public static ThirdDimensionPrefabs.Role WayRole(int n)
        {
            return n == 1 ? ThirdDimensionPrefabs.Role.Small : n == 3 ? ThirdDimensionPrefabs.Role.Big : ThirdDimensionPrefabs.Role.Mid;
        }

        private static bool Branches(Layout layout, bool red, Random random)
        {
            int draw = random.Next(11), ends = draw == 0 ? MinEnds : draw == 1 ? MaxEnds : 3;
            for (int i = 0; i < ends; i++)
            {
                bool placed = false;
                for (int tries = 0; tries < 12 && !placed; tries++)
                {
                    var hosts = layout.Rooms.FindAll(r => r.Red == red && r.Prefab.Kind == ThirdDimensionPrefabs.Kind.Room
                        && (r.Depth == 0 || r.Prefab.Role == ThirdDimensionPrefabs.Role.Branch) && FreeDoors(r).Count > 0);
                    if (hosts.Count == 0) return false;
                    Room host = hosts[random.Next(hosts.Count)];
                    int d = random.Next(red ? 30 : 32), depth = d < 18 ? 2 : d < 30 ? 3 : 4;
                    placed = depth > host.Depth && Chain(layout, host, depth, random);
                }
                if (!placed) return false;
            }
            int rooms = layout.Rooms.FindAll(r => r.Red == red && r.Prefab.Kind == ThirdDimensionPrefabs.Kind.Room).Count;
            return rooms >= (red ? MinRed : MinBlue) && rooms <= (red ? MaxRed : MaxBlue);
        }

        private static bool Chain(Layout layout, Room host, int depth, Random random)
        {
            bool end = host.Depth + 1 == depth;
            var candidates = end ? Pool(layout, host.Red, ThirdDimensionPrefabs.Role.Leaf)
                : Pool(layout, host.Red, ThirdDimensionPrefabs.Role.Small, ThirdDimensionPrefabs.Role.Branch).FindAll(p => DoorCount(p) >= 2);
            Shuffle(candidates, random);
            var doors = FreeDoors(host);
            Shuffle(doors, random);
            int placed = 0;
            foreach (var d in doors)
                foreach (var p in candidates)
                {
                    Room r = Attach(layout, host, d.Key, d.Value, p, random);
                    if (r == null) continue;
                    if (end || Chain(layout, r, depth, random)) return true;
                    Undo(layout, host, r, d.Key + d.Value.ToString(CultureInfo.InvariantCulture));
                    if (++placed >= 4) return false;
                }
            return false;
        }

        private static JmMap Paint(Layout layout, out Summary summary)
        {
            var ground = new string[Width, Height];
            var objects = new string[Width, Height];
            summary = new Summary { Halls = layout.Halls.Count + 2 };
            var order = new List<Room> { layout.Arena1, layout.Arena2 };
            foreach (Room r in layout.Rooms) if (r != layout.Arena1 && r != layout.Arena2) order.Add(r);
            foreach (Room room in order)
            {
                for (int y = 0; y < room.H; y++)
                    for (int x = 0; x < room.W; x++)
                    {
                        string[] c = room.Prefab.Cell(x, y).Split('|');
                        if (c[0].Length == 0 && c[1].Length == 0) continue;
                        int mx = room.X + x, my = room.Y + y;
                        if (c[0].Length > 0) ground[mx, my] = c[0];
                        objects[mx, my] = c[1].Length > 0 ? c[1] : null;
                    }
                foreach (string e in room.Prefab.Roster)
                {
                    string[] p = e.Split(',');
                    var o = new Placed
                    {
                        Name = p[0],
                        X = room.X + float.Parse(p[1], CultureInfo.InvariantCulture),
                        Y = room.Y + float.Parse(p[2], CultureInfo.InvariantCulture)
                    };
                    summary.Objects.Add(o);
                    int n;
                    summary.EnemyCounts.TryGetValue(o.Name, out n);
                    summary.EnemyCounts[o.Name] = n + 1;
                }
                if (room.Prefab.Kind == ThirdDimensionPrefabs.Kind.Room)
                {
                    if (room.Red) summary.RedRooms++; else summary.BlueRooms++;
                }
                summary.RoomSpots.Add(new[] { room.X + room.W / 2, room.Y + room.H / 2 });
                summary.RoomNames.Add(room.Prefab.Name);
                summary.RoomHalls.Add(room.Used.Count);
                summary.RoomDepths.Add(room.Depth);
            }
            foreach (HallRun h in layout.Halls) PaintHall(ground, objects, h);
            summary.Mouth1X = layout.Arena1.X + DoorOffset(layout.Arena1.Prefab, 'S');
            summary.Mouth2X = layout.Arena2.X + DoorOffset(layout.Arena2.Prefab, 'S');
            summary.Arena1Bottom = BossHall(ground, objects, summary.Mouth1X, layout.Approach1.Y - 1);
            summary.Arena2Bottom = BossHall(ground, objects, summary.Mouth2X, layout.Approach2.Y - 1);
            summary.Mouth1Y = summary.Arena1Bottom + 1;
            summary.Mouth2Y = summary.Arena2Bottom + 1;
            summary.Gate1Y = summary.Mouth1Y + Gap1;
            summary.Gate2Y = summary.Mouth2Y + Gap2;
            for (int x = summary.Mouth1X - 1; x <= summary.Mouth1X + 1; x++)
            {
                ground[x, summary.Gate1Y - 1] = HallAlt;
                ground[x, summary.Gate1Y + 1] = HallAlt;
            }

            for (int y = 1; y < Height - 1; y++)
                for (int x = 1; x < Width - 1; x++)
                {
                    if (ground[x, y] != null) continue;
                    bool near = false;
                    for (int dy = -1; dy <= 1 && !near; dy++)
                        for (int dx = -1; dx <= 1 && !near; dx++)
                            if (ground[x + dx, y + dy] != null) near = true;
                    if (near) objects[x, y] = Wall;
                }

            var map = new JmMap(Width, Height);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int index = map.Index(x, y);
                    map.Ground[index] = ground[x, y];
                    map.Object[index] = objects[x, y];
                }
            Room s = layout.Spawn;
            summary.SpawnX = s.SpotX;
            summary.SpawnY = s.SpotY;
            map.Region[map.Index(s.SpotX, s.SpotY)] = "Spawn";
            summary.CronusX = layout.Cronus.SpotX;
            summary.CronusY = layout.Cronus.SpotY;
            summary.Boss1X = layout.Arena1.SpotX;
            summary.Boss1Y = layout.Arena1.SpotY;
            summary.Boss2X = layout.Arena2.SpotX;
            summary.Boss2Y = layout.Arena2.SpotY;
            summary.Arena1Box = new[] { layout.Arena1.X, layout.Arena1.Y, layout.Arena1.X + layout.Arena1.W - 1, layout.Arena1.Y + layout.Arena1.H - 1 };
            summary.Arena2Box = new[] { layout.Arena2.X, layout.Arena2.Y, layout.Arena2.X + layout.Arena2.W - 1, layout.Arena2.Y + layout.Arena2.H - 1 };
            foreach (Room r in layout.WayBlue) summary.WayBlue.Add(r.Prefab.Name);
            foreach (Room r in layout.WayRed) summary.WayRed.Add(r.Prefab.Name);
            return map;
        }

        private static void PaintHall(string[,] ground, string[,] objects, HallRun h)
        {
            for (int y = h.Y0; y <= h.Y1; y++)
                for (int x = h.X0; x <= h.X1; x++)
                {
                    string g = HallGround;
                    if (h.Vertical) { if (x == h.X0) g = HallL; else if (x == h.X1) g = HallR; }
                    else { if (y == h.Y0) g = HallT; else if (y == h.Y1) g = HallB; }
                    ground[x, y] = g;
                    objects[x, y] = null;
                }
        }

        private static int BossHall(string[,] ground, string[,] objects, int x, int y)
        {
            int top = y;
            while (top > 0 && (ground[x, top - 1] == null || ground[x, top - 1] == Void)) top--;
            PaintHall(ground, objects, new HallRun { X0 = x - 2, X1 = x + 2, Y0 = top, Y1 = y, Vertical = true });
            return top - 1;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
