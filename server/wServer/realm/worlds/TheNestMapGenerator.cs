using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;

namespace wServer.realm.worlds
{
    public static class TheNestMapGenerator
    {
        public const int Width = 256, Height = 256;
        public const int WayRooms = 5;
        public const string HallFloor = "EH Fake Floor", DarkFloor = "EH Left Dark Floor", Floor = "EH Floor";
        public const string SealFloor = "EH Secret Floor", Seal = "EH Destructible Wall", SealEnd = "EH Fake Wall";
        public const string Boss = "EH King Bee", Portal = "Portal of Cowardice", Keeper = "EH Beekeeper";
        public const string LabSeal = "EH Fake Destructible Wall";
        private const int Branches = 3, BranchDepth = 2;
        public const int NeckColumns = 6, HardColumns = 14;

        public sealed class Summary
        {
            public int Rooms, Halls, Enemies;
            public int SpawnX, SpawnY, BossX, BossY, KeeperX = -1, KeeperY = -1;
            public string WayOut;
            public List<int> BranchDepths { get; } = new List<int>();
            public List<string> RoomNames { get; } = new List<string>();
            public List<int[]> RoomSpots { get; } = new List<int[]>();
            public List<int[]> LabSeals { get; } = new List<int[]>();
            public List<int[]> SpawnSeals { get; } = new List<int[]>();
            public List<List<int[]>> SealRows { get; } = new List<List<int[]>>();
            public List<List<int[]>> SealEnds { get; } = new List<List<int[]>>();
            public List<int[]> LabMouth { get; } = new List<int[]>();
            public List<int[]> BossRing { get; } = new List<int[]>();
            public List<int[]> Hives { get; } = new List<int[]>();
            public List<string> HiveNames { get; } = new List<string>();
            public List<int[]> Bridge { get; } = new List<int[]>();
            public int[] BossBox;
            public int BridgeLane;
            public int WayRooms;
            public int[] LabBox;
            public Dictionary<string, int> EnemyCounts { get; } = new Dictionary<string, int>();
        }

        private sealed class Room
        {
            public TheNestPrefabs.Piece Piece;
            public TheNestPrefabs.Copy Copy;
            public int X, Y;
            public readonly List<string> Open = new List<string>();
            public int FloorX0 { get { return X + TheNestPrefabs.Margin; } }
            public int FloorY0 { get { return Y + TheNestPrefabs.Margin; } }
            public int FloorX1 { get { return X + Piece.Width - TheNestPrefabs.Margin - 1; } }
            public int FloorY1 { get { return Y + Piece.Height - TheNestPrefabs.Margin - 1; } }
        }

        private sealed class Hall
        {
            public Room From, To;
            public char Side;
            public int Lane;
            public int Start, End;
            public bool Sealed;
        }

        private sealed class Plan
        {
            public readonly List<Room> Rooms = new List<Room>();
            public readonly List<Hall> Halls = new List<Hall>();
            public Room Spawn, BossRoom, Lab;
            public readonly List<Room> Way = new List<Room>();
            public readonly List<int> Depths = new List<int>();
            public char WayOut;
        }

        public static JmMap Generate(int seed)
        {
            Summary summary;
            return Generate(seed, out summary);
        }

        public static JmMap Generate(int seed, out Summary summary)
        {
            for (int attempt = 0; attempt < 500; attempt++)
            {
                var random = new Random(unchecked(seed + attempt * 7919));
                Plan plan = Lay(random);
                if (plan != null) return Paint(plan, random, out summary);
            }
            throw new InvalidOperationException("The Nest found no layout for seed " + seed + ".");
        }

        private static TheNestPrefabs.Piece[] Of(TheNestPrefabs.Kind kind)
        {
            return Array.FindAll(TheNestPrefabs.All, p => p.Kind == kind);
        }

        private static char Opposite(char side)
        {
            return side == 'N' ? 'S' : side == 'S' ? 'N' : side == 'W' ? 'E' : 'W';
        }

        private static int Offset(string slot) { return int.Parse(slot.Substring(1)); }

        private static int FloorW(TheNestPrefabs.Piece p) { return p.Width - 2 * TheNestPrefabs.Margin; }
        private static int FloorH(TheNestPrefabs.Piece p) { return p.Height - 2 * TheNestPrefabs.Margin; }

        private static List<string> Free(Room r)
        {
            return new List<string>(Array.FindAll(r.Piece.Doors, d => !r.Open.Contains(d)));
        }

        private static Plan Lay(Random random)
        {
            var plan = new Plan();
            var spawnPiece = Of(TheNestPrefabs.Kind.Spawn)[0];
            var spawnCopy = spawnPiece.Copies[random.Next(spawnPiece.Copies.Length)];
            plan.Spawn = new Room { Piece = spawnPiece, Copy = spawnCopy, X = spawnCopy.CaptureX, Y = spawnCopy.CaptureY };
            plan.Rooms.Add(plan.Spawn);
            var plain = Of(TheNestPrefabs.Kind.Room);

            plan.WayOut = random.Next(2) == 0 ? 'N' : 'S';
            string exit = Array.Find(spawnPiece.Doors, d => d[0] == plan.WayOut);
            Room at = plan.Spawn;
            for (int i = 0; i < WayRooms; i++)
            {
                bool last = i == WayRooms - 1;
                Room next = null;
                for (int tries = 0; tries < 40 && next == null; tries++)
                {
                    var piece = plain[random.Next(plain.Length)];
                    var entries = Array.FindAll(piece.Doors, d => d[0] == Opposite(exit[0]));
                    if (entries.Length == 0) continue;
                    string entry = entries[random.Next(entries.Length)];
                    var onward = Array.FindAll(piece.Doors, d => d != entry && (!last || d[0] == 'W'));
                    if (onward.Length == 0) continue;
                    next = Attach(plan, at, exit, piece, entry, random);
                    if (next != null)
                    {
                        exit = onward[random.Next(onward.Length)];
                        plan.Way.Add(next);
                    }
                }
                if (next == null) return null;
                at = next;
            }
            var bossPiece = Of(TheNestPrefabs.Kind.Boss)[0];
            plan.BossRoom = Attach(plan, at, exit, bossPiece, Array.Find(bossPiece.Doors, d => d[0] == 'E'), random);
            if (plan.BossRoom == null) return null;

            int labBranch = random.Next(Branches);
            var starts = new List<Room> { plan.Spawn };
            for (int b = 0; b < Branches; b++)
            {
                Room from = b == 0 ? plan.Spawn : null;
                string door = b == 0 ? Free(plan.Spawn)[0] : null;
                if (b > 0)
                {
                    var candidates = plan.Way.FindAll(r => Free(r).Count > 0 && !starts.Contains(r));
                    if (candidates.Count == 0) return null;
                    from = candidates[random.Next(candidates.Count)];
                    var free = Free(from);
                    door = free[random.Next(free.Count)];
                    starts.Add(from);
                }
                int depth = Branch(plan, from, door, BranchDepth, b == labBranch, random);
                if (depth < 0) return null;
                plan.Depths.Add(depth);
            }
            return plan.Lab == null ? null : plan;
        }

        private static int Branch(Plan plan, Room from, string door, int depth, bool lab, Random random)
        {
            Room at = from;
            string exit = door;
            var plain = Of(TheNestPrefabs.Kind.Room);
            for (int d = 0; d < depth; d++)
            {
                bool end = d == depth - 1;
                var pool = end && lab ? Of(TheNestPrefabs.Kind.Secret) : plain;
                Room next = null;
                string onward = null;
                for (int tries = 0; tries < 40 && next == null; tries++)
                {
                    var piece = pool[random.Next(pool.Length)];
                    var entries = Array.FindAll(piece.Doors, x => x[0] == Opposite(exit[0]));
                    if (entries.Length == 0) continue;
                    string entry = entries[random.Next(entries.Length)];
                    var others = Array.FindAll(piece.Doors, x => x != entry);
                    if (!end && others.Length == 0) continue;
                    next = Attach(plan, at, exit, piece, entry, random);
                    if (next != null && !end) onward = others[random.Next(others.Length)];
                }
                if (next == null) return d == 0 ? -1 : (lab ? -1 : d);
                if (end && lab) plan.Lab = next;
                at = next;
                exit = onward;
            }
            return depth;
        }

        private static Room Attach(Plan plan, Room from, string exit, TheNestPrefabs.Piece piece, string entry, Random random)
        {
            char side = exit[0];
            int length = TheNestPrefabs.Hall + (from == plan.Spawn ? 1 : 0);
            var copy = piece.Copies[random.Next(piece.Copies.Length)];
            var room = new Room { Piece = piece, Copy = copy };
            int lane;
            int start, end;
            if (side == 'N' || side == 'S')
            {
                lane = from.FloorX0 + Offset(exit);
                room.X = lane - Offset(entry) - TheNestPrefabs.Margin;
                if (side == 'N')
                {
                    end = from.FloorY0 - 1;
                    start = end - length + 1;
                    room.Y = start - 1 - FloorH(piece) + 1 - TheNestPrefabs.Margin;
                }
                else
                {
                    start = from.FloorY1 + 1;
                    end = start + length - 1;
                    room.Y = end + 1 - TheNestPrefabs.Margin;
                }
            }
            else
            {
                lane = from.FloorY0 + Offset(exit);
                room.Y = lane - Offset(entry) - TheNestPrefabs.Margin;
                if (side == 'W')
                {
                    end = from.FloorX0 - 1;
                    start = end - length + 1;
                    room.X = start - 1 - FloorW(piece) + 1 - TheNestPrefabs.Margin;
                }
                else
                {
                    start = from.FloorX1 + 1;
                    end = start + length - 1;
                    room.X = end + 1 - TheNestPrefabs.Margin;
                }
            }
            if (room.X < 2 || room.Y < 2 || room.X + piece.Width > Width - 2 || room.Y + piece.Height > Height - 2) return null;
            var hall = new Hall { From = from, To = room, Side = side, Lane = lane, Start = start, End = end, Sealed = from == plan.Spawn };
            int[] box = { room.X, room.Y, room.X + piece.Width - 1, room.Y + piece.Height - 1 };
            int[] hb = HallBox(hall);
            foreach (var r in plan.Rooms)
            {
                if (Touch(box, new[] { r.X, r.Y, r.X + r.Piece.Width - 1, r.Y + r.Piece.Height - 1 }, 1)) return null;
                if (r != from && Touch(hb, new[] { r.X, r.Y, r.X + r.Piece.Width - 1, r.Y + r.Piece.Height - 1 }, 1)) return null;
            }
            foreach (var h in plan.Halls)
            {
                int[] other = HallBox(h);
                if (Touch(box, other, 1) || Touch(hb, other, 1)) return null;
            }
            from.Open.Add(exit);
            room.Open.Add(entry);
            plan.Rooms.Add(room);
            plan.Halls.Add(hall);
            return room;
        }

        private static int[] HallBox(Hall h)
        {
            return h.Side == 'N' || h.Side == 'S'
                ? new[] { h.Lane - 1, h.Start, h.Lane + TheNestPrefabs.Lane, h.End }
                : new[] { h.Start, h.Lane - 1, h.End, h.Lane + TheNestPrefabs.Lane };
        }

        private static bool Touch(int[] a, int[] b, int gap)
        {
            return a[0] - gap <= b[2] && b[0] - gap <= a[2] && a[1] - gap <= b[3] && b[1] - gap <= a[3];
        }

        private static string Pick(Random random, KeyValuePair<string, double>[] shares)
        {
            double roll = random.NextDouble();
            foreach (var kv in shares)
            {
                if (roll < kv.Value) return kv.Key;
                roll -= kv.Value;
            }
            return shares[0].Key;
        }

        private static JmMap Paint(Plan plan, Random random, out Summary summary)
        {
            var map = new JmMap(Width, Height);
            summary = new Summary { Rooms = plan.Rooms.Count, Halls = plan.Halls.Count, WayOut = plan.WayOut.ToString() };
            summary.BranchDepths.AddRange(plan.Depths);
            summary.WayRooms = plan.Way.Count;
            var s = summary;
            foreach (var r in plan.Rooms)
            {
                var rows = r.Copy.Rows;
                for (int y = 0; y < rows.Length; y++)
                    for (int x = 0; x < r.Piece.Width; x++)
                    {
                        string g = TheNestPrefabs.Grounds[TheNestPrefabs.Alphabet.IndexOf(rows[y][2 * x])];
                        string o = TheNestPrefabs.Objects[TheNestPrefabs.Alphabet.IndexOf(rows[y][2 * x + 1])];
                        int i = map.Index(r.X + x, r.Y + y);
                        if (g != null) map.Ground[i] = g;
                        if (o != null && map.Object[i] == null) map.Object[i] = o;
                        if (o == LabSeal) s.LabSeals.Add(new[] { r.X + x, r.Y + y });
                        if (o == SealEnd && r == plan.Lab) s.LabMouth.Add(new[] { r.X + x, r.Y + y });
                        if (o == "EH Fake Partial Floor" && r == plan.BossRoom) s.BossRing.Add(new[] { r.X + x, r.Y + y });
                    }
                s.RoomNames.Add(r.Copy.Name);
                s.RoomSpots.Add(new[] { (r.FloorX0 + r.FloorX1) / 2, (r.FloorY0 + r.FloorY1) / 2 });
                foreach (var t in r.Copy.Things)
                {
                    int x = r.X + (int)Math.Floor(t.X), y = r.Y + (int)Math.Floor(t.Y);
                    if (t.Name == Keeper) { s.KeeperX = x; s.KeeperY = y; continue; }
                    if (t.Name.StartsWith("EH Queen ") && t.Name.EndsWith(" Hive")) { s.Hives.Add(new[] { x, y }); s.HiveNames.Add(t.Name); continue; }
                    int i = map.Index(x, y);
                    if (map.Ground[i] == null || map.Object[i] != null) continue;
                    map.Object[i] = t.Name;
                    if (t.Name == Portal)
                    {
                        s.SpawnX = x;
                        s.SpawnY = y;
                    }
                    else if (t.Name == Boss)
                    {
                        s.BossX = x;
                        s.BossY = y;
                        s.BossBox = new[] { r.FloorX0, r.FloorY0, r.FloorX1, r.FloorY1 };
                    }
                    else Count(s, t.Name);
                }
                if (r == plan.Lab)
                {
                    int x0 = int.MaxValue, y0 = int.MaxValue, x1 = -1, y1 = -1;
                    for (int y = r.Y; y < r.Y + r.Piece.Height; y++)
                        for (int x = r.X; x < r.X + r.Piece.Width; x++)
                            if (map.Ground[map.Index(x, y)] == "EH S Floor")
                            {
                                x0 = Math.Min(x0, x); y0 = Math.Min(y0, y); x1 = Math.Max(x1, x); y1 = Math.Max(y1, y);
                            }
                    s.LabBox = new[] { x0, y0, x1, y1 };
                }
            }
            foreach (var h in plan.Halls)
            {
                bool down = h.Side == 'N' || h.Side == 'S';
                if (h.Sealed) { s.SealRows.Add(new List<int[]>()); s.SealEnds.Add(new List<int[]>()); }
                for (int a = h.Start; a <= h.End; a++)
                {
                    bool seal = h.Sealed && (h.Side == 'N' ? a == h.End : h.Side == 'S' ? a == h.Start : h.Side == 'W' ? a == h.End : a == h.Start);
                    for (int l = -1; l <= TheNestPrefabs.Lane; l++)
                    {
                        int x = down ? h.Lane + l : a, y = down ? a : h.Lane + l;
                        int i = map.Index(x, y);
                        if (l < 0 || l == TheNestPrefabs.Lane)
                        {
                            map.Ground[i] = null;
                            map.Object[i] = seal ? SealEnd : Pick(random, TheNestPrefabs.HallWalls);
                            if (seal) s.SealEnds[s.SealEnds.Count - 1].Add(new[] { x, y });
                            continue;
                        }
                        map.Ground[i] = seal ? SealFloor : random.NextDouble() < TheNestPrefabs.HallDark ? DarkFloor : HallFloor;
                        map.Object[i] = seal ? Seal : null;
                        if (seal) { s.SpawnSeals.Add(new[] { x, y }); s.SealRows[s.SealRows.Count - 1].Add(new[] { x, y }); }
                        else if (h.To == plan.BossRoom) s.Bridge.Add(new[] { x, y });
                        else
                        {
                            string e = Placed(random);
                            if (e != null) { map.Object[i] = e; Count(s, e); }
                        }
                    }
                }
            }
            if (s.BossBox != null)
            {
                var hall = plan.Halls.Find(h => h.To == plan.BossRoom);
                for (int x = s.BossBox[2]; x > s.BossBox[2] - NeckColumns; x--)
                {
                    if (map.Ground[map.Index(x, hall.Lane - 1)] != null || map.Ground[map.Index(x, hall.Lane + TheNestPrefabs.Lane)] != null) break;
                    for (int l = 0; l < TheNestPrefabs.Lane; l++) s.Bridge.Add(new[] { x, hall.Lane + l });
                }
                s.Bridge.Sort((a, b) => b[0] != a[0] ? a[0].CompareTo(b[0]) : a[1].CompareTo(b[1]));
                s.BridgeLane = hall.Lane;
            }
            var add = new List<int>();
            for (int y = 1; y < Height - 1; y++)
                for (int x = 1; x < Width - 1; x++)
                {
                    int i = map.Index(x, y);
                    if (map.Ground[i] != null || map.Object[i] != null) continue;
                    for (int dy = -1; dy <= 1 && !add.Contains(i); dy++)
                        for (int dx = -1; dx <= 1; dx++)
                            if (map.Ground[map.Index(x + dx, y + dy)] != null) { add.Add(i); break; }
                }
            foreach (int i in add) map.Object[i] = Pick(random, TheNestPrefabs.HallWalls);
            map.Region[map.Index(s.SpawnX - 2, s.SpawnY - 2)] = "Spawn";
            return map;
        }

        private static string Placed(Random random)
        {
            double roll = random.NextDouble();
            foreach (var kv in TheNestPrefabs.HallDensity)
            {
                if (roll < kv.Value) return kv.Key;
                roll -= kv.Value;
            }
            return null;
        }

        private static void Count(Summary s, string name)
        {
            if (!name.StartsWith("EH ") || name.StartsWith("EH Chunk")) return;
            int n;
            s.EnemyCounts.TryGetValue(name, out n);
            s.EnemyCounts[name] = n + 1;
            s.Enemies++;
        }
    }
}
// Last modified by raymond at 9:22 AM EST December 13th, 2026
