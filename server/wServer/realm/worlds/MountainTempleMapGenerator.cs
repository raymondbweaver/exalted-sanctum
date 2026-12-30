using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;

namespace wServer.realm.worlds
{
    public static class MountainTempleMapGenerator
    {
        public const int Width = 512, Height = 512;
        public const int WayRooms = 7;
        public const string Boss = "Daichi the Fallen", Chest = "MT Troom Chest", Lantern = "Lantern Opener", Shut = "Daichi Room Wall";

        public const int SealLeft = 10, SealRight = 16, SealTop = 23, SealBottom = 35;
        public const int TreasureDoorX = 25, StudyDoorX = 42, DoorTop = 10, DoorBottom = 14;

        public sealed class Thing
        {
            public string Name;
            public double X, Y;
        }

        public sealed class Summary
        {
            public bool Capture;
            public int Rooms, Links, WayRooms, Enemies;
            public double SpawnX, SpawnY, BossX, BossY, ChestX, ChestY;
            public int FinishX, FinishY;
            public List<string> RoomNames { get; } = new List<string>();
            public List<int[]> RoomBoxes { get; } = new List<int[]>();
            public List<int> Way { get; } = new List<int>();
            public List<double[]> Lanterns { get; } = new List<double[]>();
            public List<Thing> Things { get; } = new List<Thing>();
            public List<Thing> Crew { get; } = new List<Thing>();
        }

        private sealed class Room
        {
            public MountainTemplePrefabs.Piece Piece;
            public int X, Y;
            public readonly HashSet<string> Open = new HashSet<string>();
            public int[] Box { get { return new[] { X, Y, X + Piece.Width - 1, Y + Piece.Height - 1 }; } }
        }

        private sealed class Link
        {
            public MountainTemplePrefabs.Strip Strip;
            public int Lane, Start;
            public int[] Box
            {
                get
                {
                    int end = Start + Strip.Length - 1, wide = Lane + MountainTemplePrefabs.DoorWidth;
                    return Strip.Vertical ? new[] { Lane - 1, Start, wide, end } : new[] { Start, Lane - 1, end, wide };
                }
            }
        }

        private sealed class Plan
        {
            public readonly List<Room> Rooms = new List<Room>();
            public readonly List<Link> Links = new List<Link>();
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
#pragma warning disable S2245
            if (seed == MountainTemplePrefabs.CaptureSeed) return Paint(CapturePlan(), new Random(seed), out summary);
            for (int attempt = 0; attempt < 5000; attempt++)
            {
                var random = new Random(unchecked(seed + attempt * 7919));
                Plan plan = Lay(random);
                if (plan != null) return Paint(plan, random, out summary);
            }
#pragma warning restore S2245
            throw new InvalidOperationException("The Mountain Temple found no layout for seed " + seed + ".");
        }

        private static Plan Lay(Random random)
        {
            var plan = new Plan();
            var startPiece = Array.Find(MountainTemplePrefabs.All, p => p.Kind == MountainTemplePrefabs.Kind.Start);
            var start = new Room { Piece = startPiece, X = startPiece.CaptureX, Y = startPiece.CaptureY };
            plan.Rooms.Add(start);
            plan.Way.Add(start);
            var rooms = new List<MountainTemplePrefabs.Piece>(Array.FindAll(MountainTemplePrefabs.All, p => p.Kind == MountainTemplePrefabs.Kind.Room));
            var gardens = new List<MountainTemplePrefabs.Piece>(Array.FindAll(MountainTemplePrefabs.All, p => p.Kind == MountainTemplePrefabs.Kind.Garden));
            Shuffle(rooms, random);
            Shuffle(gardens, random);

            int gardenAt = 1 + random.Next(WayRooms - 2);
            Room at = start;
            for (int i = 0; i < WayRooms; i++)
            {
                at = TakeOne(plan, at, i == gardenAt ? gardens : rooms, true, random);
                if (at == null) return null;
                plan.Way.Add(at);
            }
            Room finish = AttachAny(plan, at, Array.Find(MountainTemplePrefabs.All, p => p.Kind == MountainTemplePrefabs.Kind.Finish), true, random);
            if (finish == null) return null;
            plan.Way.Add(finish);

            var lengths = new int[gardens.Count];
            for (int i = 0; i < rooms.Count; i++) lengths[i < lengths.Length ? i : random.Next(lengths.Length)]++;
            foreach (int length in lengths)
            {
                var from = plan.Rooms.FindAll(r => r != start && r != finish && Free(r).Count > 0);
                Shuffle(from, random);
                Room next = null;
                for (int k = 0; k < from.Count && next == null; k++) next = TakeOne(plan, from[k], rooms, false, random);
                for (int i = 1; i < length && next != null; i++) next = TakeOne(plan, next, rooms, false, random);
                if (next == null || TakeOne(plan, next, gardens, false, random) == null) return null;
            }
            return plan;
        }

        private static Room TakeOne(Plan plan, Room from, List<MountainTemplePrefabs.Piece> pieces, bool way, Random random)
        {
            for (int k = 0; k < pieces.Count; k++)
            {
                Room room = AttachAny(plan, from, pieces[k], way, random);
                if (room == null) continue;
                pieces.RemoveAt(k);
                return room;
            }
            return null;
        }

        private static Room AttachAny(Plan plan, Room from, MountainTemplePrefabs.Piece piece, bool way, Random random)
        {
            var exits = Free(from);
            Shuffle(exits, random);
            foreach (var exit in exits)
            {
                bool vertical = exit.Side == 'N' || exit.Side == 'S';
                var strips = new List<MountainTemplePrefabs.Strip>(Array.FindAll(MountainTemplePrefabs.Strips, s => s.Vertical == vertical
                    && LinkFits(s, from.Piece, piece, way) && !(IsLong(s) && plan.Links.Exists(l => l.Strip == s))));
                foreach (var entry in Array.FindAll(piece.Doors, d => d.Side == Opposite(exit.Side)))
                {
                    Shuffle(strips, random);
                    foreach (var strip in strips)
                    {
                        Room room = Place(from, exit, piece, entry, strip);
                        Link link = Lay(from, exit, strip);
                        if (!Fits(plan, from, room, link)) continue;
                        from.Open.Add(Key(exit));
                        room.Open.Add(Key(entry));
                        plan.Rooms.Add(room);
                        plan.Links.Add(link);
                        return room;
                    }
                }
            }
            return null;
        }

        private static bool IsLong(MountainTemplePrefabs.Strip s)
        {
            return s.Length > 2;
        }

        private static bool LinkFits(MountainTemplePrefabs.Strip s, MountainTemplePrefabs.Piece a, MountainTemplePrefabs.Piece b, bool way)
        {
            if (IsLong(s)) return way;
            bool garden = a.Kind == MountainTemplePrefabs.Kind.Garden || b.Kind == MountainTemplePrefabs.Kind.Garden;
            return garden ? s.Length == -1 || s.Length == 1 : s.Length >= 0;
        }

        private static Room Place(Room from, MountainTemplePrefabs.Door exit, MountainTemplePrefabs.Piece piece, MountainTemplePrefabs.Door entry,
            MountainTemplePrefabs.Strip strip)
        {
            int[] fb = from.Box;
            var room = new Room { Piece = piece, X = fb[0] + exit.Lane - entry.Lane, Y = fb[1] + exit.Lane - entry.Lane };
            switch (exit.Side)
            {
                case 'E': room.X = fb[2] + 1 + strip.Length; break;
                case 'W': room.X = fb[0] - strip.Length - piece.Width; break;
                case 'S': room.Y = fb[3] + 1 + strip.Length; break;
                default: room.Y = fb[1] - strip.Length - piece.Height; break;
            }
            return room;
        }

        private static Link Lay(Room from, MountainTemplePrefabs.Door exit, MountainTemplePrefabs.Strip strip)
        {
            int[] fb = from.Box;
            int lane = (strip.Vertical ? fb[0] : fb[1]) + exit.Lane;
            switch (exit.Side)
            {
                case 'E': return new Link { Strip = strip, Lane = lane, Start = fb[2] + 1 };
                case 'W': return new Link { Strip = strip, Lane = lane, Start = fb[0] - strip.Length };
                case 'S': return new Link { Strip = strip, Lane = lane, Start = fb[3] + 1 };
                default: return new Link { Strip = strip, Lane = lane, Start = fb[1] - strip.Length };
            }
        }

        private static bool Fits(Plan plan, Room from, Room room, Link link)
        {
            int[] box = room.Box, hall = link.Box;
            if (box[0] < 1 || box[1] < 1 || box[2] > Width - 2 || box[3] > Height - 2) return false;
            bool hasHall = link.Strip.Length > 0;
            foreach (var r in plan.Rooms)
            {
                if (Overlap(box, r.Box) > 1) return false;
                if (hasHall && r != from && Overlap(hall, r.Box) > 1) return false;
            }
            foreach (var l in plan.Links)
                if (l.Strip.Length > 0 && (Overlap(box, l.Box) > 1 || hasHall && Overlap(hall, l.Box) > 1)) return false;
            return true;
        }

        private static int Overlap(int[] a, int[] b)
        {
            int x = Math.Min(a[2], b[2]) - Math.Max(a[0], b[0]) + 1, y = Math.Min(a[3], b[3]) - Math.Max(a[1], b[1]) + 1;
            return Math.Max(0, Math.Min(x, y));
        }

        private static List<MountainTemplePrefabs.Door> Free(Room r)
        {
            return new List<MountainTemplePrefabs.Door>(Array.FindAll(r.Piece.Doors, d => !r.Open.Contains(Key(d))));
        }

        private static char Opposite(char side)
        {
            return side == 'N' ? 'S' : side == 'S' ? 'N' : side == 'W' ? 'E' : 'W';
        }

        private static string Key(MountainTemplePrefabs.Door d)
        {
            return d.Side.ToString() + d.Lane;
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
            foreach (var p in MountainTemplePrefabs.All)
            {
                var r = new Room { Piece = p, X = p.CaptureX, Y = p.CaptureY };
                foreach (var d in p.Doors) if (d.Linked) r.Open.Add(Key(d));
                plan.Rooms.Add(r);
                if (p.Id <= WayRooms + 1) plan.Way.Add(r);
            }
            foreach (var s in MountainTemplePrefabs.Strips)
            {
                int[] low = plan.Rooms[s.Low].Box;
                plan.Links.Add(new Link { Strip = s, Lane = s.CaptureLane, Start = (s.Vertical ? low[3] : low[2]) + 1 });
            }
            return plan;
        }

        public static string CaptureIsLegal()
        {
            var plan = CapturePlan();
            foreach (var link in plan.Links)
            {
                var s = link.Strip;
                Room low = plan.Rooms[s.Low], high = plan.Rooms[s.High];
                string pair = low.Piece.Name + " - " + high.Piece.Name;
                char side = s.Vertical ? 'S' : 'E';
                var exit = Array.Find(low.Piece.Doors, d => d.Side == side && d.Linked && Lay(low, d, s).Lane == s.CaptureLane);
                var entry = Array.Find(high.Piece.Doors, d => d.Side == Opposite(side) && d.Linked);
                if (exit == null || entry == null) return "no door for " + pair;
                var at = Place(low, exit, high.Piece, entry, s);
                if (at.X != high.X || at.Y != high.Y) return pair + " puts the room elsewhere";
                if (!LinkFits(s, low.Piece, high.Piece, plan.Way.Contains(low) && plan.Way.Contains(high))) return pair + " is a link the rules do not lay";
                var others = new Plan();
                foreach (var r in plan.Rooms) if (r != high) others.Rooms.Add(r);
                foreach (var l in plan.Links) if (l != link) others.Links.Add(l);
                if (!Fits(others, low, high, link)) return pair + " comes too near another room";
            }
            return null;
        }

        private static JmMap Paint(Plan plan, Random random, out Summary summary)
        {
            var map = new JmMap(Width, Height);
            var s = summary = new Summary { Capture = plan.Capture, Rooms = plan.Rooms.Count, Links = plan.Links.Count, WayRooms = plan.Way.Count - 2 };
            foreach (var r in plan.Rooms)
                for (int y = 0; y < r.Piece.Height; y++)
                    PaintRow(map, r.Piece.Rows[y], r.X, r.Y + y, 1, 0);
            foreach (var l in plan.Links)
            {
                int[] box = l.Box;
                for (int i = 0; i < l.Strip.Rows.Length; i++)
                    if (l.Strip.Vertical) PaintRow(map, l.Strip.Rows[i], box[0], box[1] + i, 1, 0);
                    else PaintRow(map, l.Strip.Rows[i], box[0] + i, box[1], 0, 1);
                foreach (var t in l.Strip.Things) s.Things.Add(new Thing { Name = t.Name, X = box[0] + t.X, Y = box[1] + t.Y });
            }
            foreach (var r in plan.Rooms)
                foreach (var d in r.Piece.Doors)
                    if (r.Open.Contains(Key(d))) OpenDoor(map, r, d);
            foreach (var r in plan.Rooms)
            {
                s.RoomNames.Add(r.Piece.Name);
                s.RoomBoxes.Add(r.Box);
                foreach (var t in r.Piece.Things) Put(s, t.Name, r.X + t.X, r.Y + t.Y);
                if (r.Piece.Kind == MountainTemplePrefabs.Kind.Start)
                {
                    s.SpawnX = r.X - r.Piece.CaptureX + MountainTemplePrefabs.SpawnX;
                    s.SpawnY = r.Y - r.Piece.CaptureY + MountainTemplePrefabs.SpawnY;
                }
                if (r.Piece.Kind == MountainTemplePrefabs.Kind.Finish) { s.FinishX = r.X; s.FinishY = r.Y; }
                Man(s, map, r, plan.Capture, random);
            }
            s.Enemies = s.Crew.Count;
            foreach (var r in plan.Way) s.Way.Add(plan.Rooms.IndexOf(r));
            map.Region[map.Index((int)s.SpawnX, (int)s.SpawnY)] = "Spawn";
            return map;
        }

        private static void PaintRow(JmMap map, string row, int x, int y, int dx, int dy)
        {
            for (int c = 0; c < row.Length / 2; c++)
            {
                string g = MountainTemplePrefabs.Grounds[MountainTemplePrefabs.Alphabet.IndexOf(row[2 * c])];
                if (g == null) continue;
                int i = map.Index(x + c * dx, y + c * dy);
                map.Ground[i] = g;
                map.Object[i] = MountainTemplePrefabs.Objects[MountainTemplePrefabs.Alphabet.IndexOf(row[2 * c + 1])];
            }
        }

        private static void OpenDoor(JmMap map, Room r, MountainTemplePrefabs.Door d)
        {
            int[] b = r.Box;
            for (int k = 0; k < MountainTemplePrefabs.DoorWidth; k++)
            {
                int x = d.Side == 'W' ? b[0] : d.Side == 'E' ? b[2] : b[0] + d.Lane + k, y = d.Side == 'N' ? b[1] : d.Side == 'S' ? b[3] : b[1] + d.Lane + k;
                map.Ground[map.Index(x, y)] = MountainTemplePrefabs.DoorGround;
                map.Object[map.Index(x, y)] = null;
            }
        }

        private static void Put(Summary s, string name, double x, double y)
        {
            if (name == Boss) { s.BossX = x; s.BossY = y; }
            if (name == Chest) { s.ChestX = x; s.ChestY = y; }
            if (name == Lantern) s.Lanterns.Add(new[] { x, y });
            s.Things.Add(new Thing { Name = name, X = x, Y = y });
        }

        private static readonly string[] RoomPool = Pool("Corrupted Spearman", 6, "Corrupted Bowman", 3, "Corrupted Caster", 3, "Corrupted Monk", 3, "Corrupted Spawn", 2);
        private static readonly string[] GardenPool = Pool("Corrupted Spawn", 7, "Corrupted Spearman", 5, "Corrupted Bowman", 4);
        public const string Armor = "Corrupted Armor", Mini = "Mini Corrupted Armor";
        public const int Minis = 3;

        private static string[] Pool(params object[] parts)
        {
            var pool = new List<string>();
            for (int i = 0; i < parts.Length; i += 2)
                for (int k = 0; k < (int)parts[i + 1]; k++) pool.Add((string)parts[i]);
            return pool.ToArray();
        }

        private static void Man(Summary s, JmMap map, Room r, bool capture, Random random)
        {
            int left = r.Piece.Crew;
            if (left == 0) return;
            bool garden = r.Piece.Kind == MountainTemplePrefabs.Kind.Garden, armed = false;
            if (capture)
                foreach (var t in r.Piece.Met)
                {
                    s.Crew.Add(new Thing { Name = t.Name, X = r.X + t.X, Y = r.Y + t.Y });
                    armed |= t.Name == Armor;
                    left--;
                }
            var free = FreeCells(map, r);
            if (garden && !armed)
            {
                var spot = free[random.Next(free.Count)];
                s.Crew.Add(new Thing { Name = Armor, X = spot[0] + 0.5, Y = spot[1] + 0.5 });
                var near = free.FindAll(c => c != spot && Math.Abs(c[0] - spot[0]) <= 3 && Math.Abs(c[1] - spot[1]) <= 3);
                for (int k = 0; k < Minis; k++)
                {
                    var c = near.Count > 0 ? near[random.Next(near.Count)] : spot;
                    s.Crew.Add(new Thing { Name = Mini, X = c[0] + 0.5, Y = c[1] + 0.5 });
                }
                left -= 1 + Minis;
            }
            var pool = garden ? GardenPool : RoomPool;
            for (; left > 0; left--)
            {
                var c = free[random.Next(free.Count)];
                s.Crew.Add(new Thing { Name = pool[random.Next(pool.Length)], X = c[0] + 0.5, Y = c[1] + 0.5 });
            }
        }

        private static List<int[]> FreeCells(JmMap map, Room r)
        {
            int[] b = r.Box;
            var seen = new HashSet<int>();
            var queue = new Queue<int[]>();
            foreach (var d in r.Piece.Doors)
                if (r.Open.Contains(Key(d)))
                    queue.Enqueue(new[] { d.Side == 'W' ? b[0] : d.Side == 'E' ? b[2] : b[0] + d.Lane + 1, d.Side == 'N' ? b[1] : d.Side == 'S' ? b[3] : b[1] + d.Lane + 1 });
            var free = new List<int[]>();
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                if (c[0] < b[0] || c[0] > b[2] || c[1] < b[1] || c[1] > b[3] || !Walkable(map, c[0], c[1]) || !seen.Add(map.Index(c[0], c[1]))) continue;
                if (c[0] > b[0] + 2 && c[0] < b[2] - 2 && c[1] > b[1] + 2 && c[1] < b[3] - 2) free.Add(c);
                queue.Enqueue(new[] { c[0] + 1, c[1] });
                queue.Enqueue(new[] { c[0] - 1, c[1] });
                queue.Enqueue(new[] { c[0], c[1] + 1 });
                queue.Enqueue(new[] { c[0], c[1] - 1 });
            }
            return free;
        }

        public static bool Walkable(JmMap map, int x, int y)
        {
            int i = map.Index(x, y);
            return !MountainTemplePrefabs.GroundBlocks[Math.Max(0, Array.IndexOf(MountainTemplePrefabs.Grounds, map.Ground[i]))]
                && !MountainTemplePrefabs.ObjectBlocks[Math.Max(0, Array.IndexOf(MountainTemplePrefabs.Objects, map.Object[i]))];
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
