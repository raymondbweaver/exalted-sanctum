using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;

namespace wServer.realm.worlds
{
    public static class InfernalAbyssMapGenerator
    {
        public const int Width = 256, Height = 256;
        public const int MinWay = 8, MaxWay = 11;
        private const int MinBranches = 3, MaxBranches = 5, BranchDepth = 2;
        public const string Wall = "Abyss Volcanic Wall";
        public const string Boss = "Infernal Archdemon Malphas", Portal = "Portal of Cowardice";

        public sealed class Summary
        {
            public int Rooms, Corridors, WayRooms, Enemies;
            public int SpawnX, SpawnY, BossX, BossY;
            public int[] BossBox;
            public readonly List<int> BranchDepths = new List<int>();
            public readonly List<string> RoomNames = new List<string>();
            public readonly List<int[]> RoomSpots = new List<int[]>();
            public readonly List<int[]> Doors = new List<int[]>();
            public readonly Dictionary<string, int> EnemyCounts = new Dictionary<string, int>();
        }

        private sealed class Room
        {
            public InfernalAbyssPrefabs.Piece Piece;
            public int X, Y;
            public readonly List<string> Open = new List<string>();
            public int FloorX0 { get { return X + InfernalAbyssPrefabs.Margin; } }
            public int FloorY0 { get { return Y + InfernalAbyssPrefabs.Margin; } }
            public int FloorX1 { get { return X + Piece.Width - InfernalAbyssPrefabs.Margin - 1; } }
            public int FloorY1 { get { return Y + Piece.Height - InfernalAbyssPrefabs.Margin - 1; } }
        }

        private sealed class Corridor
        {
            public Room From, To;
            public char Side;
            public int Lane;
            public int Start, End;
            public string[] Strip;
        }

        private sealed class Plan
        {
            public readonly List<Room> Rooms = new List<Room>();
            public readonly List<Corridor> Corridors = new List<Corridor>();
            public Room Spawn, BossRoom;
            public readonly List<Room> Way = new List<Room>();
            public readonly List<int> Depths = new List<int>();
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
                if (plan != null) return Paint(plan, out summary);
            }
            throw new InvalidOperationException("The Infernal Abyss found no layout for seed " + seed + ".");
        }

        private static InfernalAbyssPrefabs.Piece[] Of(InfernalAbyssPrefabs.Kind kind)
        {
            return Array.FindAll(InfernalAbyssPrefabs.All, p => p.Kind == kind);
        }

        private static char Opposite(char side)
        {
            return side == 'N' ? 'S' : side == 'S' ? 'N' : side == 'W' ? 'E' : 'W';
        }

        private static int Offset(string slot) { return int.Parse(slot.Substring(1)); }

        private static int FloorW(InfernalAbyssPrefabs.Piece p) { return p.Width - 2 * InfernalAbyssPrefabs.Margin; }
        private static int FloorH(InfernalAbyssPrefabs.Piece p) { return p.Height - 2 * InfernalAbyssPrefabs.Margin; }

        private static List<string> Free(Room r)
        {
            return new List<string>(Array.FindAll(r.Piece.Doors, d => !r.Open.Contains(d) && !r.Open.Exists(o => o[0] == d[0] && Math.Abs(Offset(o) - Offset(d)) < InfernalAbyssPrefabs.Lane + 2)));
        }

        private static Plan Lay(Random random)
        {
            var plan = new Plan();
            var spawnPiece = Of(InfernalAbyssPrefabs.Kind.Spawn)[0];
            plan.Spawn = new Room { Piece = spawnPiece, X = 40 + random.Next(Width - 80 - spawnPiece.Width), Y = 40 + random.Next(Height - 80 - spawnPiece.Height) };
            plan.Rooms.Add(plan.Spawn);
            var plain = Of(InfernalAbyssPrefabs.Kind.Room);
            int way = MinWay + random.Next(MaxWay - MinWay + 1);

            Room at = plan.Spawn;
            string exit = spawnPiece.Doors[random.Next(spawnPiece.Doors.Length)];
            for (int i = 0; i < way; i++)
            {
                Room next = null;
                string onward = null;
                for (int tries = 0; tries < 60 && next == null; tries++)
                {
                    var piece = plain[random.Next(plain.Length)];
                    var entries = Array.FindAll(piece.Doors, d => d[0] == Opposite(exit[0]));
                    if (entries.Length == 0) continue;
                    string entry = entries[random.Next(entries.Length)];
                    var others = Array.FindAll(piece.Doors, d => d[0] != entry[0] || Math.Abs(Offset(d) - Offset(entry)) >= InfernalAbyssPrefabs.Lane + 2);
                    if (others.Length == 0) continue;
                    next = Attach(plan, at, exit, piece, entry, random);
                    if (next != null) onward = others[random.Next(others.Length)];
                }
                if (next == null) return null;
                plan.Way.Add(next);
                at = next;
                exit = onward;
            }
            var bossPiece = Of(InfernalAbyssPrefabs.Kind.Boss)[0];
            string bossEntry = Array.Find(bossPiece.Doors, d => d[0] == Opposite(exit[0]));
            if (bossEntry == null) return null;
            plan.BossRoom = Attach(plan, at, exit, bossPiece, bossEntry, random);
            if (plan.BossRoom == null) return null;

            int branches = MinBranches + random.Next(MaxBranches - MinBranches + 1);
            for (int b = 0; b < branches; b++)
            {
                var starts = new List<Room> { plan.Spawn };
                starts.AddRange(plan.Way);
                starts = starts.FindAll(r => Free(r).Count > 0);
                if (starts.Count == 0) break;
                var from = starts[random.Next(starts.Count)];
                var free = Free(from);
                int depth = Branch(plan, from, free[random.Next(free.Count)], 1 + random.Next(BranchDepth), random);
                if (depth > 0) plan.Depths.Add(depth);
            }
            return plan.Depths.Count >= MinBranches ? plan : null;
        }

        private static int Branch(Plan plan, Room from, string door, int depth, Random random)
        {
            Room at = from;
            string exit = door;
            var plain = Of(InfernalAbyssPrefabs.Kind.Room);
            for (int d = 0; d < depth; d++)
            {
                bool end = d == depth - 1;
                Room next = null;
                string onward = null;
                for (int tries = 0; tries < 40 && next == null; tries++)
                {
                    var piece = plain[random.Next(plain.Length)];
                    var entries = Array.FindAll(piece.Doors, x => x[0] == Opposite(exit[0]));
                    if (entries.Length == 0) continue;
                    string entry = entries[random.Next(entries.Length)];
                    var others = Array.FindAll(piece.Doors, x => x[0] != entry[0] || Math.Abs(Offset(x) - Offset(entry)) >= InfernalAbyssPrefabs.Lane + 2);
                    if (!end && others.Length == 0) continue;
                    next = Attach(plan, at, exit, piece, entry, random);
                    if (next != null && !end) onward = others[random.Next(others.Length)];
                }
                if (next == null) return d;
                at = next;
                exit = onward;
            }
            return depth;
        }

        private static Room Attach(Plan plan, Room from, string exit, InfernalAbyssPrefabs.Piece piece, string entry, Random random)
        {
            char side = exit[0];
            var strip = InfernalAbyssPrefabs.Corridors[random.Next(InfernalAbyssPrefabs.Corridors.Length)];
            int length = strip.Length;
            var room = new Room { Piece = piece };
            int lane, start, end;
            if (side == 'N' || side == 'S')
            {
                lane = from.FloorX0 + Offset(exit);
                room.X = lane - Offset(entry) - InfernalAbyssPrefabs.Margin;
                if (side == 'N')
                {
                    end = from.FloorY0 - 1;
                    start = end - length + 1;
                    room.Y = start - FloorH(piece) - InfernalAbyssPrefabs.Margin;
                }
                else
                {
                    start = from.FloorY1 + 1;
                    end = start + length - 1;
                    room.Y = end + 1 - InfernalAbyssPrefabs.Margin;
                }
            }
            else
            {
                lane = from.FloorY0 + Offset(exit);
                room.Y = lane - Offset(entry) - InfernalAbyssPrefabs.Margin;
                if (side == 'W')
                {
                    end = from.FloorX0 - 1;
                    start = end - length + 1;
                    room.X = start - FloorW(piece) - InfernalAbyssPrefabs.Margin;
                }
                else
                {
                    start = from.FloorX1 + 1;
                    end = start + length - 1;
                    room.X = end + 1 - InfernalAbyssPrefabs.Margin;
                }
            }
            if (room.X < 3 || room.Y < 3 || room.X + piece.Width > Width - 3 || room.Y + piece.Height > Height - 3) return null;
            var corridor = new Corridor { From = from, To = room, Side = side, Lane = lane, Start = start, End = end, Strip = strip };
            int[] box = { room.X, room.Y, room.X + piece.Width - 1, room.Y + piece.Height - 1 };
            int[] cb = CorridorBox(corridor);
            foreach (var r in plan.Rooms)
            {
                int[] rb = { r.X, r.Y, r.X + r.Piece.Width - 1, r.Y + r.Piece.Height - 1 };
                if (Touch(box, rb, 1)) return null;
                if (r != from && Touch(cb, rb, 1)) return null;
            }
            foreach (var c in plan.Corridors)
            {
                int[] other = CorridorBox(c);
                if (Touch(box, other, 1) || Touch(cb, other, 1)) return null;
            }
            from.Open.Add(exit);
            room.Open.Add(entry);
            plan.Rooms.Add(room);
            plan.Corridors.Add(corridor);
            return room;
        }

        private static int[] CorridorBox(Corridor c)
        {
            return c.Side == 'N' || c.Side == 'S'
                ? new[] { c.Lane - 1, c.Start + 1, c.Lane + InfernalAbyssPrefabs.Lane, c.End - 1 }
                : new[] { c.Start + 1, c.Lane - 1, c.End - 1, c.Lane + InfernalAbyssPrefabs.Lane };
        }

        private static bool Touch(int[] a, int[] b, int gap)
        {
            return a[0] - gap <= b[2] && b[0] - gap <= a[2] && a[1] - gap <= b[3] && b[1] - gap <= a[3];
        }

        private static JmMap Paint(Plan plan, out Summary summary)
        {
            var map = new JmMap(Width, Height);
            var s = summary = new Summary { Rooms = plan.Rooms.Count, Corridors = plan.Corridors.Count, WayRooms = plan.Way.Count };
            s.BranchDepths.AddRange(plan.Depths);
            string alphabet = InfernalAbyssPrefabs.Alphabet;
            foreach (var r in plan.Rooms)
            {
                var rows = r.Piece.Rows;
                for (int y = 0; y < rows.Length; y++)
                    for (int x = 0; x < r.Piece.Width; x++)
                    {
                        string g = InfernalAbyssPrefabs.Grounds[alphabet.IndexOf(rows[y][2 * x])];
                        string o = InfernalAbyssPrefabs.Objects[alphabet.IndexOf(rows[y][2 * x + 1])];
                        int i = map.Index(r.X + x, r.Y + y);
                        if (g != null) map.Ground[i] = g;
                        if (o != null) map.Object[i] = o;
                    }
                s.RoomNames.Add(r.Piece.Name);
                s.RoomSpots.Add(new[] { (r.FloorX0 + r.FloorX1) / 2, (r.FloorY0 + r.FloorY1) / 2 });
                if (r == plan.BossRoom) s.BossBox = new[] { r.FloorX0, r.FloorY0, r.FloorX1, r.FloorY1 };
            }
            foreach (var c in plan.Corridors)
            {
                bool down = c.Side == 'N' || c.Side == 'S';
                for (int a = c.Start; a <= c.End; a++)
                {
                    string row = c.Strip[a - c.Start];
                    for (int l = -1; l <= InfernalAbyssPrefabs.Lane; l++)
                    {
                        int x = down ? c.Lane + l : a, y = down ? a : c.Lane + l;
                        int i = map.Index(x, y);
                        if (l < 0 || l == InfernalAbyssPrefabs.Lane)
                        {
                            if (map.Ground[i] == null) map.Object[i] = Wall;
                            continue;
                        }
                        map.Ground[i] = InfernalAbyssPrefabs.Grounds[alphabet.IndexOf(row[l])];
                        map.Object[i] = null;
                    }
                }
                int mid = (c.Start + c.End) / 2;
                s.Doors.Add(down ? new[] { c.Lane + 2, mid } : new[] { mid, c.Lane + 2 });
            }
            foreach (var r in plan.Rooms)
                foreach (var t in r.Piece.Things)
                {
                    int x = r.X + (int)Math.Floor(t.X), y = r.Y + (int)Math.Floor(t.Y);
                    int i = map.Index(x, y);
                    if (map.Ground[i] == null) continue;
                    map.Object[i] = t.Name;
                    if (t.Name == Portal) { s.SpawnX = x; s.SpawnY = y; }
                    else if (t.Name == Boss) { s.BossX = x; s.BossY = y; }
                    else Count(s, t.Name);
                }
            var add = new List<int>();
            for (int y = 1; y < Height - 1; y++)
                for (int x = 1; x < Width - 1; x++)
                {
                    int i = map.Index(x, y);
                    if (map.Ground[i] != null || map.Object[i] != null) continue;
                    bool beside = false;
                    for (int dy = -1; dy <= 1 && !beside; dy++)
                        for (int dx = -1; dx <= 1 && !beside; dx++)
                            beside = map.Ground[map.Index(x + dx, y + dy)] != null;
                    if (beside) add.Add(i);
                }
            foreach (int i in add) map.Object[i] = Wall;
            map.Region[map.Index(s.SpawnX, s.SpawnY + 1)] = "Spawn";
            return map;
        }

        private static void Count(Summary s, string name)
        {
            int n;
            s.EnemyCounts.TryGetValue(name, out n);
            s.EnemyCounts[name] = n + 1;
            s.Enemies++;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
