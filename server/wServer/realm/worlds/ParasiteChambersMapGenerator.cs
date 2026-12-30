using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;

namespace wServer.realm.worlds
{
    public static class ParasiteChambersMapGenerator
    {
        public const int Width = 128, Height = 128;
        public const int WayRooms = 5, Chains = 3, ChainRooms = 3;
        public const double TreasureChance = 1.0 / 3;
        public const string Boss = "pD Boss", Portal = "Portal of Cowardice", Barrel = "pD Barrel", BarrelSlot = "pD Barrel Slot";
        public const string Blockade = "pD Blockade", Chest = "Uninfected Chest", InfestedChest = "pD Infested Chest";
        public const string WallGround = "pD Wall Blend";

        public sealed class Summary
        {
            public int Seed, Attempts, Rooms, Halls, Enemies, Barrels, Blockades, Treasures;
            public int SpawnX, SpawnY, BossX, BossY, ChestX = -1, ChestY = -1;
            public int[] BossBox;
            public string BossEntry;
            public List<string> RoomNames { get; } = new List<string>();
            public List<string> RoomKinds { get; } = new List<string>();
            public List<int[]> RoomSpots { get; } = new List<int[]>();
            public List<int> Way { get; } = new List<int>();
            public List<int> DeadEnds { get; } = new List<int>();
            public List<int> ChainFrom { get; } = new List<int>();
            public List<int[]> TreasureSpots { get; } = new List<int[]>();
            public List<int[]> BarrelSpots { get; } = new List<int[]>();
            public List<int[]> Links { get; } = new List<int[]>();
            public Dictionary<string, int> EnemyCounts { get; } = new Dictionary<string, int>();
        }

        private sealed class MapDoor
        {
            public int X, Y, Width, Dx, Dy;
            public char Side;
            public bool Used;
            public int Along(int i) { return Side == 'N' || Side == 'S' ? X + i : Y + i; }
            public int Line { get { return Side == 'N' || Side == 'S' ? Y : X; } }
        }

        private sealed class Room
        {
            public ParasiteChambersPrefabs.Piece Piece;
            public ParasiteChambersPrefabs.Copy Copy;
            public int Turn;
            public int X, Y, W, H;
            public readonly List<MapDoor> Doors = new List<MapDoor>();
            public string Kind;
        }

        private sealed class Link
        {
            public Room From, To;
            public MapDoor A, B;
            public ParasiteChambersPrefabs.Hall Hall;
            public bool FlipAlong, FlipAcross;
        }

        private sealed class Plan
        {
            public readonly List<Room> Rooms = new List<Room>();
            public readonly List<Link> Links = new List<Link>();
            public readonly List<int[]> Boxes = new List<int[]>();
            public Room Spawn, BossRoom;
            public readonly List<Room> Way = new List<Room>();
            public readonly List<Room> Ends = new List<Room>();
            public readonly List<Room> From = new List<Room>();
        }

        public static JmMap Generate(int seed)
        {
            Summary summary;
            return Generate(seed, out summary);
        }

        public static JmMap Generate(int seed, out Summary summary, bool? treasure = null)
        {
            for (int attempt = 0; attempt < 2000; attempt++)
            {
                var random = new Random(unchecked(seed + attempt * 7919));
                Plan plan = Lay(random, treasure);
                if (plan == null) continue;
                var map = Paint(plan, random, out summary);
                summary.Seed = seed;
                summary.Attempts = attempt + 1;
                return map;
            }
            throw new InvalidOperationException("The Parasite Chambers found no layout for seed " + seed + ".");
        }

        private static ParasiteChambersPrefabs.Piece[] Of(ParasiteChambersPrefabs.Kind kind)
        {
            return Array.FindAll(ParasiteChambersPrefabs.All, p => p.Kind == kind);
        }

        private static Plan Lay(Random random, bool? forced)
        {
            var plan = new Plan();
            var spawnPiece = Pick(random, Of(ParasiteChambersPrefabs.Kind.Spawn));
            var spawn = Make(spawnPiece, spawnPiece.Copies[random.Next(spawnPiece.Copies.Length)], random.Next(8));
            Shift(spawn, 32 + random.Next(Width / 2 - spawn.W), 32 + random.Next(Height / 2 - spawn.H));
            spawn.Kind = "Spawn";
            plan.Spawn = spawn;
            plan.Rooms.Add(spawn);

            Room boss = null;
            for (int tries = 0; boss == null; tries++)
            {
                if (tries == 40) return null;
                Undo(plan, 0);
                plan.Way.Clear();
                Room at = spawn;
                for (int i = 0; i < WayRooms && at != null; i++)
                {
                    at = Grow(plan, random, at, Of(ParasiteChambersPrefabs.Kind.Room), 2, false);
                    if (at == null) break;
                    at.Kind = "Way";
                    plan.Way.Add(at);
                }
                if (at != null) boss = Grow(plan, random, at, Of(ParasiteChambersPrefabs.Kind.Boss), 2, true);
            }
            boss.Kind = "Boss";
            plan.BossRoom = boss;

            var treasures = new bool[Chains];
            for (int c = 0; c < Chains; c++)
                treasures[c] = forced.HasValue ? forced.Value && c == 0 : random.NextDouble() < TreasureChance;

            var chainRooms = new List<Room>();
            for (int c = 0; c < Chains; c++)
            {
                int mark = plan.Links.Count;
                bool laid = false;
                for (int tries = 0; tries < 40 && !laid; tries++)
                {
                    Undo(plan, mark);
                    Room from = boss;
                    if (c > 0)
                    {
                        var can = new List<Room>(plan.Way);
                        can.AddRange(chainRooms);
                        can.RemoveAll(r => FreeDoors(r) == 0);
                        if (can.Count == 0) return null;
                        from = can[random.Next(can.Count)];
                    }
                    var made = new List<Room>();
                    Room last = from;
                    for (int k = 0; k < ChainRooms && last != null; k++)
                    {
                        bool end = k == ChainRooms - 1;
                        var pieces = end && treasures[c] ? Of(ParasiteChambersPrefabs.Kind.Treasure) : Of(ParasiteChambersPrefabs.Kind.Room);
                        last = Grow(plan, random, last, pieces, end ? 1 : 2, false);
                        if (last == null) break;
                        last.Kind = end && treasures[c] ? "Treasure" : end ? "End" : "Chain";
                        made.Add(last);
                    }
                    if (last == null) continue;
                    plan.From.Add(from);
                    plan.Ends.Add(made[ChainRooms - 1]);
                    chainRooms.AddRange(made.GetRange(0, ChainRooms - 1));
                    laid = true;
                }
                if (!laid) return null;
            }
            return plan;
        }

        private static void Undo(Plan plan, int links)
        {
            while (plan.Links.Count > links)
            {
                var l = plan.Links[plan.Links.Count - 1];
                l.A.Used = false;
                l.B.Used = false;
                plan.Links.RemoveAt(plan.Links.Count - 1);
                plan.Rooms.RemoveAt(plan.Rooms.Count - 1);
                plan.Boxes.RemoveAt(plan.Boxes.Count - 1);
            }
        }

        private static int FreeDoors(Room r)
        {
            int n = 0;
            foreach (var d in r.Doors)
                if (!d.Used && !Blocked(r, d)) n++;
            return n;
        }

        private static bool Blocked(Room r, MapDoor d)
        {
            foreach (var u in r.Doors)
                if (u.Used && u != d && u.Side == d.Side && u.Line == d.Line &&
                    u.Along(0) <= d.Along(d.Width - 1) + 1 && d.Along(0) <= u.Along(u.Width - 1) + 1)
                    return true;
            return false;
        }

        private static T Pick<T>(Random random, T[] items) { return items[random.Next(items.Length)]; }

        private static Room Grow(Plan plan, Random random, Room from, ParasiteChambersPrefabs.Piece[] pieces, int needs, bool boss)
        {
            var doors = from.Doors.FindAll(d => !d.Used && !Blocked(from, d));
            if (boss) doors.RemoveAll(d => d.Side != 'W' && d.Side != 'E');
            for (int tries = 0; tries < 60 && doors.Count > 0; tries++)
            {
                var a = doors[random.Next(doors.Count)];
                var halls = Array.FindAll(ParasiteChambersPrefabs.Halls, h => h.Width == a.Width && Fits(h, from.Kind, boss));
                if (halls.Length == 0) continue;
                var hall = Pick(random, halls);
                var piece = Pick(random, pieces);
                if (piece.Doors.Length < needs) continue;
                var copy = piece.Copies[random.Next(piece.Copies.Length)];
                int turn = boss ? 0 : random.Next(8);
                var room = Make(piece, copy, turn);
                var faces = room.Doors.FindAll(d => d.Dx == -a.Dx && d.Dy == -a.Dy && d.Width == a.Width);
                if (faces.Count == 0) continue;
                var b = faces[random.Next(faces.Count)];
                int lineA = a.Line + (a.Side == 'N' || a.Side == 'W' ? -(hall.Length - 1) : hall.Length - 1);
                int dx, dy;
                if (a.Side == 'N' || a.Side == 'S') { dx = a.X - b.X; dy = lineA - b.Y; }
                else { dx = lineA - b.X; dy = a.Y - b.Y; }
                Shift(room, dx, dy);
                if (room.X < 1 || room.Y < 1 || room.X + room.W > Width - 1 || room.Y + room.H > Height - 1) continue;
                int[] box = a.Side == 'N' || a.Side == 'S'
                    ? new[] { a.X - 1, Math.Min(a.Y, b.Y) + 1, a.X + a.Width, Math.Max(a.Y, b.Y) - 1 }
                    : new[] { Math.Min(a.X, b.X) + 1, a.Y - 1, Math.Max(a.X, b.X) - 1, a.Y + a.Width };
                if (!Free(plan, room, from, box)) continue;
                a.Used = true;
                b.Used = true;
                plan.Rooms.Add(room);
                plan.Boxes.Add(box);
                plan.Links.Add(new Link { From = from, To = room, A = a, B = b, Hall = hall, FlipAlong = random.Next(2) == 0, FlipAcross = random.Next(2) == 0 });
                return room;
            }
            return null;
        }

        private static bool Fits(ParasiteChambersPrefabs.Hall h, string fromKind, bool boss)
        {
            bool spawnHall = Array.IndexOf(h.Joins, ParasiteChambersPrefabs.Kind.Spawn) >= 0;
            bool bossHall = Array.IndexOf(h.Joins, ParasiteChambersPrefabs.Kind.Boss) >= 0;
            if (fromKind == "Spawn") return spawnHall;
            if (boss || fromKind == "Boss") return bossHall;
            return !spawnHall && !bossHall;
        }

        private static bool Overlap(int[] a, int[] b, int gap)
        {
            return a[0] - gap <= b[2] && b[0] - gap <= a[2] && a[1] - gap <= b[3] && b[1] - gap <= a[3];
        }

        private static bool Free(Plan plan, Room room, Room from, int[] hall)
        {
            var rb = new[] { room.X, room.Y, room.X + room.W - 1, room.Y + room.H - 1 };
            foreach (var r in plan.Rooms)
            {
                var ob = new[] { r.X, r.Y, r.X + r.W - 1, r.Y + r.H - 1 };
                if (Overlap(rb, ob, r == from ? 0 : 1)) return false;
                if (hall[0] <= hall[2] && hall[1] <= hall[3] && Overlap(hall, ob, 0)) return false;
            }
            foreach (var h in plan.Boxes)
            {
                if (Overlap(rb, h, 0)) return false;
                if (hall[0] <= hall[2] && hall[1] <= hall[3] && Overlap(hall, h, 1)) return false;
            }
            return true;
        }

        private static Room Make(ParasiteChambersPrefabs.Piece piece, ParasiteChambersPrefabs.Copy copy, int turn)
        {
            var r = new Room { Piece = piece, Copy = copy, Turn = turn };
            r.W = (turn & 4) != 0 ? piece.Height : piece.Width;
            r.H = (turn & 4) != 0 ? piece.Width : piece.Height;
            foreach (var d in piece.Doors)
            {
                int x0, y0, x1, y1, dx, dy;
                if (d.Side == 'N' || d.Side == 'S') { x0 = d.Along; x1 = d.Along + d.Width - 1; y0 = y1 = d.Line; dx = 0; dy = d.Side == 'N' ? -1 : 1; }
                else { y0 = d.Along; y1 = d.Along + d.Width - 1; x0 = x1 = d.Line; dy = 0; dx = d.Side == 'W' ? -1 : 1; }
                int ax, ay, bx, by;
                TurnCell(piece, turn, x0, y0, out ax, out ay);
                TurnCell(piece, turn, x1, y1, out bx, out by);
                TurnVector(turn, ref dx, ref dy);
                var md = new MapDoor { X = Math.Min(ax, bx), Y = Math.Min(ay, by), Width = d.Width, Dx = dx, Dy = dy };
                md.Side = dy < 0 ? 'N' : dy > 0 ? 'S' : dx < 0 ? 'W' : 'E';
                r.Doors.Add(md);
            }
            return r;
        }

        private static void Shift(Room r, int dx, int dy)
        {
            r.X += dx;
            r.Y += dy;
            foreach (var d in r.Doors)
            {
                d.X += dx;
                d.Y += dy;
            }
        }

        private static void TurnCell(ParasiteChambersPrefabs.Piece p, int turn, int x, int y, out int tx, out int ty)
        {
            if ((turn & 1) != 0) x = p.Width - 1 - x;
            if ((turn & 2) != 0) y = p.Height - 1 - y;
            if ((turn & 4) != 0) { int t = x; x = y; y = t; }
            tx = x;
            ty = y;
        }

        private static void TurnPoint(ParasiteChambersPrefabs.Piece p, int turn, double x, double y, out double tx, out double ty)
        {
            if ((turn & 1) != 0) x = p.Width - x;
            if ((turn & 2) != 0) y = p.Height - y;
            if ((turn & 4) != 0) { double t = x; x = y; y = t; }
            tx = x;
            ty = y;
        }

        private static void TurnVector(int turn, ref int dx, ref int dy)
        {
            if ((turn & 1) != 0) dx = -dx;
            if ((turn & 2) != 0) dy = -dy;
            if ((turn & 4) != 0) { int t = dx; dx = dy; dy = t; }
        }

        private static string PickShare(Random random, KeyValuePair<string, double>[] shares)
        {
            double roll = random.NextDouble();
            foreach (var kv in shares)
            {
                if (roll < kv.Value) return kv.Key;
                roll -= kv.Value;
            }
            return shares[0].Key;
        }

        private static string Ground(char c) { return ParasiteChambersPrefabs.Grounds[ParasiteChambersPrefabs.Alphabet.IndexOf(c)]; }
        private static string Obj(char c) { return ParasiteChambersPrefabs.Objects[ParasiteChambersPrefabs.Alphabet.IndexOf(c)]; }

        private static JmMap Paint(Plan plan, Random random, out Summary summary)
        {
            var map = new JmMap(Width, Height);
            var s = summary = new Summary { Rooms = plan.Rooms.Count, Halls = plan.Links.Count };
            var placed = new List<KeyValuePair<string, double[]>>();
            StampRooms(plan, map, placed, random, s);
            StampHalls(plan, map, placed, s);
            WallUpEdges(map, random);
            PlaceObjects(map, placed, s);
            PlaceChest(plan, map, random, s);
            foreach (var r in plan.Way) s.Way.Add(plan.Rooms.IndexOf(r));
            s.Way.Insert(0, plan.Rooms.IndexOf(plan.Spawn));
            s.Way.Add(plan.Rooms.IndexOf(plan.BossRoom));
            foreach (var r in plan.Ends) s.DeadEnds.Add(plan.Rooms.IndexOf(r));
            foreach (var r in plan.From) s.ChainFrom.Add(plan.Rooms.IndexOf(r));
            var entry = plan.Links.Find(l => l.To == plan.BossRoom);
            s.BossEntry = entry.B.Side.ToString();
            map.Region[map.Index(s.SpawnX, s.SpawnY)] = "Spawn";
            return map;
        }

        private static void StampRooms(Plan plan, JmMap map, List<KeyValuePair<string, double[]>> placed, Random random, Summary s)
        {
            foreach (var r in plan.Rooms)
            {
                var rows = r.Copy.Rows;
                for (int y = 0; y < r.Piece.Height; y++)
                    for (int x = 0; x < r.Piece.Width; x++)
                    {
                        string g = Ground(rows[y][2 * x]), o = Obj(rows[y][2 * x + 1]);
                        if (g == null && o == null) continue;
                        int mx, my;
                        TurnCell(r.Piece, r.Turn, x, y, out mx, out my);
                        int i = map.Index(r.X + mx, r.Y + my);
                        if (g != null) map.Ground[i] = g;
                        if (o != null) map.Object[i] = o;
                    }
                foreach (var d in r.Doors)
                {
                    if (d.Used) continue;
                    for (int k = 0; k < d.Width; k++)
                    {
                        int x = d.Side == 'N' || d.Side == 'S' ? d.X + k : d.X, y = d.Side == 'N' || d.Side == 'S' ? d.Y : d.Y + k;
                        int i = map.Index(x, y);
                        if (map.Ground[i] != null && map.Ground[i] != WallGround && map.Object[i] == null) continue;
                        map.Ground[i] = WallGround;
                        map.Object[i] = PickShare(random, ParasiteChambersPrefabs.RingWalls);
                    }
                }
                s.RoomNames.Add(r.Copy.Name);
                s.RoomKinds.Add(r.Kind);
                s.RoomSpots.Add(new[] { r.X + r.W / 2, r.Y + r.H / 2 });
                foreach (var t in r.Copy.Things)
                {
                    double tx, ty;
                    TurnPoint(r.Piece, r.Turn, t.X, t.Y, out tx, out ty);
                    placed.Add(new KeyValuePair<string, double[]>(t.Name, new[] { r.X + tx, r.Y + ty }));
                    if (t.Name == Boss) s.BossBox = new[] { r.X, r.Y, r.X + r.W - 1, r.Y + r.H - 1 };
                }
            }
        }

        private static void StampHalls(Plan plan, JmMap map, List<KeyValuePair<string, double[]>> placed, Summary s)
        {
            foreach (var link in plan.Links)
            {
                var h = link.Hall;
                var a = link.A;
                bool down = a.Side == 'N' || a.Side == 'S';
                int start = Math.Min(a.Line, link.B.Line);
                for (int al = 0; al < h.Length; al++)
                    for (int ac = 0; ac < h.Width + 2; ac++)
                    {
                        int sal = link.FlipAlong ? h.Length - 1 - al : al, sac = link.FlipAcross ? h.Width + 1 - ac : ac;
                        string row = h.Rows[sal];
                        string g = Ground(row[2 * sac]), o = Obj(row[2 * sac + 1]);
                        int x = down ? a.X - 1 + ac : start + al, y = down ? start + al : a.Y - 1 + ac;
                        if (!map.Contains(x, y)) continue;
                        int i = map.Index(x, y);
                        bool lane = ac >= 1 && ac <= h.Width;
                        if (!lane && map.Object[i] != null) continue;
                        if (g == null && o == null) continue;
                        if (g != null) map.Ground[i] = g;
                        map.Object[i] = o;
                    }
                foreach (var t in h.Things)
                {
                    double al = link.FlipAlong ? h.Length - t.Y : t.Y, ac = link.FlipAcross ? h.Width + 2 - t.X : t.X;
                    double x = down ? a.X - 1 + ac : start + al, y = down ? start + al : a.Y - 1 + ac;
                    placed.Add(new KeyValuePair<string, double[]>(t.Name, new[] { x, y }));
                }
                s.Links.Add(new[] { plan.Rooms.IndexOf(link.From), plan.Rooms.IndexOf(link.To) });
            }
        }

        private static void WallUpEdges(JmMap map, Random random)
        {
            var add = new List<int>();
            for (int y = 1; y < Height - 1; y++)
                for (int x = 1; x < Width - 1; x++)
                {
                    int i = map.Index(x, y);
                    if (map.Ground[i] != null) continue;
                    bool near = false;
                    for (int dy = -1; dy <= 1 && !near; dy++)
                        for (int dx = -1; dx <= 1 && !near; dx++)
                        {
                            int j = map.Index(x + dx, y + dy);
                            near = map.Ground[j] != null && map.Ground[j] != WallGround;
                        }
                    if (near) add.Add(i);
                }
            foreach (int i in add)
            {
                map.Ground[i] = WallGround;
                map.Object[i] = PickShare(random, ParasiteChambersPrefabs.RingWalls);
            }
        }

        private static void PlaceObjects(JmMap map, List<KeyValuePair<string, double[]>> placed, Summary s)
        {
            foreach (var kv in placed)
            {
                int x = (int)Math.Floor(kv.Value[0]), y = (int)Math.Floor(kv.Value[1]);
                if (!map.Contains(x, y)) continue;
                int i = map.Index(x, y);
                if (map.Ground[i] == null || map.Ground[i] == WallGround || map.Object[i] != null && !Decal(map.Object[i])) continue;
                map.Object[i] = kv.Key;
                if (kv.Key == Portal) { s.SpawnX = x; s.SpawnY = y; }
                else if (kv.Key == Boss) { s.BossX = x; s.BossY = y; }
                else if (kv.Key == Blockade) s.Blockades++;
                else
                {
                    if (kv.Key == InfestedChest) { s.TreasureSpots.Add(new[] { x, y }); s.Treasures++; }
                    Count(s, kv.Key);
                }
            }
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int i = map.Index(x, y);
                    if (map.Ground[i] != BarrelSlot || map.Object[i] != null && !Decal(map.Object[i])) continue;
                    map.Object[i] = Barrel;
                    s.Barrels++;
                    s.BarrelSpots.Add(new[] { x, y });
                }
        }

        private static void PlaceChest(Plan plan, JmMap map, Random random, Summary s)
        {
            var rooms = plan.Rooms.FindAll(r => r.Kind == "Chain" || r.Kind == "End" || r.Kind == "Way");
            for (int tries = 0; tries < 400 && s.ChestX < 0 && rooms.Count > 0; tries++)
            {
                var r = rooms[random.Next(rooms.Count)];
                int x = r.X + 2 + random.Next(Math.Max(1, r.W - 4)), y = r.Y + 2 + random.Next(Math.Max(1, r.H - 4));
                if (!Open(map, x, y, 2)) continue;
                map.Object[map.Index(x, y)] = Chest;
                s.ChestX = x;
                s.ChestY = y;
            }
        }

        private static bool Decal(string name)
        {
            return name == "pD Goop Ground" || name == "pD Pool of Blood" || name == "pD Web" || name == "pD Web Maw" ||
                   name == "pD Pulsing Ground 1" || name == "pD Pulsing Ground 2";
        }

        private static bool Open(JmMap map, int x, int y, int reach)
        {
            for (int dy = -reach; dy <= reach; dy++)
                for (int dx = -reach; dx <= reach; dx++)
                {
                    if (!map.Contains(x + dx, y + dy)) return false;
                    int i = map.Index(x + dx, y + dy);
                    string g = map.Ground[i], o = map.Object[i];
                    if (g == null || g == WallGround) return false;
                    if (dx == 0 && dy == 0 && o != null && !Decal(o)) return false;
                    if (o != null && o.StartsWith("pD Wall")) return false;
                }
            return true;
        }

        private static void Count(Summary s, string name)
        {
            int n;
            s.EnemyCounts.TryGetValue(name, out n);
            s.EnemyCounts[name] = n + 1;
            if (name.StartsWith("pD ") && name != "pD Weapon Rack" && name != "pD Book" && name != "pD Candelabra") s.Enemies++;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
