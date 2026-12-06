using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;

namespace wServer.realm.worlds
{
    public static class CursedLibraryMapGenerator
    {
        public const int Width = 256, Height = 256;
        public const int Margin = 3;
        public const int Lane = 5;
        public const int Route = 7;
        public const int Branches = 4;
        public const int MinRooms = 14, MaxRooms = 18;
        public const string Hall = "Library Slabs Very Dark", DoorGround = "Library Tile Dark", Shelf = "Library Bookshelf", UnderWall = "Space";
        public const string Switch = "Library Switch Corrupted", SecretWall = "Library Corrupt Flame Wall";
        public const string Boss = "Library Avalon the Archivist";

        public enum Kind
        {
            Spawn,
            Hub,
            Plain,
            Maze,
            Switch,
            Boss
        }

        public sealed class RoomInfo
        {
            public Kind Kind;
            public string Prefab;
            public int X, Y, W, H, Distance, Degree;
            public int CentreX, CentreY;
        }

        public sealed class Summary
        {
            public int Rooms, Hallways, Enemies, DeadEnds, SwitchDeadEnds;
            public int MazeDistance = -1, BossDistance = -1;
            public int SpawnX, SpawnY, BossX, BossY, SecretX, SecretY, EyeX, EyeY;
            public readonly List<int[]> SwitchSpots = new List<int[]>();
            public readonly List<RoomInfo> RoomList = new List<RoomInfo>();
        }

        private sealed class MapDoor
        {
            public char Side;
            public int X, Y;
        }

        private sealed class Room
        {
            public CursedLibraryPrefabs.Prefab Prefab;
            public Kind Kind;
            public int X, Y;
            public bool MirrorX, MirrorY;
            public int Distance;
            public readonly List<int> Used = new List<int>();
            public int W { get { return Prefab.Width; } }
            public int H { get { return Prefab.Height; } }

            public string Cell(int mx, int my)
            {
                int x = mx - X, y = my - Y;
                if (x < 0 || y < 0 || x >= W || y >= H) return "|";
                if (MirrorX) x = W - 1 - x;
                if (MirrorY) y = H - 1 - y;
                return Prefab.Cell(x, y);
            }

            public MapDoor Local(int i)
            {
                var d = Prefab.Doors[i];
                char side = d.Side;
                int x = d.X, y = d.Y;
                bool along = side == 'N' || side == 'S';
                if (MirrorX)
                {
                    if (side == 'E') side = 'W'; else if (side == 'W') side = 'E';
                    x = along ? W - 1 - (x + Lane - 1) : W - 1 - x;
                }
                if (MirrorY)
                {
                    if (side == 'N') side = 'S'; else if (side == 'S') side = 'N';
                    y = along ? H - 1 - y : H - 1 - (y + Lane - 1);
                }
                return new MapDoor { Side = side, X = x, Y = y };
            }

            public MapDoor OnMap(int i)
            {
                var d = Local(i);
                return new MapDoor { Side = d.Side, X = X + d.X, Y = Y + d.Y };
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
            public MapDoor Door;
            public int Length;
        }

        private sealed class Layout
        {
            public readonly List<Room> Rooms = new List<Room>();
            public readonly List<Hallway> Hallways = new List<Hallway>();
            public Room Spawn, Boss, Maze;
        }

        private static readonly CursedLibraryPrefabs.Prefab[] Hubs =
            Array.FindAll(CursedLibraryPrefabs.Rooms, p => p.Distance == 1);
        private static readonly CursedLibraryPrefabs.Prefab[] SwitchRooms =
            Array.FindAll(CursedLibraryPrefabs.Rooms, p => p.Switches > 0 && p.Distance != 1);
        private static readonly CursedLibraryPrefabs.Prefab[] Through =
            Array.FindAll(CursedLibraryPrefabs.Rooms, p => p.Switches == 0 && p.Distance != 1 && p.Doors.Length >= 2);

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
            throw new InvalidOperationException("The Cursed Library found no layout for seed " + seed + ".");
        }

        private static Layout BuildLayout(Random random)
        {
            var layout = new Layout();
            var spawnPrefab = CursedLibraryPrefabs.Spawns[random.Next(CursedLibraryPrefabs.Spawns.Length)];
            var spawn = new Room { Prefab = spawnPrefab, Kind = Kind.Spawn };
            spawn.X = Margin + 30 + random.Next(Width - 2 * Margin - 60 - spawn.W);
            spawn.Y = Margin + 30 + random.Next(Height - 2 * Margin - 60 - spawn.H);
            layout.Spawn = spawn;
            layout.Rooms.Add(spawn);

            var unused = new List<CursedLibraryPrefabs.Prefab>(Through);
            Room hub = Attach(layout, spawn, 0, Hubs[random.Next(Hubs.Length)], Kind.Hub, random);
            if (hub == null) return null;

            int mazeAt = 2 + random.Next(Route - 2);
            Room prev = hub;
            for (int distance = 2; distance < Route; distance++)
            {
                Room next = distance == mazeAt
                    ? AttachAny(layout, prev, new[] { CursedLibraryPrefabs.Mazes[random.Next(CursedLibraryPrefabs.Mazes.Length)] }, Kind.Maze, random, null)
                    : AttachAny(layout, prev, unused.ToArray(), Kind.Plain, random, unused);
                if (next == null) return null;
                if (next.Kind == Kind.Maze) layout.Maze = next;
                prev = next;
            }
            Room boss = AttachAny(layout, prev, CursedLibraryPrefabs.Bosses, Kind.Boss, random, null);
            if (boss == null) return null;
            layout.Boss = boss;

            int between = random.Next(MinRooms, MaxRooms + 1) - (Route + 1) - Branches;
            var counts = new int[Branches];
            for (int i = 0; i < between; i++)
            {
                int b = random.Next(Branches);
                if (counts[b] < 3) counts[b]++;
                else i--;
            }
            var switchesLeft = new List<CursedLibraryPrefabs.Prefab>(SwitchRooms);
            for (int b = 0; b < Branches; b++)
            {
                Room root = null;
                if (b == 0 && layout.Maze != null)
                    root = layout.Maze;
                else
                {
                    var roots = layout.Rooms.FindAll(r => (r.Kind == Kind.Hub || r.Kind == Kind.Plain || r.Kind == Kind.Maze) &&
                                                          r.Distance < Route && FreeDoors(r).Count > 0);
                    if (roots.Count == 0) return null;
                    root = roots[random.Next(roots.Count)];
                }
                Room at = root;
                for (int k = 0; k < counts[b]; k++)
                {
                    at = AttachAny(layout, at, unused.ToArray(), Kind.Plain, random, unused);
                    if (at == null) return null;
                }
                if (switchesLeft.Count == 0) switchesLeft.AddRange(SwitchRooms);
                Room end = AttachAny(layout, at, switchesLeft.ToArray(), Kind.Switch, random, switchesLeft);
                if (end == null) return null;
            }
            foreach (Room r in layout.Rooms)
                if (r.Kind == Kind.Plain && r.Used.Count < 2) return null;
            return layout;
        }

        private static List<int> FreeDoors(Room room)
        {
            var free = new List<int>();
            for (int i = 0; i < room.Prefab.Doors.Length; i++)
                if (!room.Used.Contains(i)) free.Add(i);
            return free;
        }

        private static Room AttachAny(Layout layout, Room from, CursedLibraryPrefabs.Prefab[] prefabs, Kind kind, Random random,
            List<CursedLibraryPrefabs.Prefab> unused)
        {
            if (prefabs.Length == 0)
            {
                if (unused == null) return null;
                unused.AddRange(kind == Kind.Switch ? SwitchRooms : Through);
                prefabs = unused.ToArray();
            }
            var doors = FreeDoors(from);
            for (int tries = 0; tries < 24 && doors.Count > 0; tries++)
            {
                int door = doors[random.Next(doors.Count)];
                var prefab = prefabs[random.Next(prefabs.Length)];
                Room room = Attach(layout, from, door, prefab, kind, random);
                if (room == null) continue;
                if (unused != null) unused.Remove(prefab);
                return room;
            }
            return null;
        }

        private static char Opposite(char side)
        {
            return side == 'N' ? 'S' : side == 'S' ? 'N' : side == 'E' ? 'W' : 'E';
        }

        private static Room Attach(Layout layout, Room from, int fromDoor, CursedLibraryPrefabs.Prefab prefab, Kind kind, Random random)
        {
            MapDoor d = from.OnMap(fromDoor);
            char want = Opposite(d.Side);
            for (int tries = 0; tries < 8; tries++)
            {
                bool fixedPiece = kind == Kind.Spawn;
                var room = new Room
                {
                    Prefab = prefab, Kind = kind, Distance = from.Distance + 1,
                    MirrorX = !fixedPiece && random.Next(2) == 0, MirrorY = !fixedPiece && random.Next(2) == 0
                };
                var options = new List<int>();
                for (int i = 0; i < prefab.Doors.Length; i++)
                    if (room.Local(i).Side == want) options.Add(i);
                if (options.Count == 0) continue;
                int mine = options[random.Next(options.Count)];
                MapDoor c = room.Local(mine);
                int[] lengths = CursedLibraryPrefabs.HallLengths;
                int len = lengths[random.Next(lengths.Length)];
                int hx, hy, hw, hh;
                switch (d.Side)
                {
                    case 'N':
                        room.X = d.X - c.X; room.Y = d.Y - len - 1 - c.Y;
                        hx = d.X - 1; hy = d.Y - len; hw = Lane + 2; hh = len;
                        break;
                    case 'S':
                        room.X = d.X - c.X; room.Y = d.Y + len + 1 - c.Y;
                        hx = d.X - 1; hy = d.Y + 1; hw = Lane + 2; hh = len;
                        break;
                    case 'E':
                        room.X = d.X + len + 1 - c.X; room.Y = d.Y - c.Y;
                        hx = d.X + 1; hy = d.Y - 1; hw = len; hh = Lane + 2;
                        break;
                    default:
                        room.X = d.X - len - 1 - c.X; room.Y = d.Y - c.Y;
                        hx = d.X - len; hy = d.Y - 1; hw = len; hh = Lane + 2;
                        break;
                }
                if (!Inside(room.X, room.Y, room.W, room.H)) continue;
                bool clash = false;
                foreach (Room other in layout.Rooms)
                    if (other.Overlaps(room.X, room.Y, room.W, room.H, 1) || other.Overlaps(hx, hy, hw, hh, 0)) { clash = true; break; }
                foreach (Hallway h in layout.Hallways)
                {
                    int ox, oy, ow, oh;
                    HallBox(h, out ox, out oy, out ow, out oh);
                    if (ox - 1 < hx + hw && hx < ox + ow + 1 && oy - 1 < hy + hh && hy < oy + oh + 1) { clash = true; break; }
                    if (room.Overlaps(ox, oy, ow, oh, 1)) { clash = true; break; }
                }
                if (clash) continue;
                from.Used.Add(fromDoor);
                room.Used.Add(mine);
                layout.Rooms.Add(room);
                layout.Hallways.Add(new Hallway { From = from, To = room, Door = d, Length = len });
                return room;
            }
            return null;
        }

        private static void HallBox(Hallway h, out int x, out int y, out int w, out int hh)
        {
            MapDoor d = h.Door;
            switch (d.Side)
            {
                case 'N': x = d.X - 1; y = d.Y - h.Length; w = Lane + 2; hh = h.Length; break;
                case 'S': x = d.X - 1; y = d.Y + 1; w = Lane + 2; hh = h.Length; break;
                case 'E': x = d.X + 1; y = d.Y - 1; w = h.Length; hh = Lane + 2; break;
                default: x = d.X - h.Length; y = d.Y - 1; w = h.Length; hh = Lane + 2; break;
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
            summary = new Summary { Rooms = layout.Rooms.Count, Hallways = layout.Hallways.Count };
            foreach (Room room in layout.Rooms)
                for (int y = room.Y; y < room.Y + room.H; y++)
                    for (int x = room.X; x < room.X + room.W; x++)
                    {
                        string[] c = room.Cell(x, y).Split('|');
                        if (c[0].Length == 0 && c[1].Length == 0) continue;
                        ground[x, y] = c[0].Length > 0 ? c[0] : null;
                        objects[x, y] = c[1].Length > 0 ? c[1] : null;
                    }
            foreach (Room room in layout.Rooms)
                foreach (int i in room.Used)
                {
                    MapDoor d = room.OnMap(i);
                    bool along = d.Side == 'N' || d.Side == 'S';
                    for (int k = 0; k < Lane; k++)
                    {
                        int x = d.X + (along ? k : 0), y = d.Y + (along ? 0 : k);
                        ground[x, y] = DoorGround;
                        objects[x, y] = null;
                    }
                }
            foreach (Hallway h in layout.Hallways)
            {
                int hx, hy, hw, hh;
                HallBox(h, out hx, out hy, out hw, out hh);
                bool along = h.Door.Side == 'N' || h.Door.Side == 'S';
                for (int y = hy; y < hy + hh; y++)
                    for (int x = hx; x < hx + hw; x++)
                    {
                        bool side = along ? x == hx || x == hx + hw - 1 : y == hy || y == hy + hh - 1;
                        ground[x, y] = side ? UnderWall : Hall;
                        objects[x, y] = side ? Shelf : null;
                    }
            }

            Room bp = layout.Boss;
            objects[bp.SpotX, bp.SpotY] = null;
            int bossX = bp.X + (bp.W - 1) / 2, bossY = bp.Y + (bp.H - 1) / 2;
            objects[bossX, bossY] = Boss;

            Room sp = layout.Spawn;
            ground[sp.X + sp.Prefab.SecretX, sp.Y + sp.Prefab.SecretY] = Hall;
            objects[sp.X + sp.Prefab.SecretX, sp.Y + sp.Prefab.SecretY] = null;

            var map = new JmMap(Width, Height);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int index = map.Index(x, y);
                    map.Ground[index] = ground[x, y];
                    map.Object[index] = objects[x, y];
                    string o = objects[x, y];
                    if (o == null) continue;
                    if (o == Switch) summary.SwitchSpots.Add(new[] { x, y });
                    else if (IsEnemy(o)) summary.Enemies++;
                }
            Room s = layout.Spawn;
            summary.SpawnX = s.SpotX;
            summary.SpawnY = s.SpotY;
            summary.SecretX = s.X + s.Prefab.SecretX;
            summary.SecretY = s.Y + s.Prefab.SecretY;
            summary.EyeX = s.X + s.Prefab.EyeX;
            summary.EyeY = s.Y + s.Prefab.EyeY;
            int spawn = map.Index(s.SpotX, s.SpotY);
            map.Object[spawn] = "Portal of Cowardice";
            map.Region[spawn] = "Spawn";
            summary.BossX = bossX;
            summary.BossY = bossY;
            summary.BossDistance = layout.Boss.Distance;
            if (layout.Maze != null) summary.MazeDistance = layout.Maze.Distance;
            foreach (Room r in layout.Rooms)
            {
                int degree = layout.Hallways.FindAll(h => h.From == r || h.To == r).Count;
                if (degree == 1 && r.Kind != Kind.Spawn)
                {
                    summary.DeadEnds++;
                    if (r.Kind == Kind.Switch) summary.SwitchDeadEnds++;
                }
                var info = new RoomInfo
                {
                    Kind = r.Kind, Prefab = r.Prefab.Name, X = r.X, Y = r.Y, W = r.W, H = r.H, Distance = r.Distance, Degree = degree,
                    CentreX = r.SpotX, CentreY = r.SpotY
                };
                for (int k = 0; k < 64 && !IsFloor(ground, objects, info.CentreX, info.CentreY); k++)
                {
                    info.CentreX = r.X + 1 + (r.SpotX - r.X + k) % Math.Max(1, r.W - 2);
                    info.CentreY = r.Y + 1 + (r.SpotY - r.Y + k / 3) % Math.Max(1, r.H - 2);
                }
                summary.RoomList.Add(info);
            }
            return map;
        }

        private static bool IsFloor(string[,] ground, string[,] objects, int x, int y)
        {
            return x >= 0 && y >= 0 && x < Width && y < Height && ground[x, y] != null && ground[x, y] != UnderWall && objects[x, y] == null;
        }

        private static bool IsEnemy(string o)
        {
            return o.StartsWith("Library ") && !o.EndsWith(" Hover") && !o.EndsWith(" Wall") && !o.StartsWith("Library Table") &&
                   !o.StartsWith("Library Bookshelf") && !o.EndsWith(" Pillar") && !o.StartsWith("Library Corruption ") && !Props.Contains(o);
        }

        private static readonly HashSet<string> Props = new HashSet<string>
        {
            "Library Candle Small", "Library Candle Medium", "Library Candle Big", "Library Small Book", "Library Big Book",
            "Library Open Book", "Library Book Stack", Switch
        };
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
