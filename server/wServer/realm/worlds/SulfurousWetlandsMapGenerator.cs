using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;

namespace wServer.realm.worlds
{
    public static class SulfurousWetlandsMapGenerator
    {
        public const int Width = 512, Height = 512;
        public const int WayRooms = 5;
        public const string Deep = "SulfW Acidwateralt3", Shallow = "SulfW Acidwater3";
        public const string Boss = "SulfW Boss", TreasureBoss = "SulfW Warped Ent", GoldFruit = "SulfwGoldFruit";

        public static readonly Thing[] WorldStart =
        {
            new Thing { Name = "SulfW Thornbush", X = 271.5, Y = 274.5 },
            new Thing { Name = "SulfW Root", X = 240.5, Y = 212.5 },
            new Thing { Name = "SulfW Entling", X = 247.5, Y = 176.5 },
            new Thing { Name = "SulfW Root", X = 229.5, Y = 190.5 },
            new Thing { Name = "SulfW Root", X = 288.5, Y = 229.5 },
            new Thing { Name = "SulfW Root", X = 292.5, Y = 251.5 },
        };

        public sealed class Thing
        {
            public string Name;
            public double X, Y;
        }

        public sealed class Summary
        {
            public bool Capture;
            public int Rooms, Bridges, WayRooms, Enemies;
            public double SpawnX, SpawnY, BossX, BossY, TreasureX, TreasureY, FruitX, FruitY;
            public int[] BossBox, StartBox;
            public List<string> RoomNames { get; } = new List<string>();
            public List<int[]> RoomBoxes { get; } = new List<int[]>();
            public List<int> Way { get; } = new List<int>();
            public List<int[]> BridgeBoxes { get; } = new List<int[]>();
            public List<Thing> Things { get; } = new List<Thing>();
            public Dictionary<string, int> EnemyCounts { get; } = new Dictionary<string, int>();
        }

        private sealed class Room
        {
            public SulfurousWetlandsPrefabs.Piece Piece;
            public int X, Y;
            public readonly HashSet<string> Open = new HashSet<string>();
            public int[] Box { get { return new[] { X + Piece.BoxX, Y + Piece.BoxY, X + Piece.BoxX + Piece.BoxWidth - 1, Y + Piece.BoxY + Piece.BoxHeight - 1 }; } }
        }

        private sealed class Bridge
        {
            public SulfurousWetlandsPrefabs.Strip Strip;
            public int Lane, Start;
            public int[] Box
            {
                get
                {
                    int end = Start + Strip.Rows.Length - 1;
                    return Strip.Vertical ? new[] { Lane, Start, Lane + 2, end } : new[] { Start, Lane, end, Lane + 2 };
                }
            }
        }

        private sealed class Plan
        {
            public readonly List<Room> Rooms = new List<Room>();
            public readonly List<Bridge> Bridges = new List<Bridge>();
            public readonly List<Room> Way = new List<Room>();
            public bool Capture;
        }

        public static JmMap Generate(int seed)
        {
            Summary summary;
            return Generate(seed, out summary);
        }

        public static JmMap Generate(int seed, out Summary summary)
        {
            if (seed == SulfurousWetlandsPrefabs.CaptureSeed) return Paint(CapturePlan(), out summary);
            for (int attempt = 0; attempt < 2000; attempt++)
            {
#pragma warning disable S2245
                Plan plan = Lay(new Random(unchecked(seed + attempt * 7919)));
#pragma warning restore S2245
                if (plan != null) return Paint(plan, out summary);
            }
            throw new InvalidOperationException("The Sulfurous Wetlands found no layout for seed " + seed + ".");
        }

        private static SulfurousWetlandsPrefabs.Piece[] Of(SulfurousWetlandsPrefabs.Kind kind)
        {
            return Array.FindAll(SulfurousWetlandsPrefabs.All, p => p.Kind == kind);
        }

        private static char Opposite(char side)
        {
            return side == 'N' ? 'S' : side == 'S' ? 'N' : side == 'W' ? 'E' : 'W';
        }

        private static string Key(SulfurousWetlandsPrefabs.Door d)
        {
            return d.Side.ToString() + d.Lane;
        }

        private static List<SulfurousWetlandsPrefabs.Door> Free(Room r)
        {
            return new List<SulfurousWetlandsPrefabs.Door>(Array.FindAll(r.Piece.Doors, d => !r.Open.Contains(Key(d))));
        }

        private static Room StartRoom()
        {
            var start = Of(SulfurousWetlandsPrefabs.Kind.Start)[0];
            return new Room { Piece = start, X = start.CaptureX, Y = start.CaptureY };
        }

        private static Plan Lay(Random random)
        {
            var plan = new Plan();
            var start = StartRoom();
            plan.Rooms.Add(start);
            plan.Way.Add(start);
            var rest = new List<SulfurousWetlandsPrefabs.Piece>();
            foreach (var p in SulfurousWetlandsPrefabs.All)
                if (p.Kind == SulfurousWetlandsPrefabs.Kind.Room || p.Kind == SulfurousWetlandsPrefabs.Kind.Fruit) rest.Add(p);
            Shuffle(rest, random);

            Room at = start;
            for (int i = 0; i < WayRooms; i++)
            {
                Room next = null;
                for (int k = 0; k < rest.Count && next == null; k++)
                {
                    next = AttachAny(plan, at, rest[k], random);
                    if (next != null) rest.RemoveAt(k);
                }
                if (next == null) return null;
                plan.Way.Add(next);
                at = next;
            }
            Room boss = AttachAny(plan, at, Of(SulfurousWetlandsPrefabs.Kind.Boss)[0], random);
            if (boss == null) return null;
            plan.Way.Add(boss);

            foreach (var piece in rest)
            {
                var froms = plan.Rooms.FindAll(r => r != boss && Free(r).Count > 0);
                Shuffle(froms, random);
                Room placed = null;
                foreach (var from in froms)
                    if ((placed = AttachAny(plan, from, piece, random)) != null) break;
                if (placed == null) return null;
            }
            return plan;
        }

        private static Room AttachAny(Plan plan, Room from, SulfurousWetlandsPrefabs.Piece piece, Random random)
        {
            var exits = Free(from);
            Shuffle(exits, random);
            foreach (var exit in exits)
            {
                var entries = new List<SulfurousWetlandsPrefabs.Door>(Array.FindAll(piece.Doors, d => d.Side == Opposite(exit.Side)));
                Shuffle(entries, random);
                foreach (var entry in entries)
                {
                    bool vertical = exit.Side == 'N' || exit.Side == 'S';
                    var strips = new List<SulfurousWetlandsPrefabs.Strip>(Array.FindAll(SulfurousWetlandsPrefabs.Strips, s => s.Vertical == vertical
                        && (s.Rows.Length > 0 || IsEnd(s, from.Piece) && IsEnd(s, piece))));
                    Shuffle(strips, random);
                    foreach (var strip in strips)
                    {
                        Room room = Attach(plan, from, exit, piece, entry, strip);
                        if (room != null) return room;
                    }
                }
            }
            return null;
        }

        private static Room Attach(Plan plan, Room from, SulfurousWetlandsPrefabs.Door exit, SulfurousWetlandsPrefabs.Piece piece,
            SulfurousWetlandsPrefabs.Door entry, SulfurousWetlandsPrefabs.Strip strip)
        {
            var room = Place(from, exit, piece, entry, strip);
            var bridge = Lay(from, exit, strip);
            if (room.X < 1 || room.Y < 1 || room.X + piece.Width > Width - 1 || room.Y + piece.Height > Height - 1) return null;
            if (!Fits(plan, from, room, bridge)) return null;
            from.Open.Add(Key(exit));
            room.Open.Add(Key(entry));
            plan.Rooms.Add(room);
            plan.Bridges.Add(bridge);
            return room;
        }

        private static Room Place(Room from, SulfurousWetlandsPrefabs.Door exit, SulfurousWetlandsPrefabs.Piece piece,
            SulfurousWetlandsPrefabs.Door entry, SulfurousWetlandsPrefabs.Strip strip)
        {
            int[] fb = from.Box;
            int length = strip.Rows.Length, bx, by;
            switch (exit.Side)
            {
                case 'E': bx = fb[2] + 1 + length; by = fb[1] + exit.Lane - entry.Lane; break;
                case 'W': bx = fb[0] - length - piece.BoxWidth; by = fb[1] + exit.Lane - entry.Lane; break;
                case 'S': by = fb[3] + 1 + length; bx = fb[0] + exit.Lane - entry.Lane; break;
                default: by = fb[1] - length - piece.BoxHeight; bx = fb[0] + exit.Lane - entry.Lane; break;
            }
            return new Room { Piece = piece, X = bx - piece.BoxX, Y = by - piece.BoxY };
        }

        private static Bridge Lay(Room from, SulfurousWetlandsPrefabs.Door exit, SulfurousWetlandsPrefabs.Strip strip)
        {
            int[] fb = from.Box;
            int length = strip.Rows.Length;
            switch (exit.Side)
            {
                case 'E': return new Bridge { Strip = strip, Lane = fb[1] + exit.Lane, Start = fb[2] + 1 };
                case 'W': return new Bridge { Strip = strip, Lane = fb[1] + exit.Lane, Start = fb[0] - length };
                case 'S': return new Bridge { Strip = strip, Lane = fb[0] + exit.Lane, Start = fb[3] + 1 };
                default: return new Bridge { Strip = strip, Lane = fb[0] + exit.Lane, Start = fb[1] - length };
            }
        }

        private static bool Fits(Plan plan, Room from, Room room, Bridge bridge)
        {
            int[] box = room.Box, bb = bridge.Box;
            bool hasBridge = bridge.Strip.Rows.Length > 0;
            foreach (var r in plan.Rooms)
            {
                if (r != from && Touch(box, r.Box, SulfurousWetlandsPrefabs.Clear)) return false;
                if (r == from && Touch(box, r.Box, 0)) return false;
                if (hasBridge && r != from && Touch(bb, r.Box, 0)) return false;
            }
            foreach (var b in plan.Bridges)
            {
                if (b.Strip.Rows.Length == 0) continue;
                if (Touch(box, b.Box, 0) || (hasBridge && Touch(bb, b.Box, 1))) return false;
            }
            return true;
        }

        private static bool IsEnd(SulfurousWetlandsPrefabs.Strip s, SulfurousWetlandsPrefabs.Piece p)
        {
            return s.Low == p.Id || s.High == p.Id;
        }

        private static bool Touch(int[] a, int[] b, int gap)
        {
            return a[0] - gap <= b[2] && b[0] - gap <= a[2] && a[1] - gap <= b[3] && b[1] - gap <= a[3];
        }

        private static void Shuffle<T>(List<T> list, Random random)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                var t = list[i]; list[i] = list[j]; list[j] = t;
            }
        }

        private static Plan CapturePlan()
        {
            var plan = new Plan { Capture = true };
            var byId = new Dictionary<int, Room>();
            foreach (var p in SulfurousWetlandsPrefabs.All)
            {
                var r = new Room { Piece = p, X = p.CaptureX, Y = p.CaptureY };
                byId[p.Id] = r;
                plan.Rooms.Add(r);
            }
            foreach (var s in SulfurousWetlandsPrefabs.Strips)
            {
                plan.Bridges.Add(new Bridge { Strip = s, Lane = s.CaptureLane, Start = s.CaptureStart });
                byId[s.Low].Open.Add(LinkedKey(byId[s.Low], s, true));
                byId[s.High].Open.Add(LinkedKey(byId[s.High], s, false));
            }
            var start = plan.Rooms.Find(r => r.Piece.Kind == SulfurousWetlandsPrefabs.Kind.Start);
            var boss = plan.Rooms.Find(r => r.Piece.Kind == SulfurousWetlandsPrefabs.Kind.Boss);
            var back = new Dictionary<int, int> { { start.Piece.Id, -1 } };
            var queue = new Queue<int>();
            queue.Enqueue(start.Piece.Id);
            while (queue.Count > 0)
            {
                int k = queue.Dequeue();
                foreach (var s in SulfurousWetlandsPrefabs.Strips)
                {
                    int n = s.Low == k ? s.High : s.High == k ? s.Low : -1;
                    if (n < 0 || back.ContainsKey(n)) continue;
                    back[n] = k;
                    queue.Enqueue(n);
                }
            }
            for (int k = boss.Piece.Id; k >= 0; k = back[k]) plan.Way.Insert(0, byId[k]);
            return plan;
        }

        private static string LinkedKey(Room r, SulfurousWetlandsPrefabs.Strip s, bool low)
        {
            char side = s.Vertical ? (low ? 'S' : 'N') : (low ? 'E' : 'W');
            int lane = s.CaptureLane - (s.Vertical ? r.X + r.Piece.BoxX : r.Y + r.Piece.BoxY);
            return side.ToString() + lane;
        }

        public static string CaptureIsLegal()
        {
            var plan = CapturePlan();
            var byId = new Dictionary<int, Room>();
            foreach (var r in plan.Rooms) byId[r.Piece.Id] = r;
            var laid = new Plan();
            foreach (var r in plan.Rooms) laid.Rooms.Add(r);
            foreach (var s in SulfurousWetlandsPrefabs.Strips)
            {
                Room low = byId[s.Low], high = byId[s.High];
                string exitKey = LinkedKey(low, s, true), entryKey = LinkedKey(high, s, false);
                var exit = Array.Find(low.Piece.Doors, d => Key(d) == exitKey);
                var entry = Array.Find(high.Piece.Doors, d => Key(d) == entryKey);
                if (exit == null || entry == null) return "no door for the bridge " + low.Piece.Name + " - " + high.Piece.Name;
                var at = Place(low, exit, high.Piece, entry, s);
                if (at.X != high.X || at.Y != high.Y) return "the bridge " + low.Piece.Name + " - " + high.Piece.Name + " puts the room elsewhere";
                var others = new Plan();
                foreach (var r in plan.Rooms)
                    if (r != high && !Array.Exists(SulfurousWetlandsPrefabs.Strips, o => o != s && (o.Low == high.Piece.Id && o.High == r.Piece.Id || o.High == high.Piece.Id && o.Low == r.Piece.Id)))
                        others.Rooms.Add(r);
                foreach (var b in plan.Bridges) if (b.Strip != s) others.Bridges.Add(b);
                var bridge = Lay(low, exit, s);
                if (!FitsAmong(others, low, high, bridge)) return "the bridge " + low.Piece.Name + " - " + high.Piece.Name + " comes too near another room";
            }
            return null;
        }

        private static bool FitsAmong(Plan others, Room from, Room room, Bridge bridge)
        {
            var plan = new Plan();
            foreach (var r in others.Rooms) plan.Rooms.Add(r);
            foreach (var b in others.Bridges)
            {
                int[] bb = b.Box;
                if (b.Strip.Rows.Length > 0 && !Touch(bb, room.Box, 0)) plan.Bridges.Add(b);
            }
            return Fits(plan, from, room, bridge);
        }

        private static JmMap Paint(Plan plan, out Summary summary)
        {
            var map = new JmMap(Width, Height);
            for (int i = 0; i < map.Ground.Length; i++) map.Ground[i] = Deep;
            var s = summary = new Summary { Capture = plan.Capture, Rooms = plan.Rooms.Count, Bridges = plan.Bridges.Count, WayRooms = plan.Way.Count - 2 };
            for (int layer = 0; layer < 3; layer++)
                foreach (var r in plan.Rooms)
                {
                    var rows = r.Piece.Rows;
                    for (int y = 0; y < rows.Length; y++)
                        for (int x = 0; x < r.Piece.Width; x++)
                        {
                            string g = Cell(SulfurousWetlandsPrefabs.Grounds, rows[y][2 * x]);
                            if (g == null || Layer(g) != layer) continue;
                            int i = map.Index(r.X + x, r.Y + y);
                            map.Ground[i] = g;
                            map.Object[i] = Cell(SulfurousWetlandsPrefabs.Objects, rows[y][2 * x + 1]);
                        }
                }
            foreach (var b in plan.Bridges)
            {
                for (int a = 0; a < b.Strip.Rows.Length; a++)
                    for (int c = 0; c < 3; c++)
                    {
                        string g = Cell(SulfurousWetlandsPrefabs.Grounds, b.Strip.Rows[a][2 * c]);
                        if (g == null) continue;
                        int i = b.Strip.Vertical ? map.Index(b.Lane + c, b.Start + a) : map.Index(b.Start + a, b.Lane + c);
                        map.Ground[i] = g;
                        map.Object[i] = Cell(SulfurousWetlandsPrefabs.Objects, b.Strip.Rows[a][2 * c + 1]);
                    }
                s.BridgeBoxes.Add(b.Box);
            }
            foreach (var r in plan.Rooms)
            {
                s.RoomNames.Add(r.Piece.Name);
                s.RoomBoxes.Add(r.Box);
                if (r.Piece.Kind == SulfurousWetlandsPrefabs.Kind.Start)
                {
                    s.StartBox = r.Box;
                    s.SpawnX = r.X - r.Piece.CaptureX + SulfurousWetlandsPrefabs.SpawnX;
                    s.SpawnY = r.Y - r.Piece.CaptureY + SulfurousWetlandsPrefabs.SpawnY;
                }
                if (r.Piece.Kind == SulfurousWetlandsPrefabs.Kind.Boss) s.BossBox = r.Box;
                foreach (var t in r.Piece.Things) Place(s, t.Name, r.X + t.X, r.Y + t.Y);
                foreach (var t in WorldStart)
                    if (InBox(t, r.Piece)) Place(s, t.Name, r.X - r.Piece.CaptureX + t.X, r.Y - r.Piece.CaptureY + t.Y);
            }
            if (plan.Capture)
                foreach (var t in WorldStart)
                    if (!plan.Rooms.Exists(r => InBox(t, r.Piece))) Place(s, t.Name, t.X, t.Y);
            foreach (var r in plan.Way) s.Way.Add(plan.Rooms.IndexOf(r));
            map.Region[map.Index((int)s.SpawnX, (int)s.SpawnY)] = "Spawn";
            return map;
        }

        private static bool InBox(Thing t, SulfurousWetlandsPrefabs.Piece p)
        {
            double x = t.X - p.CaptureX - p.BoxX, y = t.Y - p.CaptureY - p.BoxY;
            return x >= 0 && x < p.BoxWidth && y >= 0 && y < p.BoxHeight;
        }

        private static int Layer(string ground)
        {
            return ground == Deep ? 0 : ground == Shallow ? 1 : 2;
        }

        private static string Cell(string[] table, char c)
        {
            return table[SulfurousWetlandsPrefabs.Alphabet.IndexOf(c)];
        }

        private static void Place(Summary s, string name, double x, double y)
        {
            if (name == Boss) { s.BossX = x; s.BossY = y; }
            if (name == TreasureBoss) { s.TreasureX = x; s.TreasureY = y; }
            if (name == GoldFruit) { s.FruitX = x; s.FruitY = y; }
            s.Things.Add(new Thing { Name = name, X = x, Y = y });
            if (name.StartsWith("SulfW ") && name != "SulfW Fly" && name != "SulfW Dragonfly" && name != "SulfW Overlay Anchor")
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
