using System;
using System.Collections.Generic;

namespace wServer.realm.worlds
{
    public sealed class RoomDungeon
    {
        public enum Kind
        {
            Spawn,
            Plain,
            Star,
            Boss
        }

        public sealed class Style
        {
            public int Width = 256, Height = 256, Margin = 3, Lane = 5;
            public RoomPrefab[] Rooms;
            public int[] HallLengths;
            public bool SharedWalls;
            public Func<RoomPrefab, bool> IsStar = p => false;
            public Func<string, bool> FloorGround;
            public bool FlatMouths;
            public Action<string[,], string[,], int, int, bool> PaintLane;
            public Action<string[,], string[,], int, int, bool> PaintSide;
            public Func<string, bool> IsWall = o => o.EndsWith(" Wall");
            public Func<string, bool, bool, string> Mirrored = MadLabSided;
            public Func<Random, int> GapOnce;
            public int Slide = 6;
            public int Spacing = 0;
            public double StarChance;
        }

        private static string MadLabSided(string cell, bool mirrorX, bool mirrorY)
        {
            if (!mirrorX && !mirrorY) return cell;
            int bar = cell.IndexOf('|');
            if (bar < 0 || string.CompareOrdinal(cell, bar + 1, "MadLab ", 0, 7) != 0) return cell;
            string o = cell.Substring(bar + 1);
            if (!o.StartsWith("MadLab Warning ") && !o.StartsWith("MadLab Cables ")) return cell;
            int sp = o.LastIndexOf(' ');
            var dir = o.Substring(sp + 1).ToCharArray();
            for (int i = 0; i < dir.Length; i++)
            {
                if (mirrorX && dir[i] == 'L') dir[i] = 'R'; else if (mirrorX && dir[i] == 'R') dir[i] = 'L';
                else if (mirrorY && dir[i] == 'U') dir[i] = 'D'; else if (mirrorY && dir[i] == 'D') dir[i] = 'U';
            }
            return cell.Substring(0, bar + 1) + o.Substring(0, sp + 1) + new string(dir);
        }

        public sealed class Room
        {
            public RoomPrefab Prefab;
            public Kind Kind;
            public int X, Y;
            public bool MirrorX, MirrorY;
            internal Style Style;
            public int W { get { return Prefab.Width; } }
            public int H { get { return Prefab.Height; } }

            public string Cell(int mx, int my)
            {
                int x = mx - X, y = my - Y;
                if (x < 0 || y < 0 || x >= W || y >= H) return "|";
                if (MirrorX) x = W - 1 - x;
                if (MirrorY) y = H - 1 - y;
                return Style.Mirrored(Prefab.Cell(x, y), MirrorX, MirrorY);
            }

            public bool Floor(int mx, int my)
            {
                string[] c = Cell(mx, my).Split('|');
                return c[0].Length > 0 && Style.FloorGround(c[0]) && !Style.IsWall(c[1]);
            }

            public int SpotX { get { return X + (MirrorX ? W - 1 - Prefab.SpotX : Prefab.SpotX); } }
            public int SpotY { get { return Y + (MirrorY ? H - 1 - Prefab.SpotY : Prefab.SpotY); } }

            public bool Overlaps(int x, int y, int w, int h, int gap)
            {
                return X - gap < x + w && x < X + W + gap && Y - gap < y + h && y < Y + H + gap;
            }
        }

        public sealed class Hallway
        {
            public Room From, To;
            public int DX, DY;
            public int Start;
        }

        public readonly Style S;
        public List<Room> Rooms { get; } = new List<Room>();
        public List<Hallway> Hallways { get; } = new List<Hallway>();
        public Room Spawn, Boss;

        public RoomDungeon(Style style)
        {
            S = style;
        }

        private static readonly int[][] Ways = { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } };

        public Room NewRoom(RoomPrefab prefab, Kind kind)
        {
            return new Room { Prefab = prefab, Kind = kind, Style = S };
        }

        public int HallwaysOf(Room room)
        {
            return Hallways.FindAll(h => h.From == room || h.To == room).Count;
        }

        public Room AttachPlain(Room from, List<RoomPrefab> unused, Random random, bool stars)
        {
            if (stars && S.StarChance > 0 && pending == null) { pending = random.NextDouble() < S.StarChance; pendingTries = 0; }
            bool? wantStar = stars && S.StarChance > 0 ? pending : null;
            for (int tries = 0; tries < 12; tries++)
            {
                if (unused.Count == 0) unused.AddRange(S.Rooms);
                if (wantStar != null && !unused.Exists(p => S.IsStar(p) == wantStar.Value)) unused.AddRange(Array.FindAll(S.Rooms, p => S.IsStar(p) == wantStar.Value));
                var prefab = wantStar == null ? unused[random.Next(unused.Count)] : PickKind(unused, wantStar.Value, random);
                if (!stars && S.IsStar(prefab)) continue;
                int[] way = Ways[random.Next(Ways.Length)];
                Kind kind = S.IsStar(prefab) ? Kind.Star : Kind.Plain;
                Room room = Attach(from, prefab, kind, way[0], way[1], random.Next(2) == 0, random.Next(2) == 0, -1, random);
                if (room == null) continue;
                unused.Remove(prefab);
                if (wantStar != null) pending = null;
                return room;
            }
            if (wantStar != null && ++pendingTries >= 20) pending = null;
            return null;
        }

        private bool? pending;
        private int pendingTries;

        private RoomPrefab PickKind(List<RoomPrefab> unused, bool star, Random random)
        {
            var some = unused.FindAll(p => S.IsStar(p) == star);
            return some[random.Next(some.Count)];
        }

        public Room AttachAnyWay(Room from, RoomPrefab prefab, Kind kind, Random random)
        {
            for (int tries = 0; tries < 12; tries++)
            {
                int[] way = Ways[random.Next(Ways.Length)];
                Room room = Attach(from, prefab, kind, way[0], way[1], random.Next(2) == 0, random.Next(2) == 0, -1, random);
                if (room != null) return room;
            }
            return null;
        }

        private int Gap(Random random, bool rings)
        {
            int[] lengths = S.HallLengths;
            int length = lengths[random.Next(lengths.Length)];
            if (length <= 1 && S.SharedWalls && rings) return -1;
            return Math.Max(2, length) - 2;
        }

        private static bool OverlapsPastWall(Room from, Room room, int dx, int dy)
        {
            int x = room.X + (dx > 0 ? 1 : 0), y = room.Y + (dy > 0 ? 1 : 0);
            return from.Overlaps(x, y, room.W - (dx != 0 ? 1 : 0), room.H - (dy != 0 ? 1 : 0), 0);
        }

        public Room Attach(Room from, RoomPrefab prefab, Kind kind, int dx, int dy, bool mirrorX, bool mirrorY, int door, Random random)
        {
            int Lane = S.Lane;
            var room = new Room { Prefab = prefab, Kind = kind, MirrorX = mirrorX, MirrorY = mirrorY, Style = S };
            bool across = dx != 0;
            int step = dx + dy;
            int once = S.GapOnce != null ? S.GapOnce(random) : 0;
            for (int tries = 0; tries < 16; tries++)
            {
                int gap = S.GapOnce != null ? once : Gap(random, door < 0);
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
                    if (across) room.Y = from.Y + from.H / 2 - room.H / 2 + random.Next(-S.Slide, S.Slide + 1);
                    else room.X = from.X + from.W / 2 - room.W / 2 + random.Next(-S.Slide, S.Slide + 1);
                    lane = -1;
                }
                if (!Inside(room.X, room.Y, room.W, room.H)) continue;
                bool clash = false;
                foreach (Room other in Rooms)
                    if (other == from && gap < 0 ? OverlapsPastWall(from, room, dx, dy) : other.Overlaps(room.X, room.Y, room.W, room.H, S.Spacing)) { clash = true; break; }
                if (clash) continue;
                var good = new List<int>();
                int lo = across ? Math.Max(from.Y, room.Y) : Math.Max(from.X, room.X);
                int hi = across ? Math.Min(from.Y + from.H, room.Y + room.H) : Math.Min(from.X + from.W, room.X + room.W);
                for (int s = lo + 1; s + Lane < hi; s++)
                {
                    if (lane >= 0 && s != lane) continue;
                    bool ok = true;
                    for (int k = 0; k < Lane && ok; k++)
                        ok = Reaches(from, across, s + k) && Reaches(room, across, s + k);
                    if (ok && S.FlatMouths) ok = Flat(from, across, s, step) && Flat(room, across, s, -step);
                    if (ok) good.Add(s);
                }
                if (good.Count == 0) continue;
                good.Sort((a, b) => Math.Abs(a - (lo + hi - Lane) / 2).CompareTo(Math.Abs(b - (lo + hi - Lane) / 2)));
                int start = good[random.Next(Math.Min(3, good.Count))];
                var hall = new Hallway { From = from, To = room, DX = dx, DY = dy, Start = start };
                int hx, hy, hw, hh;
                HallBox(hall, out hx, out hy, out hw, out hh);
                foreach (Room other in Rooms)
                    if (other != from && other.Overlaps(hx, hy, hw, hh, S.Spacing)) { clash = true; break; }
                foreach (Hallway h in Hallways)
                {
                    int ox, oy, ow, oh;
                    HallBox(h, out ox, out oy, out ow, out oh);
                    if (ox - 1 < hx + hw && hx < ox + ow + 1 && oy - 1 < hy + hh && hy < oy + oh + 1) { clash = true; break; }
                    if (room.Overlaps(ox, oy, ow, oh, S.Spacing)) { clash = true; break; }
                }
                if (clash) continue;
                Rooms.Add(room);
                Hallways.Add(hall);
                return room;
            }
            return null;
        }

        private bool Flat(Room room, bool across, int start, int step)
        {
            int edge = LaneEdge(room, across, start, step);
            for (int k = 0; k < S.Lane; k++)
                if (LaneEdge(room, across, start + k, step) != edge) return false;
            foreach (int line in new[] { start - 1, start + S.Lane })
            {
                string o = across ? room.Cell(edge + step, line).Split('|')[1] : room.Cell(line, edge + step).Split('|')[1];
                if (!o.EndsWith(" Wall")) return false;
            }
            return true;
        }

        private static bool Reaches(Room room, bool across, int line)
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

        private void HallBox(Hallway h, out int x, out int y, out int w, out int hh)
        {
            Room a = h.From, b = h.To;
            if (h.DX != 0)
            {
                x = h.DX > 0 ? a.X + a.W : b.X + b.W;
                w = (h.DX > 0 ? b.X : a.X) - x;
                y = h.Start - 1;
                hh = S.Lane + 2;
            }
            else
            {
                y = h.DY > 0 ? a.Y + a.H : b.Y + b.H;
                hh = (h.DY > 0 ? b.Y : a.Y) - y;
                x = h.Start - 1;
                w = S.Lane + 2;
            }
        }

        public bool Inside(int x, int y, int w, int h)
        {
            return x >= S.Margin && y >= S.Margin && x + w <= S.Width - S.Margin && y + h <= S.Height - S.Margin;
        }

        public void Paint(string[,] ground, string[,] objects)
        {
            foreach (Room room in Rooms)
                for (int y = room.Y; y < room.Y + room.H; y++)
                    for (int x = room.X; x < room.X + room.W; x++)
                    {
                        string[] c = room.Cell(x, y).Split('|');
                        if (c[0].Length == 0 && c[1].Length == 0) continue;
                        ground[x, y] = c[0].Length > 0 ? c[0] : null;
                        objects[x, y] = c[1].Length > 0 ? c[1] : null;
                    }
            foreach (Hallway h in Hallways)
                Carve(ground, objects, h);
        }

        private void Carve(string[,] ground, string[,] objects, Hallway h)
        {
            int Lane = S.Lane;
            bool across = h.DX != 0;
            int step = h.DX + h.DY;
            Room from = h.From, to = h.To;
            int ea = Edge(from, across, h.Start, step), eb = Edge(to, across, h.Start, -step);
            for (int k = -1; k <= Lane; k++)
            {
                int line = h.Start + k;
                bool side = k < 0 || k == Lane;
                int a = ea, b = eb;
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
                    if (!side) S.PaintLane(ground, objects, x, y, ground[x, y] != null);
                    else S.PaintSide(ground, objects, x, y, t == ea + step || t == eb - step);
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

        private int Edge(Room room, bool across, int start, int step)
        {
            int best = step > 0 ? int.MaxValue : int.MinValue;
            for (int k = 0; k < S.Lane; k++)
            {
                int e = LaneEdge(room, across, start + k, step);
                best = step > 0 ? Math.Min(best, e) : Math.Max(best, e);
            }
            return best;
        }

        public struct Door
        {
            public char Side;
            public int Lane;
        }

        public static char Opposite(char side)
        {
            return side == 'N' ? 'S' : side == 'S' ? 'N' : side == 'W' ? 'E' : 'W';
        }

        public static List<Door> DoorsOf(Room r, Dictionary<string, string[]> slots)
        {
            var list = new List<Door>();
            string[] mine;
            if (!slots.TryGetValue(r.Prefab.Name, out mine)) return list;
            int lane = r.Style.Lane;
            foreach (string slot in mine)
            {
                char side = slot[0];
                int o = int.Parse(slot.Substring(1));
                if (side == 'N' || side == 'S')
                {
                    if (r.MirrorX) o = r.W - lane - o;
                    if (r.MirrorY) side = Opposite(side);
                    list.Add(new Door { Side = side, Lane = r.X + o });
                }
                else
                {
                    if (r.MirrorY) o = r.H - lane - o;
                    if (r.MirrorX) side = Opposite(side);
                    list.Add(new Door { Side = side, Lane = r.Y + o });
                }
            }
            return list;
        }

        public sealed class Doorways
        {
            public readonly RoomDungeon Layout;
            private readonly Dictionary<string, string[]> slots;
            public int Apart = 1;
            public int RoomGap = 1;
            public int? FromGap = 1;
            public int RingRows = 2;
            public Dictionary<Room, List<Door>> Used { get; } = new Dictionary<Room, List<Door>>();
            public List<int[]> HallBoxes { get; } = new List<int[]>();

            public Doorways(RoomDungeon layout, Dictionary<string, string[]> slots)
            {
                Layout = layout;
                this.slots = slots;
            }

            private List<Door> Free(Room r)
            {
                List<Door> used;
                Used.TryGetValue(r, out used);
                return DoorsOf(r, slots).FindAll(d => used == null || !used.Exists(u => u.Side == d.Side && Math.Abs(u.Lane - d.Lane) < Apart));
            }

            private void Use(Room r, Door d)
            {
                if (!Used.ContainsKey(r)) Used[r] = new List<Door>();
                Used[r].Add(d);
            }

            public int Degree(Room r)
            {
                List<Door> used;
                return Used.TryGetValue(r, out used) ? used.Count : 0;
            }

            public Room Attach(Room from, RoomPrefab prefab, Kind kind, int[] lengths, Random random, string sides = null, bool mirrorX = false, bool mirrorY = false)
            {
                int lane = Layout.S.Lane;
                var doors = Free(from).FindAll(d => sides == null || sides.IndexOf(d.Side) >= 0);
                for (int tries = 0; tries < 16 && doors.Count > 0; tries++)
                {
                    Door fd = doors[random.Next(doors.Count)];
                    var room = Layout.NewRoom(prefab, kind);
                    room.MirrorX = mirrorX && random.Next(2) == 0;
                    room.MirrorY = mirrorY && random.Next(2) == 0;
                    room.X = room.Y = 0;
                    var mine = DoorsOf(room, slots).FindAll(d => d.Side == Opposite(fd.Side));
                    if (mine.Count == 0) continue;
                    Door td = mine[random.Next(mine.Count)];
                    int gap = lengths[random.Next(lengths.Length)] - RingRows;
                    bool across = fd.Side == 'W' || fd.Side == 'E';
                    if (across) room.Y = fd.Lane - td.Lane;
                    else room.X = fd.Lane - td.Lane;
                    if (fd.Side == 'N') room.Y = from.Y - gap - room.H;
                    else if (fd.Side == 'S') room.Y = from.Y + from.H + gap;
                    else if (fd.Side == 'W') room.X = from.X - gap - room.W;
                    else room.X = from.X + from.W + gap;
                    if (!Layout.Inside(room.X, room.Y, room.W, room.H)) continue;
                    if (Layout.Rooms.Exists(o => (o != from || FromGap.HasValue) && o.Overlaps(room.X, room.Y, room.W, room.H, o == from ? FromGap.Value : RoomGap)))
                        continue;
                    int hx, hy, hw, hh;
                    if (across)
                    {
                        hx = fd.Side == 'E' ? from.X + from.W : room.X + room.W;
                        hw = (fd.Side == 'E' ? room.X : from.X) - hx;
                        hy = fd.Lane - 1;
                        hh = lane + 2;
                    }
                    else
                    {
                        hy = fd.Side == 'S' ? from.Y + from.H : room.Y + room.H;
                        hh = (fd.Side == 'S' ? room.Y : from.Y) - hy;
                        hx = fd.Lane - 1;
                        hw = lane + 2;
                    }
                    bool between = hw > 0 && hh > 0;
                    if (between && Layout.Rooms.Exists(o => o != from && o.Overlaps(hx, hy, hw, hh, 0))) continue;
                    if (HallBoxes.Exists(b => room.Overlaps(b[0], b[1], b[2], b[3], 0) ||
                        between && b[0] - 1 < hx + hw && hx < b[0] + b[2] + 1 && b[1] - 1 < hy + hh && hy < b[1] + b[3] + 1)) continue;
                    Layout.Rooms.Add(room);
                    Layout.Hallways.Add(new Hallway
                    {
                        From = from, To = room, Start = fd.Lane,
                        DX = fd.Side == 'E' ? 1 : fd.Side == 'W' ? -1 : 0, DY = fd.Side == 'S' ? 1 : fd.Side == 'N' ? -1 : 0
                    });
                    if (between) HallBoxes.Add(new[] { hx, hy, hw, hh });
                    Use(from, fd);
                    Use(room, new Door { Side = td.Side, Lane = td.Lane + (across ? room.Y : room.X) });
                    return room;
                }
                return null;
            }
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
