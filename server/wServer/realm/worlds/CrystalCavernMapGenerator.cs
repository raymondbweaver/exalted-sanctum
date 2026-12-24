using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;

namespace wServer.realm.worlds
{
    public static class CrystalCavernMapGenerator
    {
        public const int Canvas = 512;
        private const int Margin = 3;
        public const int WayRooms = 4;
        public const int BranchDepth = 3;
        private const double SpawnBranchOdds = 4.0 / 6, WayBranchOdds = 5.0 / 13;
        public const string Wall = "CC Wall", WallGround = "Composite", Floor = "Crystal Main Floor Dungeon", Water = "Crystal Cave Deep Water";
        public const string Portal = "Portal of Cowardice", Dwarf = "CC Drill Dwarf", Boss = "mc", Crystal = "CC Crystal", DrillWall = "CC Drill Wall";
        public const string CrystalRoom = "crystal";

        public sealed class Thing
        {
            public string Name;
            public double X, Y;
        }

        public sealed class Summary
        {
            public int Seed, Rooms, Halls, Crystals, CrystalsAdded, Enemies;
            public int WayRooms;
            public bool CrystalOnWay;
            public float PortalX, PortalY, DwarfX, DwarfY, BossX, BossY;
            public List<int> BranchDepths { get; } = new List<int>();
            public List<int> HallLengths { get; } = new List<int>();
            public List<string> RoomNames { get; } = new List<string>();
            public List<string> RoomPieces { get; } = new List<string>();
            public List<int[]> RoomBoxes { get; } = new List<int[]>();
            public List<string> Way { get; } = new List<string>();
            public List<int[]> DrillWalls { get; } = new List<int[]>();
            public List<int[]> CrystalSpots { get; } = new List<int[]>();
            public List<int[]> Sink { get; } = new List<int[]>();
            public List<Thing> Things { get; } = new List<Thing>();
            public Dictionary<string, int> EnemyCounts { get; } = new Dictionary<string, int>();
        }

        private sealed class Room
        {
            public int Id;
            public CrystalCavernPrefabs.Piece Piece;
            public CrystalCavernPrefabs.Copy Copy;
            public int X, Y;
            public readonly HashSet<string> Open = new HashSet<string>();
            public int[] Box { get { return new[] { X, Y, X + Piece.Width - 1, Y + Piece.Height - 1 }; } }
        }

        private sealed class Plan
        {
            public readonly List<Room> Rooms = new List<Room>();
            public readonly List<Room> Way = new List<Room>();
            public readonly List<int> Depths = new List<int>();
            public readonly List<int> Halls = new List<int>();
            public readonly int[] Owner = new int[Canvas * Canvas];
            public readonly bool[] IsFloor = new bool[Canvas * Canvas];
            public readonly string[] Ground = new string[Canvas * Canvas], Object = new string[Canvas * Canvas];
            public Room Spawn, Drill;
            public bool CrystalOnWay;

            public Plan()
            {
                for (int i = 0; i < Owner.Length; i++) Owner[i] = -1;
            }
        }

        private static readonly int[] HallLengths = WalkHalls();

        private static int[] WalkHalls()
        {
            var halls = new List<int>();
            foreach (var w in CrystalCavernPrefabs.Walks)
                foreach (var l in w.Links)
                    halls.Add(l.Gap + SlotOf(w.Pieces[l.From].Piece, l.FromSide, l.FromLane).Neck + SlotOf(w.Pieces[l.To].Piece, l.ToSide, l.ToLane).Neck);
            return halls.ToArray();
        }

        public static CrystalCavernPrefabs.Piece PieceOf(string name)
        {
            return Array.Find(CrystalCavernPrefabs.All, p => p.Name == name);
        }

        public static CrystalCavernPrefabs.Slot SlotOf(string piece, char side, int lane)
        {
            return Array.Find(PieceOf(piece).Slots, s => s.Side == side && s.Lane == lane);
        }

        private static string Key(CrystalCavernPrefabs.Slot s)
        {
            return s.Side.ToString() + s.Lane;
        }

        private static char Opposite(char side)
        {
            return side == 'N' ? 'S' : side == 'S' ? 'N' : side == 'W' ? 'E' : 'W';
        }

        public static JmMap Generate(int seed)
        {
            Summary summary;
            return Generate(seed, out summary);
        }

        public static JmMap Generate(int seed, out Summary summary)
        {
#pragma warning disable S2245
            var first = new Random(seed);
#pragma warning restore S2245
            bool onWay = first.Next(2) == 0;
            int wayIndex = first.Next(WayRooms);
            for (int attempt = 0; attempt < 2000; attempt++)
            {
#pragma warning disable S2245
                var random = new Random(unchecked(seed + attempt * 7919));
#pragma warning restore S2245
                Plan plan = Lay(random, onWay, wayIndex);
                if (plan != null) return Paint(plan, seed, out summary);
            }
            throw new InvalidOperationException("The Crystal Cavern found no layout for seed " + seed + ".");
        }

        private static readonly List<CrystalCavernPrefabs.Copy> pool = Pool();
        private static readonly Dictionary<CrystalCavernPrefabs.Copy, CrystalCavernPrefabs.Piece> pieceOfCopy = PieceOfCopy();

        private static List<CrystalCavernPrefabs.Copy> Pool()
        {
            var all = new List<CrystalCavernPrefabs.Copy>();
            foreach (var p in CrystalCavernPrefabs.All)
                if (p.Kind == CrystalCavernPrefabs.Kind.Room && p.Name != CrystalRoom) all.AddRange(p.Copies);
            return all;
        }

        private static Dictionary<CrystalCavernPrefabs.Copy, CrystalCavernPrefabs.Piece> PieceOfCopy()
        {
            var d = new Dictionary<CrystalCavernPrefabs.Copy, CrystalCavernPrefabs.Piece>();
            foreach (var p in CrystalCavernPrefabs.All)
                foreach (var c in p.Copies) d[c] = p;
            return d;
        }

        private static CrystalCavernPrefabs.Copy Pick(Random random, CrystalCavernPrefabs.Piece only)
        {
            if (only != null) return only.Copies[random.Next(only.Copies.Length)];
            return pool[random.Next(pool.Count)];
        }

        private static Plan Lay(Random random, bool onWay, int wayIndex)
        {
            var plan = new Plan { CrystalOnWay = onWay };
            var spawnPiece = Array.Find(CrystalCavernPrefabs.All, p => p.Kind == CrystalCavernPrefabs.Kind.Spawn);
            var drillPiece = Array.Find(CrystalCavernPrefabs.All, p => p.Kind == CrystalCavernPrefabs.Kind.Drill);
            var crystalPiece = PieceOf(CrystalRoom);
            plan.Spawn = new Room
            {
                Id = 0, Piece = spawnPiece, Copy = spawnPiece.Copies[random.Next(spawnPiece.Copies.Length)],
                X = (Canvas - spawnPiece.Width) / 2, Y = (Canvas - spawnPiece.Height) / 2
            };
            if (!Fits(plan, plan.Spawn, null, null, 0)) return null;
            Stamp(plan, plan.Spawn, null, null, 0);
            var drillEntry = drillPiece.Slots[0];

            var exit = spawnPiece.Slots[random.Next(spawnPiece.Slots.Length)];
            Room at = plan.Spawn;
            for (int i = 0; i < WayRooms; i++)
            {
                bool last = i == WayRooms - 1;
                Room next = null;
                CrystalCavernPrefabs.Slot onward = null;
                for (int tries = 0; tries < 40 && next == null; tries++)
                {
                    var copy = Pick(random, onWay && i == wayIndex ? crystalPiece : null);
                    var piece = pieceOfCopy[copy];
                    var entries = Array.FindAll(piece.Slots, s => s.Side == Opposite(exit.Side));
                    if (entries.Length == 0) continue;
                    var entry = entries[random.Next(entries.Length)];
                    var ways = Array.FindAll(piece.Slots, s => s != entry && (!last || s.Side == Opposite(drillEntry.Side)));
                    if (ways.Length == 0) continue;
                    next = Attach(plan, at, exit, piece, copy, entry, random);
                    if (next != null) onward = ways[random.Next(ways.Length)];
                }
                if (next == null) return null;
                plan.Way.Add(next);
                at = next;
                exit = onward;
            }
            plan.Drill = Attach(plan, at, exit, drillPiece, drillPiece.Copies[0], drillEntry, random);
            if (plan.Drill == null) return null;

            var starts = new List<KeyValuePair<Room, CrystalCavernPrefabs.Slot>>();
            var froms = new List<Room> { plan.Spawn };
            froms.AddRange(plan.Way);
            foreach (var r in froms)
                foreach (var s in r.Piece.Slots)
                    if (!r.Open.Contains(Key(s)) && random.NextDouble() < (r == plan.Spawn ? SpawnBranchOdds : WayBranchOdds))
                        starts.Add(new KeyValuePair<Room, CrystalCavernPrefabs.Slot>(r, s));
            for (int i = starts.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                var t = starts[i]; starts[i] = starts[j]; starts[j] = t;
            }
            bool crystalLaid = onWay;
            foreach (var kv in starts)
            {
                if (kv.Key.Open.Contains(Key(kv.Value))) continue;
                bool crystalHere = !crystalLaid && Array.Exists(crystalPiece.Slots, s => s.Side == Opposite(kv.Value.Side));
                int depth = Branch(plan, kv.Key, kv.Value, random, crystalHere ? crystalPiece : null);
                if (crystalHere && depth > 0) crystalLaid = true;
                if (depth > 0) plan.Depths.Add(depth);
            }
            return crystalLaid ? plan : null;
        }

        private static int Branch(Plan plan, Room from, CrystalCavernPrefabs.Slot door, Random random, CrystalCavernPrefabs.Piece firstPiece)
        {
            Room at = from;
            var exit = door;
            for (int d = 0; d < BranchDepth; d++)
            {
                Room next = null;
                CrystalCavernPrefabs.Slot onward = null;
                for (int tries = 0; tries < 20 && next == null; tries++)
                {
                    var copy = Pick(random, d == 0 ? firstPiece : null);
                    var piece = pieceOfCopy[copy];
                    var entries = Array.FindAll(piece.Slots, s => s.Side == Opposite(exit.Side));
                    if (entries.Length == 0) continue;
                    var entry = entries[random.Next(entries.Length)];
                    next = Attach(plan, at, exit, piece, copy, entry, random);
                    if (next != null)
                    {
                        var others = Array.FindAll(piece.Slots, s => !next.Open.Contains(Key(s)));
                        onward = others.Length == 0 ? null : others[random.Next(others.Length)];
                    }
                }
                if (next == null) return d;
                at = next;
                exit = onward;
                if (exit == null) return d + 1;
            }
            return BranchDepth;
        }

        private static Room Attach(Plan plan, Room from, CrystalCavernPrefabs.Slot exit, CrystalCavernPrefabs.Piece piece,
            CrystalCavernPrefabs.Copy copy, CrystalCavernPrefabs.Slot entry, Random random)
        {
            int hall = HallLengths[random.Next(HallLengths.Length)];
            int gap = hall - exit.Neck - entry.Neck;
            var room = new Room { Id = plan.Rooms.Count, Piece = piece, Copy = copy };
            switch (exit.Side)
            {
                case 'S': room.X = from.X + exit.Lane - entry.Lane; room.Y = from.Y + from.Piece.Height + gap; break;
                case 'N': room.X = from.X + exit.Lane - entry.Lane; room.Y = from.Y - gap - piece.Height; break;
                case 'E': room.Y = from.Y + exit.Lane - entry.Lane; room.X = from.X + from.Piece.Width + gap; break;
                default: room.Y = from.Y + exit.Lane - entry.Lane; room.X = from.X - gap - piece.Width; break;
            }
            if (!Fits(plan, room, from, exit, gap)) return null;
            Stamp(plan, room, from, exit, gap);
            from.Open.Add(Key(exit));
            room.Open.Add(Key(entry));
            plan.Halls.Add(hall);
            return room;
        }

        private static int[] HallBox(Room from, CrystalCavernPrefabs.Slot exit, int gap)
        {
            if (gap <= 0) return null;
            int[] b = from.Box;
            switch (exit.Side)
            {
                case 'S': return new[] { from.X + exit.Lane, b[3] + 1, from.X + exit.Lane + CrystalCavernPrefabs.Lane - 1, b[3] + gap };
                case 'N': return new[] { from.X + exit.Lane, b[1] - gap, from.X + exit.Lane + CrystalCavernPrefabs.Lane - 1, b[1] - 1 };
                case 'E': return new[] { b[2] + 1, from.Y + exit.Lane, b[2] + gap, from.Y + exit.Lane + CrystalCavernPrefabs.Lane - 1 };
                default: return new[] { b[0] - gap, from.Y + exit.Lane, b[0] - 1, from.Y + exit.Lane + CrystalCavernPrefabs.Lane - 1 };
            }
        }

        private static bool InLane(Room from, CrystalCavernPrefabs.Slot exit, int x, int y, int widen)
        {
            if (from == null) return false;
            int a = exit.Side == 'N' || exit.Side == 'S' ? x - from.X : y - from.Y;
            return a >= exit.Lane - widen && a < exit.Lane + CrystalCavernPrefabs.Lane + widen;
        }

        private static string Cell(string[] table, char c)
        {
            return table[CrystalCavernPrefabs.Alphabet.IndexOf(c)];
        }

        private static bool FloorCell(string g, string o)
        {
            return g != null && g != WallGround && g != Water && o != Wall;
        }

        private static bool Fits(Plan plan, Room room, Room from, CrystalCavernPrefabs.Slot exit, int gap)
        {
            int[] b = room.Box;
            if (b[0] < Margin || b[1] < Margin || b[2] >= Canvas - Margin || b[3] >= Canvas - Margin) return false;
            var rows = room.Copy.Rows;
            for (int y = 0; y < room.Piece.Height; y++)
                for (int x = 0; x < room.Piece.Width; x++)
                {
                    string g = Cell(CrystalCavernPrefabs.Grounds, rows[y][2 * x]), o = Cell(CrystalCavernPrefabs.Objects, rows[y][2 * x + 1]);
                    if (g == null && o == null) continue;
                    int mx = room.X + x, my = room.Y + y, i = mx + my * Canvas;
                    if (plan.Owner[i] != -1 && (from == null || plan.Owner[i] != from.Id || gap >= 0)) return false;
                    if (!FloorCell(g, o)) continue;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int j = mx + dx + (my + dy) * Canvas, owner = plan.Owner[j];
                            if (owner == -1 || !plan.IsFloor[j]) continue;
                            if (from != null && owner == from.Id && InLane(from, exit, mx + dx, my + dy, 1)) continue;
                            return false;
                        }
                }
            int[] hb = HallBox(from, exit, gap);
            if (hb != null)
                for (int y = hb[1] - 1; y <= hb[3] + 1; y++)
                    for (int x = hb[0] - 1; x <= hb[2] + 1; x++)
                    {
                        int owner = plan.Owner[x + y * Canvas];
                        bool lane = x >= hb[0] && x <= hb[2] && y >= hb[1] && y <= hb[3];
                        if (lane && owner != -1) return false;
                        if (!lane && owner != -1 && owner != from.Id && plan.IsFloor[x + y * Canvas]) return false;
                    }
            return true;
        }

        private static void Stamp(Plan plan, Room room, Room from, CrystalCavernPrefabs.Slot exit, int gap)
        {
            var rows = room.Copy.Rows;
            for (int y = 0; y < room.Piece.Height; y++)
                for (int x = 0; x < room.Piece.Width; x++)
                {
                    string g = Cell(CrystalCavernPrefabs.Grounds, rows[y][2 * x]), o = Cell(CrystalCavernPrefabs.Objects, rows[y][2 * x + 1]);
                    if (g == null && o == null) continue;
                    int mx = room.X + x, my = room.Y + y, i = mx + my * Canvas;
                    if (plan.Owner[i] == -1)
                    {
                        plan.Owner[i] = room.Id;
                        plan.Ground[i] = g;
                        plan.Object[i] = o;
                        plan.IsFloor[i] = FloorCell(g, o);
                        continue;
                    }
                    if (InLane(from, exit, mx, my, 0)) Open(plan, i);
                    else if (!FloorCell(g, o) && plan.IsFloor[i])
                    {
                        plan.Ground[i] = g ?? WallGround;
                        plan.Object[i] = o;
                        plan.IsFloor[i] = false;
                    }
                }
            int[] hb = HallBox(from, exit, gap);
            if (hb != null)
                for (int y = hb[1]; y <= hb[3]; y++)
                    for (int x = hb[0]; x <= hb[2]; x++)
                    {
                        int i = x + y * Canvas;
                        plan.Owner[i] = -2;
                        plan.Ground[i] = Floor;
                        plan.Object[i] = null;
                        plan.IsFloor[i] = true;
                    }
            plan.Rooms.Add(room);
        }

        private static void Open(Plan plan, int i)
        {
            if (!FloorCell(plan.Ground[i], null)) plan.Ground[i] = Floor;
            plan.Object[i] = null;
            plan.IsFloor[i] = true;
        }

        private static IEnumerable<int> EdgeLane(Room r, CrystalCavernPrefabs.Slot s, int depth = 0)
        {
            for (int k = 0; k < CrystalCavernPrefabs.Lane; k++)
            {
                int x, y;
                switch (s.Side)
                {
                    case 'N': x = r.X + s.Lane + k; y = r.Y + depth; break;
                    case 'S': x = r.X + s.Lane + k; y = r.Y + r.Piece.Height - 1 - depth; break;
                    case 'W': x = r.X + depth; y = r.Y + s.Lane + k; break;
                    default: x = r.X + r.Piece.Width - 1 - depth; y = r.Y + s.Lane + k; break;
                }
                yield return x + y * Canvas;
            }
        }

        private const int DeepestShut = 6;

        private static void OpenSlot(Plan plan, Room r, CrystalCavernPrefabs.Slot s)
        {
            for (int depth = 0; depth <= DeepestShut; depth++)
            {
                bool floor = true;
                foreach (int i in EdgeLane(r, s, depth)) floor &= plan.IsFloor[i];
                if (floor && depth > 0) return;
                foreach (int i in EdgeLane(r, s, depth)) Open(plan, i);
            }
        }

        private static CrystalCavernPrefabs.Copy Fullest(CrystalCavernPrefabs.Piece piece)
        {
            var best = piece.Copies[0];
            foreach (var c in piece.Copies)
                if (c.Things.Length > best.Things.Length) best = c;
            return best;
        }

        private static JmMap Paint(Plan plan, int seed, out Summary summary)
        {
            foreach (var r in plan.Rooms)
                foreach (var slot in r.Piece.Slots)
                {
                    if (r.Open.Contains(Key(slot)))
                    {
                        OpenSlot(plan, r, slot);
                        continue;
                    }
                    foreach (int i in EdgeLane(r, slot))
                        if (plan.Owner[i] == r.Id)
                        {
                            plan.Ground[i] = WallGround;
                            plan.Object[i] = Wall;
                            plan.IsFloor[i] = false;
                        }
                }
            int x0 = Canvas, y0 = Canvas, x1 = 0, y1 = 0;
            for (int i = 0; i < plan.Owner.Length; i++)
            {
                if (plan.Owner[i] == -1) continue;
                int x = i % Canvas, y = i / Canvas;
                x0 = Math.Min(x0, x); y0 = Math.Min(y0, y); x1 = Math.Max(x1, x); y1 = Math.Max(y1, y);
            }
            x0 -= Margin; y0 -= Margin; x1 += Margin; y1 += Margin;
            var map = new JmMap(x1 - x0 + 1, y1 - y0 + 1);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    int i = x + y * Canvas, j = map.Index(x - x0, y - y0);
                    map.Ground[j] = plan.Ground[i];
                    map.Object[j] = plan.Object[i];
                }
            var add = new List<int>();
            for (int y = 1; y < map.Height - 1; y++)
                for (int x = 1; x < map.Width - 1; x++)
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

            var s = summary = new Summary { Seed = seed, Rooms = plan.Rooms.Count, Halls = plan.Halls.Count, WayRooms = plan.Way.Count, CrystalOnWay = plan.CrystalOnWay };
            s.BranchDepths.AddRange(plan.Depths);
            s.HallLengths.AddRange(plan.Halls);
            foreach (var r in plan.Way) s.Way.Add(r.Copy.Name);
            foreach (var r in plan.Rooms)
            {
                int rx = r.X - x0, ry = r.Y - y0;
                s.RoomNames.Add(r.Copy.Name);
                s.RoomPieces.Add(r.Piece.Name);
                s.RoomBoxes.Add(new[] { rx, ry, rx + r.Piece.Width - 1, ry + r.Piece.Height - 1 });
                var source = r.Piece.Kind == CrystalCavernPrefabs.Kind.Room ? Fullest(r.Piece) : r.Copy;
                foreach (var t in source.Things)
                {
                    int tx = (int)Math.Floor(t.X), ty = (int)Math.Floor(t.Y);
                    if (source != r.Copy && r.Copy.Rows[ty].Substring(2 * tx, 2) != source.Rows[ty].Substring(2 * tx, 2)) continue;
                    Place(s, t.Name, rx + t.X, ry + t.Y);
                }
                if (r != plan.Drill) continue;
                for (int y = 0; y < r.Piece.Height; y++)
                    for (int x = 0; x < r.Piece.Width; x++)
                        if (map.Object[map.Index(rx + x, ry + y)] == DrillWall) s.DrillWalls.Add(new[] { rx + x, ry + y });
                foreach (var t in r.Copy.Sink) s.Sink.Add(new[] { rx + t[0], ry + t[1] });
            }
            map.Region[map.Index((int)s.PortalX, (int)s.PortalY)] = "Spawn";
            TopUpCrystals(map, s, seed);
            return map;
        }

        public const int MinCrystals = 21;

        private static void TopUpCrystals(JmMap map, Summary s, int seed)
        {
#pragma warning disable S2245
            var random = new Random(unchecked(seed * 31 + MinCrystals));
#pragma warning restore S2245
            var rooms = new List<List<int[]>>();
            for (int r = 0; r < s.RoomBoxes.Count; r++)
            {
                if (s.RoomPieces[r] == "spawn" || s.RoomPieces[r] == "drill") continue;
                var open = new List<int[]>();
                var b = s.RoomBoxes[r];
                for (int y = b[1] + 1; y < b[3]; y++)
                    for (int x = b[0] + 1; x < b[2]; x++)
                        if (OpenAround(map, x, y)) open.Add(new[] { x, y });
                if (open.Count > 0) rooms.Add(open);
            }
            while (s.Crystals < MinCrystals && rooms.Count > 0)
            {
                var room = rooms[random.Next(rooms.Count)];
                int k = random.Next(room.Count);
                var at = room[k];
                room.RemoveAt(k);
                if (room.Count == 0) rooms.Remove(room);
                if (s.Things.Exists(t => Math.Abs(t.X - at[0] - 0.5) < 3 && Math.Abs(t.Y - at[1] - 0.5) < 3)) continue;
                Place(s, Crystal, at[0] + 0.5, at[1] + 0.5);
                s.CrystalsAdded++;
            }
        }

        private static bool OpenAround(JmMap map, int x, int y)
        {
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int i = map.Index(x + dx, y + dy);
                    string g = map.Ground[i];
                    if (g == null || g == WallGround || g == Water || map.Object[i] != null) return false;
                }
            return true;
        }

        private static void Place(Summary s, string name, double x, double y)
        {
            if (name == Portal) { s.PortalX = (float)x; s.PortalY = (float)y; }
            if (name == Dwarf) { s.DwarfX = (float)x; s.DwarfY = (float)y; }
            if (name == Boss) { s.BossX = (float)x; s.BossY = (float)y; }
            s.Things.Add(new Thing { Name = name, X = x, Y = y });
            if (name == Crystal)
            {
                s.Crystals++;
                s.CrystalSpots.Add(new[] { (int)x, (int)y });
            }
            else if (name != Portal && name != Dwarf && name != Boss)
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
