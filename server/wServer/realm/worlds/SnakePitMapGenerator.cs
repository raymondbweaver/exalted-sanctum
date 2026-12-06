using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;

namespace wServer.realm.worlds
{
    public static class SnakePitMapGenerator
    {
        public const int Width = 128, Height = 128;
        public const int Margin = 3;
        public const int Lane = 4;
        public const int Route = 5;
        public const string Hall = "SP Hall Tile", Breakable = "SP Destructible Wall", PathWall = "SP Wall Path", EndWall = "SP Wall End";
        public const string UnderWall = "Composite", Boss = "Stheno the Snake Queen", Button = "Snakepit Button";
        private static readonly HashSet<string> Walls = new HashSet<string> { "SP Wall Decor", "SP Wall Candles", "SP Wall Plain", PathWall, EndWall };

        public sealed class Summary
        {
            public int Rooms, Route, Hallways, Treasures, Enemies, Breakables;
            public int SpawnX, SpawnY, BossX, BossY;
            public readonly List<int[]> Buttons = new List<int[]>();
        }

        private enum Kind
        {
            Spawn,
            Plain,
            Boss,
            Treasure
        }

        private sealed class Room
        {
            public SnakePitPrefabs.Prefab Prefab;
            public Kind Kind;
            public int X, Y;
            public bool MirrorX, MirrorY;
            public int W { get { return Prefab.Width; } }
            public int H { get { return Prefab.Height; } }

            public string Cell(int mx, int my)
            {
                int x = mx - X, y = my - Y;
                if (x < 0 || y < 0 || x >= W || y >= H) return "|";
                if (MirrorX) x = W - 1 - x;
                if (MirrorY) y = H - 1 - y;
                string cell = Prefab.Cell(x, y);
                if (MirrorX && cell.EndsWith("|Snakepit Dart Thrower")) return cell + " 2";
                if (MirrorX && cell.EndsWith("|Snakepit Dart Thrower 2")) return cell.Substring(0, cell.Length - 2);
                return cell;
            }

            public bool Floor(int mx, int my)
            {
                string[] c = Cell(mx, my).Split('|');
                return c[0].Length > 0 && c[0] != UnderWall && !Walls.Contains(c[1]) && c[1] != Breakable;
            }

            public int SpotX { get { return X + (MirrorX ? W - 1 - Prefab.SpotX : Prefab.SpotX); } }
            public int SpotY { get { return Y + (MirrorY ? H - 1 - Prefab.SpotY : Prefab.SpotY); } }

            public bool Overlaps(int x, int y, int w, int h, int gap)
            {
                return X - gap < x + w && x < X + W + gap && Y - gap < y + h && y < Y + H + gap;
            }
        }

        private sealed class Hallway
        {
            public Room From, To;
            public int DX, DY;
            public int Start;
        }

        private sealed class Layout
        {
            public readonly List<Room> Rooms = new List<Room>();
            public readonly List<Hallway> Hallways = new List<Hallway>();
            public Room Spawn, Boss;
        }

        private const int BossSouthLane = 5, BossNorthLane = 11, TreasureLane = 27;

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
                Layout layout = BuildLayout(random);
                if (layout != null) return Paint(layout, out summary);
            }
            throw new InvalidOperationException("The Snake Pit found no layout for seed " + seed + ".");
        }

        private static readonly int[][] Ways = { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } };

        private static Layout BuildLayout(Random random)
        {
            var layout = new Layout();
            var spawn = new Room { Prefab = SnakePitPrefabs.Spawn, Kind = Kind.Spawn };
            spawn.X = Width / 2 - spawn.W / 2 + random.Next(-30, 31);
            spawn.Y = Height / 2 - spawn.H / 2 + random.Next(-30, 31);
            if (!Inside(spawn.X, spawn.Y, spawn.W, spawn.H)) return null;
            layout.Spawn = spawn;
            layout.Rooms.Add(spawn);

            var unused = new List<SnakePitPrefabs.Prefab>(SnakePitPrefabs.Rooms);
            Room parent = spawn;
            for (int i = 0; i < Route; i++)
            {
                Room next = AttachPlain(layout, parent, unused, random);
                if (next == null) return null;
                parent = next;
            }
            Room boss = null;
            foreach (int dy in random.Next(2) == 0 ? new[] { 1, -1 } : new[] { -1, 1 })
            {
                boss = Attach(layout, parent, SnakePitPrefabs.Boss, Kind.Boss, 0, dy, false, false, dy > 0 ? BossNorthLane : BossSouthLane, random);
                if (boss != null) break;
            }
            if (boss == null) return null;
            layout.Boss = boss;

            int side = random.Next(2, 6);
            for (int tries = 0; tries < 40 && side > 0; tries++)
            {
                Room from = layout.Rooms[random.Next(layout.Rooms.Count)];
                if (from.Kind == Kind.Boss || from.Kind == Kind.Treasure) continue;
                if (AttachPlain(layout, from, unused, random) != null) side--;
            }
            int roll = random.Next(10), treasures = roll < 4 ? 0 : roll < 6 ? 1 : 2;
            for (int tries = 0; tries < 40 && treasures > 0; tries++)
            {
                Room from = layout.Rooms[random.Next(layout.Rooms.Count)];
                if (from.Kind == Kind.Boss || from.Kind == Kind.Treasure) continue;
                bool east = random.Next(2) == 0;
                if (Attach(layout, from, SnakePitPrefabs.Treasure, Kind.Treasure, east ? 1 : -1, 0, east, false, TreasureLane, random) != null) treasures--;
            }
            return layout;
        }

        private static Room AttachPlain(Layout layout, Room from, List<SnakePitPrefabs.Prefab> unused, Random random)
        {
            for (int tries = 0; tries < 12; tries++)
            {
                if (unused.Count == 0) unused.AddRange(SnakePitPrefabs.Rooms);
                var prefab = unused[random.Next(unused.Count)];
                int[] way = Ways[random.Next(Ways.Length)];
                Room room = Attach(layout, from, prefab, Kind.Plain, way[0], way[1], random.Next(2) == 0, random.Next(2) == 0, -1, random);
                if (room == null) continue;
                unused.Remove(prefab);
                return room;
            }
            return null;
        }

        private static Room Attach(Layout layout, Room from, SnakePitPrefabs.Prefab prefab, Kind kind, int dx, int dy, bool mirrorX, bool mirrorY,
            int door, Random random)
        {
            var room = new Room { Prefab = prefab, Kind = kind, MirrorX = mirrorX, MirrorY = mirrorY };
            int gap = random.Next(3, 5);
            bool across = dx != 0;
            for (int tries = 0; tries < 16; tries++)
            {
                if (dx > 0) room.X = from.X + from.W + gap;
                else if (dx < 0) room.X = from.X - gap - room.W;
                if (dy > 0) room.Y = from.Y + from.H + gap;
                else if (dy < 0) room.Y = from.Y - gap - room.H;
                int lane;
                if (door >= 0)
                {
                    int span = across ? from.H : from.W;
                    int local = across ? (mirrorY ? room.H - Lane - door : door) : (mirrorX ? room.W - Lane - door : door);
                    lane = (across ? from.Y : from.X) + 2 + random.Next(Math.Max(1, span - Lane - 4));
                    if (across) room.Y = lane - local;
                    else room.X = lane - local;
                }
                else
                {
                    if (across) room.Y = from.Y + from.H / 2 - room.H / 2 + random.Next(-4, 5);
                    else room.X = from.X + from.W / 2 - room.W / 2 + random.Next(-4, 5);
                    lane = -1;
                }
                if (!Inside(room.X, room.Y, room.W, room.H)) continue;
                bool clash = false;
                foreach (Room other in layout.Rooms)
                    if (other.Overlaps(room.X, room.Y, room.W, room.H, 1)) { clash = true; break; }
                if (clash) continue;
                var good = new List<int>();
                int lo = across ? Math.Max(from.Y, room.Y) : Math.Max(from.X, room.X);
                int hi = across ? Math.Min(from.Y + from.H, room.Y + room.H) : Math.Min(from.X + from.W, room.X + room.W);
                for (int s = lo + 1; s + Lane < hi; s++)
                {
                    if (lane >= 0 && s != lane) continue;
                    bool ok = true;
                    for (int k = 0; k < Lane && ok; k++)
                        ok = Reaches(from, across, s + k, dx + dy > 0) && Reaches(room, across, s + k, dx + dy < 0);
                    if (ok) good.Add(s);
                }
                if (good.Count == 0) continue;
                good.Sort((a, b) => Math.Abs(a - (lo + hi - Lane) / 2).CompareTo(Math.Abs(b - (lo + hi - Lane) / 2)));
                int start = good[random.Next(Math.Min(3, good.Count))];
                var hall = new Hallway { From = from, To = room, DX = dx, DY = dy, Start = start };
                int hx, hy, hw, hh;
                HallBox(hall, out hx, out hy, out hw, out hh);
                foreach (Room other in layout.Rooms)
                    if (other != from && other.Overlaps(hx, hy, hw, hh, 1)) { clash = true; break; }
                foreach (Hallway h in layout.Hallways)
                {
                    int ox, oy, ow, oh;
                    HallBox(h, out ox, out oy, out ow, out oh);
                    if (ox - 1 < hx + hw && hx < ox + ow + 1 && oy - 1 < hy + hh && hy < oy + oh + 1) { clash = true; break; }
                    if (room.Overlaps(ox, oy, ow, oh, 1)) { clash = true; break; }
                }
                if (clash) continue;
                layout.Rooms.Add(room);
                layout.Hallways.Add(hall);
                return room;
            }
            return null;
        }

        private static bool Reaches(Room room, bool across, int line, bool fromFarSide)
        {
            if (across)
            {
                if (line < room.Y || line >= room.Y + room.H) return false;
                for (int x = room.X; x < room.X + room.W; x++)
                    if (room.Floor(x, line)) return true;
            }
            else
            {
                if (line < room.X || line >= room.X + room.W) return false;
                for (int y = room.Y; y < room.Y + room.H; y++)
                    if (room.Floor(line, y)) return true;
            }
            return false;
        }

        private static void HallBox(Hallway h, out int x, out int y, out int w, out int hh)
        {
            Room a = h.From, b = h.To;
            if (h.DX != 0)
            {
                x = h.DX > 0 ? a.X + a.W : b.X + b.W;
                w = (h.DX > 0 ? b.X : a.X) - x;
                y = h.Start - 1;
                hh = Lane + 2;
            }
            else
            {
                y = h.DY > 0 ? a.Y + a.H : b.Y + b.H;
                hh = (h.DY > 0 ? b.Y : a.Y) - y;
                x = h.Start - 1;
                w = Lane + 2;
            }
        }

        private static bool Inside(int x, int y, int w, int h)
        {
            return x >= Margin && y >= Margin && x + w <= Width - Margin && y + h <= Height - Margin;
        }

        private static JmMap Paint(Layout layout, out Summary summary)
        {
            var ground = new string[Width, Height];
            var objects = new string[Width, Height];
            summary = new Summary { Rooms = layout.Rooms.Count, Hallways = layout.Hallways.Count, Route = Route };
            foreach (Room room in layout.Rooms)
            {
                for (int y = room.Y; y < room.Y + room.H; y++)
                    for (int x = room.X; x < room.X + room.W; x++)
                    {
                        string[] c = room.Cell(x, y).Split('|');
                        if (c[0].Length == 0 && c[1].Length == 0) continue;
                        ground[x, y] = c[0].Length > 0 ? c[0] : null;
                        objects[x, y] = c[1].Length > 0 ? c[1] : null;
                    }
                if (room.Kind == Kind.Treasure)
                {
                    summary.Treasures++;
                    summary.Buttons.Add(new[] { room.SpotX, room.SpotY });
                }
            }
            foreach (Hallway h in layout.Hallways)
                Carve(ground, objects, h);

            var map = new JmMap(Width, Height);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int index = map.Index(x, y);
                    map.Ground[index] = ground[x, y];
                    map.Object[index] = objects[x, y];
                    if (objects[x, y] == Breakable) summary.Breakables++;
                    else if (objects[x, y] != null && Enemies.Contains(objects[x, y])) summary.Enemies++;
                }
            Room s = layout.Spawn;
            summary.SpawnX = s.SpotX;
            summary.SpawnY = s.SpotY;
            int spawn = map.Index(s.SpotX, s.SpotY);
            map.Object[spawn] = "Portal of Cowardice";
            map.Region[spawn] = "Spawn";
            summary.BossX = layout.Boss.SpotX;
            summary.BossY = layout.Boss.SpotY;
            return map;
        }

        private static readonly HashSet<string> Enemies = new HashSet<string>
        {
            "Pit Snake", "Pit Viper", "Yellow Python", "Brown Python", "Fire Python", "Greater Pit Snake", "Greater Pit Viper", Boss
        };

        private static void Carve(string[,] ground, string[,] objects, Hallway h)
        {
            bool across = h.DX != 0;
            int step = h.DX + h.DY;
            Room from = h.From, to = h.To;
            for (int k = -1; k <= Lane; k++)
            {
                int line = h.Start + k;
                bool side = k < 0 || k == Lane;
                int a = Edge(from, across, h.Start, step), b = Edge(to, across, h.Start, -step);
                int first = Math.Min(a, b), last = Math.Max(a, b);
                if (!side)
                {
                    a = LaneEdge(from, across, line, step);
                    b = LaneEdge(to, across, line, -step);
                    first = Math.Min(a, b) + 1;
                    last = Math.Max(a, b) - 1;
                }
                for (int t = first; t <= last; t++)
                {
                    int x = across ? t : line, y = across ? line : t;
                    if (!side)
                    {
                        ground[x, y] = Hall;
                        objects[x, y] = Breakable;
                    }
                    else if (ground[x, y] == null)
                    {
                        ground[x, y] = UnderWall;
                        objects[x, y] = PathWall;
                    }
                    else if (objects[x, y] != null && Walls.Contains(objects[x, y]) && objects[x, y] != PathWall)
                        objects[x, y] = EndWall;
                }
            }
        }

        private static int LaneEdge(Room room, bool across, int line, int step)
        {
            int lo = across ? room.X : room.Y, hi = lo + (across ? room.W : room.H) - 1;
            if (step > 0)
            {
                for (int t = hi; t >= lo; t--)
                    if (across ? room.Floor(t, line) : room.Floor(line, t)) return t;
            }
            else
            {
                for (int t = lo; t <= hi; t++)
                    if (across ? room.Floor(t, line) : room.Floor(line, t)) return t;
            }
            return step > 0 ? lo : hi;
        }

        private static int Edge(Room room, bool across, int start, int step)
        {
            int best = step > 0 ? int.MaxValue : int.MinValue;
            for (int k = 0; k < Lane; k++)
            {
                int e = LaneEdge(room, across, start + k, step);
                best = step > 0 ? Math.Min(best, e) : Math.Max(best, e);
            }
            return best;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
