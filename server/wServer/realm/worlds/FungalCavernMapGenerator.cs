using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;

namespace wServer.realm.worlds
{
    public static class FungalCavernMapGenerator
    {
        public const int Width = 256, Height = 256;
        public const int WayRooms = FungalCavernPrefabs.WalkWayRooms;
        public const int MinCrystals = 25;
        private const int BranchDepth = 3;
        private const double SpawnBranchOdds = 2.0 / 6, WayBranchOdds = 8.0 / 9;
        public const string Wall = "GC Wall", WallGround = "Composite", HallFloor = "GC Stone";
        public const string Portal = "Portal of Cowardice", Dwarf = "GC Drill Dwarf", Boss = "GC Boss", Crystal = "GC Crystal";
        public const int PlugColumns = 20;
        public const string DrillWall = "GC Drill Wall", DrillCharge = "GC Drill Charge", BossFloor = "Crystal Main Floor Dungeon";

        public sealed class Thing
        {
            public string Name;
            public double X, Y;
        }

        public sealed class Summary
        {
            public int Rooms, Halls, Crystals, Enemies, WayRooms, DeadEnds;
            public double SpawnX, SpawnY;
            public int DwarfX, DwarfY, BossX, BossY;
            public double BossMiddleX, BossMiddleY;
            public int DrillDX, DrillDY;
            public string DrillPiece;
            public string WayOut;
            public List<int> BranchDepths { get; } = new List<int>();
            public List<string> RoomNames { get; } = new List<string>();
            public List<int[]> RoomSpots { get; } = new List<int[]>();
            public List<int[]> DrillWalls { get; } = new List<int[]>();
            public List<int[]> CrystalSpots { get; } = new List<int[]>();
            public int[] BossBox;
            public int[] DrillBox;
            public List<Thing> Things { get; } = new List<Thing>();
            public Dictionary<string, int> EnemyCounts { get; } = new Dictionary<string, int>();
        }

        private sealed class Slot
        {
            public char Side;
            public int Lane, Mouth;
            public string Key { get { return Side.ToString() + Lane; } }
        }

        private sealed class Room
        {
            public FungalCavernPrefabs.Piece Piece;
            public FungalCavernPrefabs.Copy Copy;
            public int X, Y;
            public readonly List<string> Open = new List<string>();
            public int[] Box { get { return new[] { X, Y, X + Piece.Width - 1, Y + Piece.Height - 1 }; } }
        }

        private sealed class Hall
        {
            public Room From, To;
            public FungalCavernPrefabs.Strip Strip;
            public int Lane, Start, End;
            public int[] Box
            {
                get
                {
                    return Strip.Vertical ? new[] { Lane - 2, Start, Lane + FungalCavernPrefabs.Lane + 1, End }
                                          : new[] { Start, Lane - 2, End, Lane + FungalCavernPrefabs.Lane + 1 };
                }
            }
        }

        private sealed class Plan
        {
            public readonly List<Room> Rooms = new List<Room>();
            public readonly List<Hall> Halls = new List<Hall>();
            public readonly List<Room> Way = new List<Room>();
            public readonly List<int> Depths = new List<int>();
            public Room Spawn, Drill;
            public char WayOut;
            public int DeadEnds;
        }

        public static JmMap Generate(int seed)
        {
            Summary summary;
            return Generate(seed, out summary);
        }

        public static JmMap Generate(int seed, out Summary summary)
        {
            var drills = Of(FungalCavernPrefabs.Kind.Drill);
#pragma warning disable S2245
            var drillPiece = drills[new Random(seed).Next(drills.Length)];
            for (int attempt = 0; attempt < 2000; attempt++)
            {
                var random = new Random(unchecked(seed + attempt * 7919));
#pragma warning restore S2245
                Plan plan = Lay(random, drillPiece);
                if (plan != null && CrystalsIn(plan) >= MinCrystals) return Paint(plan, out summary);
            }
            throw new InvalidOperationException("The Fungal Cavern found no layout for seed " + seed + ".");
        }

        private static FungalCavernPrefabs.Piece[] Of(FungalCavernPrefabs.Kind kind)
        {
            return Array.FindAll(FungalCavernPrefabs.All, p => p.Kind == kind);
        }

        private static char Opposite(char side)
        {
            return side == 'N' ? 'S' : side == 'S' ? 'N' : side == 'W' ? 'E' : 'W';
        }

        private static readonly Dictionary<FungalCavernPrefabs.Piece, List<Slot>> slotCache = new Dictionary<FungalCavernPrefabs.Piece, List<Slot>>();

        private static List<Slot> Slots(FungalCavernPrefabs.Piece piece)
        {
            lock (slotCache)
            {
                List<Slot> slots;
                if (slotCache.TryGetValue(piece, out slots)) return slots;
                slots = new List<Slot>();
                foreach (var c in piece.Copies)
                    foreach (var d in c.Doors)
                    {
                        if (d.Mouth < 0) continue;
                        if (slots.Exists(s => s.Side == d.Side && s.Lane == d.Lane)) continue;
                        slots.Add(new Slot { Side = d.Side, Lane = d.Lane, Mouth = d.Mouth });
                    }
                slotCache[piece] = slots;
                return slots;
            }
        }

        private static List<Slot> Free(Room r)
        {
            return Slots(r.Piece).FindAll(s => !r.Open.Contains(s.Key));
        }

        private static int CrystalsIn(Plan plan)
        {
            int n = 0;
            foreach (var r in plan.Rooms)
                foreach (var t in r.Copy.Things)
                    if (t.Name == Crystal) n++;
            return n;
        }

        private static Plan Lay(Random random, FungalCavernPrefabs.Piece drillPiece)
        {
            var plan = new Plan();
            var spawnPiece = Of(FungalCavernPrefabs.Kind.Spawn)[0];
            var spawnCopy = spawnPiece.Copies[0];
            plan.Spawn = new Room { Piece = spawnPiece, Copy = spawnCopy, X = spawnCopy.CaptureX, Y = spawnCopy.CaptureY };
            plan.Rooms.Add(plan.Spawn);
            var plain = Of(FungalCavernPrefabs.Kind.Room);
            var drillEntry = Slots(drillPiece)[0];

            var spawnSlots = Slots(spawnPiece);
            Slot exit = spawnSlots[random.Next(spawnSlots.Count)];
            plan.WayOut = exit.Side;
            Room at = plan.Spawn;
            for (int i = 0; i < WayRooms; i++)
            {
                bool last = i == WayRooms - 1;
                Room next = null;
                Slot onward = null;
                for (int tries = 0; tries < 40 && next == null; tries++)
                {
                    var piece = plain[random.Next(plain.Length)];
                    var entries = Slots(piece).FindAll(s => s.Side == Opposite(exit.Side));
                    if (entries.Count == 0) continue;
                    var entry = entries[random.Next(entries.Count)];
                    var ways = Slots(piece).FindAll(s => s != entry && (!last || s.Side == Opposite(drillEntry.Side)));
                    if (ways.Count == 0) continue;
                    next = Attach(plan, at, exit, piece, entry, random);
                    if (next != null) onward = ways[random.Next(ways.Count)];
                }
                if (next == null) return null;
                plan.Way.Add(next);
                at = next;
                exit = onward;
            }
            plan.Drill = Attach(plan, at, exit, drillPiece, drillEntry, random);
            if (plan.Drill == null) return null;

            var froms = new List<Room> { plan.Spawn };
            froms.AddRange(plan.Way);
            var starts = new List<KeyValuePair<Room, Slot>>();
            foreach (var r in froms)
                foreach (var s in Free(r))
                    if (random.NextDouble() < (r == plan.Spawn ? SpawnBranchOdds : WayBranchOdds)) starts.Add(new KeyValuePair<Room, Slot>(r, s));
            for (int i = starts.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                var t = starts[i]; starts[i] = starts[j]; starts[j] = t;
            }
            foreach (var kv in starts)
            {
                if (kv.Key.Open.Contains(kv.Value.Key)) continue;
                int depth = Branch(plan, kv.Key, kv.Value, random);
                if (depth > 0) plan.Depths.Add(depth);
            }
            DeadEnds(plan);
            return plan;
        }

        private static int Branch(Plan plan, Room from, Slot door, Random random)
        {
            Room at = from;
            Slot exit = door;
            var plain = Of(FungalCavernPrefabs.Kind.Room);
            for (int d = 0; d < BranchDepth; d++)
            {
                Room next = null;
                Slot onward = null;
                for (int tries = 0; tries < 20 && next == null; tries++)
                {
                    var piece = plain[random.Next(plain.Length)];
                    var entries = Slots(piece).FindAll(s => s.Side == Opposite(exit.Side));
                    if (entries.Count == 0) continue;
                    var entry = entries[random.Next(entries.Count)];
                    next = Attach(plan, at, exit, piece, entry, random);
                    if (next != null)
                    {
                        var others = Free(next);
                        onward = others.Count == 0 ? null : others[random.Next(others.Count)];
                    }
                }
                if (next == null) return d;
                at = next;
                exit = onward;
                if (exit == null) return d + 1;
            }
            return BranchDepth;
        }

        private static void DeadEnds(Plan plan)
        {
            foreach (var r in plan.Rooms)
                foreach (var slot in Free(r))
                {
                    FungalCavernPrefabs.Door end = null;
                    foreach (var c in r.Piece.Copies)
                        foreach (var d in c.Doors)
                            if (d.Strip >= 0 && d.Side == slot.Side && d.Lane == slot.Lane) end = d;
                    if (end == null) continue;
                    var strip = FungalCavernPrefabs.Strips[end.Strip];
                    bool vertical = slot.Side == 'N' || slot.Side == 'S';
                    int lane = (vertical ? r.X : r.Y) + slot.Lane, mouth = (vertical ? r.Y : r.X) + end.Mouth, length = strip.Rows.Length;
                    bool high = slot.Side == 'S' || slot.Side == 'E';
                    var hall = new Hall { From = r, Strip = strip, Lane = lane, Start = high ? mouth : mouth - length + 1, End = high ? mouth + length - 1 : mouth };
                    int[] hb = hall.Box;
                    if (hb[0] < 2 || hb[1] < 2 || hb[2] > Width - 3 || hb[3] > Height - 3) continue;
                    if (plan.Rooms.Exists(o => o != r && Touch(hb, o.Box, 0)) || plan.Halls.Exists(h => Touch(hb, h.Box, 1))) continue;
                    r.Open.Add(slot.Key);
                    plan.Halls.Add(hall);
                    plan.DeadEnds++;
                }
        }

        private static Room Attach(Plan plan, Room from, Slot exit, FungalCavernPrefabs.Piece piece, Slot entry, Random random)
        {
            bool vertical = exit.Side == 'N' || exit.Side == 'S';
            var strips = Array.FindAll(FungalCavernPrefabs.Strips, s => !s.Stub && s.Vertical == vertical);
            if (strips.Length == 0) return null;
            var strip = strips[random.Next(strips.Length)];
            int length = strip.Rows.Length;
            var copy = piece.Copies[random.Next(piece.Copies.Length)];
            var room = new Room { Piece = piece, Copy = copy };
            int lane, start, end;
            if (vertical)
            {
                lane = from.X + exit.Lane;
                room.X = lane - entry.Lane;
                if (exit.Side == 'S')
                {
                    start = from.Y + exit.Mouth;
                    end = start + length - 1;
                    room.Y = end - entry.Mouth;
                }
                else
                {
                    end = from.Y + exit.Mouth;
                    start = end - length + 1;
                    room.Y = start - entry.Mouth;
                }
            }
            else
            {
                lane = from.Y + exit.Lane;
                room.Y = lane - entry.Lane;
                if (exit.Side == 'E')
                {
                    start = from.X + exit.Mouth;
                    end = start + length - 1;
                    room.X = end - entry.Mouth;
                }
                else
                {
                    end = from.X + exit.Mouth;
                    start = end - length + 1;
                    room.X = start - entry.Mouth;
                }
            }
            if (room.X < 2 || room.Y < 2 || room.X + piece.Width > Width - 2 || room.Y + piece.Height > Height - 2) return null;
            var hall = new Hall { From = from, To = room, Strip = strip, Lane = lane, Start = start, End = end };
            int[] box = room.Box, hb = hall.Box;
            foreach (var r in plan.Rooms)
            {
                if (Touch(box, r.Box, 1)) return null;
                if (r != from && Touch(hb, r.Box, 0)) return null;
            }
            foreach (var h in plan.Halls)
                if (Touch(box, h.Box, 0) || Touch(hb, h.Box, 1)) return null;
            from.Open.Add(exit.Key);
            room.Open.Add(entry.Key);
            plan.Rooms.Add(room);
            plan.Halls.Add(hall);
            return room;
        }

        private static bool Touch(int[] a, int[] b, int gap)
        {
            return a[0] - gap <= b[2] && b[0] - gap <= a[2] && a[1] - gap <= b[3] && b[1] - gap <= a[3];
        }

        private static string Cell(string[] table, char c)
        {
            return table[FungalCavernPrefabs.Alphabet.IndexOf(c)];
        }

        private static void WholePlug(JmMap map, Summary s)
        {
            for (int ahead = 1; ahead <= PlugColumns; ahead++)
                for (int across = -2; across <= 2; across++)
                {
                    if (ahead <= 2 && Math.Abs(across) < 2) continue;
                    int x = s.DwarfX + s.DrillDX * ahead + Math.Abs(s.DrillDY) * across, y = s.DwarfY + s.DrillDY * ahead + Math.Abs(s.DrillDX) * across;
                    int i = map.Index(x, y);
                    if (map.Object[i] == DrillWall) continue;
                    map.Object[i] = DrillWall;
                    s.DrillWalls.Add(new[] { x, y });
                }
            if (!s.Things.Exists(t => t.Name == DrillCharge)) Place(s, DrillCharge, s.DwarfX + 0.5 + s.DrillDX, s.DwarfY + 0.5 + s.DrillDY);
        }

        private static JmMap Paint(Plan plan, out Summary summary)
        {
            var map = new JmMap(Width, Height);
            var s = summary = new Summary { Rooms = plan.Rooms.Count, Halls = plan.Halls.Count, WayOut = plan.WayOut.ToString() };
            s.BranchDepths.AddRange(plan.Depths);
            s.WayRooms = plan.Way.Count;
            s.DeadEnds = plan.DeadEnds;
            s.SpawnX = plan.Spawn.X + FungalCavernPrefabs.SpawnX;
            s.SpawnY = plan.Spawn.Y + FungalCavernPrefabs.SpawnY;
            foreach (var r in plan.Rooms)
            {
                var rows = r.Copy.Rows;
                for (int y = 0; y < rows.Length; y++)
                    for (int x = 0; x < r.Piece.Width; x++)
                    {
                        string g = Cell(FungalCavernPrefabs.Grounds, rows[y][2 * x]);
                        string o = Cell(FungalCavernPrefabs.Objects, rows[y][2 * x + 1]);
                        int i = map.Index(r.X + x, r.Y + y);
                        if (g != null) map.Ground[i] = g;
                        if (o != null) map.Object[i] = o;
                        if (o == DrillWall) s.DrillWalls.Add(new[] { r.X + x, r.Y + y });
                    }
                s.RoomNames.Add(r.Copy.Name);
                s.RoomSpots.Add(new[] { r.X + r.Piece.Width / 2, r.Y + r.Piece.Height / 2 });
                foreach (var t in r.Copy.Things) Place(s, t.Name, r.X + t.X, r.Y + t.Y);
                if (r == plan.Drill)
                {
                    s.DrillBox = r.Box;
                    s.DrillPiece = r.Copy.Name;
                    s.BossMiddleX = r.X + r.Copy.BossX;
                    s.BossMiddleY = r.Y + r.Copy.BossY;
                    s.BossBox = new[] { (int)Math.Floor(s.BossMiddleX - 15.5), (int)Math.Floor(s.BossMiddleY - 15.5),
                                        (int)Math.Ceiling(s.BossMiddleX + 15.5) - 1, (int)Math.Ceiling(s.BossMiddleY + 15.5) - 1 };
                    double ax = s.BossMiddleX - (s.DwarfX + 0.5), ay = s.BossMiddleY - (s.DwarfY + 0.5);
                    if (Math.Abs(ax) >= Math.Abs(ay)) s.DrillDX = Math.Sign(ax); else s.DrillDY = Math.Sign(ay);
                    WholePlug(map, s);
                }
            }
            foreach (var h in plan.Halls)
            {
                for (int a = 0; a < h.Strip.Rows.Length; a++)
                {
                    string row = h.Strip.Rows[a];
                    for (int c = 0; c < FungalCavernPrefabs.Lane + 4; c++)
                    {
                        int x = h.Strip.Vertical ? h.Lane - 2 + c : h.Start + a, y = h.Strip.Vertical ? h.Start + a : h.Lane - 2 + c;
                        string g = Cell(FungalCavernPrefabs.Grounds, row[2 * c]);
                        string o = Cell(FungalCavernPrefabs.Objects, row[2 * c + 1]);
                        int i = map.Index(x, y);
                        bool lane = c >= 2 && c < 2 + FungalCavernPrefabs.Lane;
                        if (lane)
                        {
                            map.Ground[i] = g ?? HallFloor;
                            map.Object[i] = o == Wall ? null : o;
                        }
                        else if (g != null || o != null)
                        {
                            if (map.Ground[i] != null && map.Object[i] == null && o == Wall) continue;
                            if (g != null) map.Ground[i] = g;
                            if (o != null) map.Object[i] = o;
                        }
                    }
                }
                foreach (var t in h.Strip.Things)
                {
                    double x = h.Strip.Vertical ? h.Lane - 2 + t.X : h.Start + t.Y, y = h.Strip.Vertical ? h.Start + t.Y : h.Lane - 2 + t.X;
                    Place(s, t.Name, x, y);
                }
            }
            var add = new List<int>();
            for (int y = 1; y < Height - 1; y++)
                for (int x = 1; x < Width - 1; x++)
                {
                    int i = map.Index(x, y);
                    if (map.Ground[i] != null) continue;
                    bool beside = false;
                    for (int dy = -1; dy <= 1 && !beside; dy++)
                        for (int dx = -1; dx <= 1 && !beside; dx++)
                        {
                            int j = map.Index(x + dx, y + dy);
                            beside = map.Ground[j] != null && map.Ground[j] != WallGround;
                        }
                    if (beside) add.Add(i);
                }
            foreach (int i in add)
            {
                map.Ground[i] = WallGround;
                map.Object[i] = Wall;
            }
            map.Region[map.Index((int)s.SpawnX, (int)s.SpawnY)] = "Spawn";
            return map;
        }

        private static void Place(Summary s, string name, double x, double y)
        {
            if (name == Dwarf) { s.DwarfX = (int)x; s.DwarfY = (int)y; }
            if (name == Boss) { s.BossX = (int)x; s.BossY = (int)y; }
            if (name == Crystal) { s.Crystals++; s.CrystalSpots.Add(new[] { (int)x, (int)y }); }
            s.Things.Add(new Thing { Name = name, X = x, Y = y });
            if (name.StartsWith("GC Mushroom ") || name.StartsWith("GC Cavecrawler ") || name.EndsWith(" Worm"))
            {
                int n;
                s.EnemyCounts.TryGetValue(name, out n);
                s.EnemyCounts[name] = n + 1;
                s.Enemies++;
            }
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
