using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;

namespace wServer.realm.worlds
{
    public static partial class AbyssMapGenerator
    {
        public const int Width = 256;
        public const int Height = 256;
        public const int SafeMargin = 10;
        public const int CorridorWidth = 5;
        public const int MinimumRooms = 15, MaximumRooms = 22;
        public const int MinimumPlain = 10, MaximumPlain = 13;
        public const int MinimumRoute = 4, MaximumRoute = 8;
        public const int TreasureOdds = 7;
        public const int SpawnSize = 16;

        private static readonly int[][] SquareSizes =
        {
            new[] { 8, 8, 4 }, new[] { 8, 9, 10 }, new[] { 8, 10, 8 }, new[] { 8, 11, 6 }, new[] { 9, 9, 3 }, new[] { 9, 10, 6 },
            new[] { 9, 11, 8 }, new[] { 10, 10, 3 }, new[] { 10, 11, 4 }, new[] { 11, 11, 5 }, new[] { 11, 12, 2 }, new[] { 12, 12, 1 },
            new[] { 12, 13, 5 }, new[] { 13, 13, 1 }, new[] { 15, 16, 1 }, new[] { 16, 16, 1 }, new[] { 16, 17, 2 }, new[] { 16, 18, 1 },
            new[] { 17, 17, 3 }
        };

        private static readonly int[][] CorridorLengths = { new[] { 6, 23 }, new[] { 7, 45 }, new[] { 8, 19 }, new[] { 9, 8 }, new[] { 13, 3 }, new[] { 14, 1 } };

        private static readonly int[][] RoundSizes = { new[] { 11, 2 }, new[] { 12, 4 }, new[] { 13, 3 }, new[] { 16, 1 }, new[] { 17, 1 } };

        private static readonly int[][] FortOdds = { new[] { 5 }, new[] { 3 }, new[] { 2 }, new[] { 4 } };

        public const string Volcanic = "Abyss Volcanic Tile", Lava = "Abyss Lava", LavaPath = "Abyss Lava Path";
        public const string Wall = "Abyss Volcanic Wall", Composite = "Composite";
        public const string Boss = "Archdemon Malphas", Idol = "Abyss Idol", WhiteDemon = "White Demon of the Abyss";

        public sealed class Variant
        {
            public AbyssPrefabs.Prefab Spawn;
            public AbyssPrefabs.Prefab BossRoom = AbyssPrefabs.Boss;
            public string BossName = Boss;
            public AbyssPrefabs.Prefab[] Forts = AbyssPrefabs.Forts;
            public int[][] FortChances = FortOdds;
            public int MinForts, MaxForts = 4;
            public bool Treasure = true;
            public bool Turn = true;
            public bool SpawnBelowPortal;
            public Func<AbyssPrefabs.Prefab, IEnumerable<KeyValuePair<string, int[]>>> Placed;
            public string[] CrowdNames;
            public int[][] Crowd;
        }

        public static readonly Variant AbyssOfDemons = new Variant();

        public enum RoomKind
        {
            Spawn,
            Square,
            Round,
            Fort,
            Boss,
            Treasure
        }

        public sealed class Summary
        {
            public int Rooms, Forts, Route, Corridors, Enemies;
            public bool Treasure;
            public int SpawnX, SpawnY, BossX, BossY, IdolX = -1, IdolY = -1;
            public double StreakAngle;
            public double StreakSpread, StreakCoherence;
            public int CoolRooms, CoolCorridors;
            public List<int> CorridorLengths { get; } = new List<int>();
            public List<int> RoomCrowds { get; } = new List<int>();
            public List<int> CorridorCrowds { get; } = new List<int>();
            public List<string> FortCrews { get; } = new List<string>();
            public List<int[]> PlainSizes { get; } = new List<int[]>();
            public bool[] Plain;
            public List<int[]> RoomBoxes { get; } = new List<int[]>();
            public List<string> RoomNames { get; } = new List<string>();
            public List<int[]> CorridorMiddles { get; } = new List<int[]>();
            public int[] BossBox;
        }

        private sealed class Rect
        {
            public readonly int X, Y, W, H;

            public Rect(int x, int y, int w, int h)
            {
                X = x;
                Y = y;
                W = w;
                H = h;
            }

            public Rect Grown(int by) { return new Rect(X - by, Y - by, W + by * 2, H + by * 2); }

            public bool Touches(Rect other, int gap)
            {
                return X - gap < other.X + other.W && other.X < X + W + gap && Y - gap < other.Y + other.H && other.Y < Y + H + gap;
            }

            public bool Inside()
            {
                return X >= SafeMargin && Y >= SafeMargin && X + W <= Width - SafeMargin && Y + H <= Height - SafeMargin;
            }
        }

        private sealed class Piece
        {
            public readonly AbyssPrefabs.Prefab Prefab;
            public readonly int Turns;
            public readonly List<AbyssPrefabs.Door> Doors = new List<AbyssPrefabs.Door>();
            public readonly int SpotX, SpotY;

            public Piece(AbyssPrefabs.Prefab prefab, int turns)
            {
                Prefab = prefab;
                Turns = turns & 3;
                foreach (AbyssPrefabs.Door door in prefab.Doors)
                {
                    int ax, ay, bx, by;
                    Forward(door.X, door.Y, out ax, out ay);
                    Forward(door.X + (CorridorWidth - 1) * Math.Abs(door.DY), door.Y + (CorridorWidth - 1) * Math.Abs(door.DX), out bx, out by);
                    int dx = door.DX, dy = door.DY;
                    for (int t = 0; t < Turns; t++)
                    {
                        int turned = -dy;
                        dy = dx;
                        dx = turned;
                    }
                    Doors.Add(new AbyssPrefabs.Door(Math.Min(ax, bx), Math.Min(ay, by), dx, dy));
                }
                Forward(prefab.SpotX, prefab.SpotY, out SpotX, out SpotY);
            }

            public int Width { get { return Turns % 2 == 0 ? Prefab.Width : Prefab.Height; } }
            public int Height { get { return Turns % 2 == 0 ? Prefab.Height : Prefab.Width; } }

            private void Forward(int x, int y, out int tx, out int ty)
            {
                int h = Prefab.Height, w = Prefab.Width;
                for (int t = 0; t < Turns; t++)
                {
                    int nx = h - 1 - y;
                    y = x;
                    x = nx;
                    int old = w;
                    w = h;
                    h = old;
                }
                tx = x;
                ty = y;
            }

            public string Cell(int x, int y)
            {
                int w = Width, h = Height;
                for (int t = 0; t < Turns; t++)
                {
                    int ox = y;
                    y = w - 1 - x;
                    x = ox;
                    int old = w;
                    w = h;
                    h = old;
                }
                string cell = Prefab.Cell(x, y);
                for (int t = 0; t < Turns; t++) cell = TurnEdge(cell);
                return cell;
            }

            private static readonly string[] EdgeFrom = { " U", " R", " D", " L", " TL", " TR", " BR", " BL" };
            private static readonly string[] EdgeTo = { " R", " D", " L", " U", " TR", " BR", " BL", " TL" };

            private static string TurnEdge(string cell)
            {
                if (cell.IndexOf("Partial Fort Floor", StringComparison.Ordinal) < 0) return cell;
                for (int i = 0; i < EdgeFrom.Length; i++)
                    if (cell.EndsWith(EdgeFrom[i], StringComparison.Ordinal))
                        return cell.Substring(0, cell.Length - EdgeFrom[i].Length) + EdgeTo[i];
                return cell;
            }
        }

        private sealed class Room
        {
            public Rect Area;
            public RoomKind Kind;
            public int Depth;
            public Piece Piece;
            public readonly List<AbyssPrefabs.Door> FreeDoors = new List<AbyssPrefabs.Door>();
            public readonly List<AbyssPrefabs.Door> UsedDoors = new List<AbyssPrefabs.Door>();
            public readonly List<int[]> Entries = new List<int[]>();

            public Rect Footprint { get { return Piece != null ? Area : Area.Grown(1); } }
        }

        private sealed class Corridor
        {
            public Rect Area;
            public bool Vertical;
        }

        private sealed class Layout
        {
            public readonly List<Room> Rooms = new List<Room>();
            public readonly List<Corridor> Corridors = new List<Corridor>();
            public Room Spawn, Boss, Treasure;
            public int Route, Forts;
            public int Count;
            public int Plain;
            public readonly List<int> CorridorLengths = new List<int>();
        }

        public static JmMap Generate(int seed)
        {
            Summary summary;
            return Generate(seed, out summary);
        }

        public static JmMap Generate(int seed, out Summary summary)
        {
            return Generate(seed, out summary, AbyssOfDemons);
        }

        public static JmMap Generate(int seed, out Summary summary, Variant v)
        {
            for (int attempt = 0; attempt < 200; attempt++)
            {
                var random = new Random(unchecked(seed + attempt * 7919));
                Layout layout = BuildLayout(random, v);
                if (layout != null) return Paint(layout, random, out summary, v);
            }
            throw new InvalidOperationException("The Abyss found no layout for seed " + seed + ".");
        }

        private static JmMap Paint(Layout layout, Random random, out Summary summary, Variant v)
        {
            var ground = new string[Width, Height];
            var objects = new string[Width, Height];
            var plain = new bool[Width, Height];

            foreach (Corridor corridor in layout.Corridors)
                Fill(ground, plain, corridor.Area, false);
            foreach (Room room in layout.Rooms)
                if (room.Piece == null) Fill(ground, plain, room.Area, room.Kind == RoomKind.Round);

            Rect s = layout.Spawn.Area;
            var cool = new bool[Width, Height];
            int coolRooms = 0, coolCorridors = 0;
            foreach (Room room in layout.Rooms)
                if (room.Piece == null && room.Kind != RoomKind.Spawn && random.Next(100) < CoolRoomOdds) { Mark(cool, room.Area); coolRooms++; }
            foreach (Corridor corridor in layout.Corridors)
                if (random.Next(100) < CoolCorridorOdds) { Mark(cool, corridor.Area); coolCorridors++; }
            LavaField field = null;
            double spread = 0, coherence = 0;
            for (int attempt = 0; attempt < 200; attempt++)
            {
                field = new LavaField(random);
                int hot = 0;
                for (int y = s.Y; y < s.Y + s.H; y++)
                    for (int x = s.X; x < s.X + s.W; x++)
                        if (field.IsLava(x, y)) hot++;
                if (layout.Spawn.Piece == null && (hot * 100 < s.W * s.H * 20 || hot * 100 > s.W * s.H * 42)) continue;
                int rooms = 0, roomLava = 0;
                foreach (Room room in layout.Rooms)
                {
                    if (room.Piece != null || room.Kind == RoomKind.Spawn) continue;
                    Rect r = room.Area;
                    for (int y = r.Y; y < r.Y + r.H; y++)
                        for (int x = r.X; x < r.X + r.W; x++)
                            if (plain[x, y]) { rooms++; if (field.IsLava(x, y) && !cool[x, y]) roomLava++; }
                }
                if (roomLava * 100 < rooms * 28 || roomLava * 100 > rooms * 38) continue;
                Streaks(layout, plain, cool, field, out spread, out coherence);
                if (spread >= 18 && spread <= 36 && coherence >= 0.85 && coherence <= 0.97) break;
            }
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    if (plain[x, y] && field.IsLava(x, y) && !cool[x, y]) ground[x, y] = Lava;
            if (layout.Spawn.Piece == null)
                for (int y = -1; y <= 1; y++)
                    for (int x = -1; x <= 1; x++)
                        ground[s.X + s.W / 2 + x, s.Y + s.H / 2 + y] = Volcanic;
            foreach (Corridor corridor in layout.Corridors)
                CrossCorridor(ground, corridor, random);
            foreach (Room room in layout.Rooms)
                if (room.Piece == null) CrossRoom(ground, room, random);

            foreach (Room room in layout.Rooms)
                if (room.Piece != null) Stamp(ground, objects, room, random);

            Ring(ground, objects);
            Dress(ground, objects, plain, random);

            var map = new JmMap(Width, Height);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int index = map.Index(x, y);
                    map.Ground[index] = ground[x, y];
                    map.Object[index] = objects[x, y];
                }

            summary = new Summary
            {
                Rooms = layout.Count,
                Forts = layout.Forts,
                Route = layout.Route,
                Corridors = layout.Corridors.Count,
                Treasure = layout.Treasure != null,
                StreakAngle = field.Angle,
                StreakSpread = spread,
                StreakCoherence = coherence,
                CoolRooms = coolRooms,
                CoolCorridors = coolCorridors
            };
            summary.CorridorLengths.AddRange(layout.CorridorLengths);
            summary.Plain = new bool[Width * Height];
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    summary.Plain[x + y * Width] = plain[x, y];
            foreach (Room room in layout.Rooms)
                if (room.Piece == null && room.Kind != RoomKind.Spawn)
                    summary.PlainSizes.Add(new[] { room.Area.W, room.Area.H, room.Kind == RoomKind.Round ? 1 : 0 });
            Rect spawn = layout.Spawn.Area;
            summary.SpawnX = layout.Spawn.Piece != null ? spawn.X + layout.Spawn.Piece.SpotX : spawn.X + spawn.W / 2;
            summary.SpawnY = layout.Spawn.Piece != null ? spawn.Y + layout.Spawn.Piece.SpotY : spawn.Y + spawn.H / 2;
            PaintEntity(map, summary.SpawnX, summary.SpawnY, "Portal of Cowardice", v.SpawnBelowPortal ? null : "Spawn");
            if (v.SpawnBelowPortal) map.Region[map.Index(summary.SpawnX, summary.SpawnY + 1)] = "Spawn";
            foreach (Room room in layout.Rooms)
            {
                summary.RoomBoxes.Add(new[] { room.Area.X, room.Area.Y, room.Area.W, room.Area.H });
                summary.RoomNames.Add(room.Piece != null ? room.Piece.Prefab.Name : room.Kind.ToString());
            }
            foreach (Corridor corridor in layout.Corridors)
                summary.CorridorMiddles.Add(new[] { corridor.Area.X + corridor.Area.W / 2, corridor.Area.Y + corridor.Area.H / 2 });
            Rect b = layout.Boss.Area;
            summary.BossBox = new[] { b.X + 1, b.Y + 1, b.X + b.W - 2, b.Y + b.H - 2 };
            summary.Enemies = AddEnemies(map, layout, random, summary, v);
            return map;
        }

        private static void Stamp(string[,] ground, string[,] objects, Room room, Random random)
        {
            Piece piece = room.Piece;
            Rect a = room.Area;
            bool boss = piece.Prefab == AbyssPrefabs.Boss;
            for (int y = 0; y < piece.Height; y++)
                for (int x = 0; x < piece.Width; x++)
                {
                    string[] parts = piece.Cell(x, y).Split('|');
                    int gx = a.X + x, gy = a.Y + y;
                    string obj = parts[1].Length > 0 ? parts[1] : null;
                    if (obj == "@Statue") obj = Statue(random);
                    else if (obj == "@Fire") obj = random.Next(100) < 87 ? "Abyss Fire" : "Abyss Fire Off";
                    string tile = parts[0];
                    if (boss && tile == LavaPath && Math.Max(Math.Abs(x - piece.SpotX), Math.Abs(y - piece.SpotY)) > 11)
                    {
                        tile = Lava;
                        obj = null;
                    }
                    if (tile.Length > 0) ground[gx, gy] = tile;
                    else if (IsWall(obj)) ground[gx, gy] = Composite;
                    if (obj != null) objects[gx, gy] = obj;
                }

            foreach (AbyssPrefabs.Door door in room.UsedDoors)
            {
                int lane = boss ? 1 + random.Next(2) : 0, lanes = boss ? 2 : CorridorWidth;
                for (int i = 0; i < CorridorWidth; i++)
                {
                    int gx = a.X + door.X + i * Math.Abs(door.DY), gy = a.Y + door.Y + i * Math.Abs(door.DX);
                    if (IsWall(objects[gx, gy])) objects[gx, gy] = null;
                    if (ground[gx, gy] == null || ground[gx, gy] == Composite) ground[gx, gy] = Volcanic;
                    if (i < lane || i >= lane + lanes) continue;
                    for (int k = 1; k < 8; k++)
                    {
                        int ix = gx - door.DX * k, iy = gy - door.DY * k;
                        string tile = ground[ix, iy];
                        if (IsWall(objects[ix, iy]) || tile == null) break;
                        if (tile != Lava && tile != "Abyss Lava Clean") break;
                        ground[ix, iy] = LavaPath;
                        objects[ix, iy] = "Abyss Partial Volcanic Floor";
                    }
                }
            }
            bool[,] joined = Joined(ground, objects, a, a.X + piece.SpotX, a.Y + piece.SpotY);
            foreach (AbyssPrefabs.Door door in room.UsedDoors)
                for (int i = 1; i < CorridorWidth - 1; i++)
                {
                    int gx = a.X + door.X + i * Math.Abs(door.DY), gy = a.Y + door.Y + i * Math.Abs(door.DX);
                    for (int k = 0; k < Math.Max(a.W, a.H); k++)
                    {
                        int ix = gx - door.DX * k, iy = gy - door.DY * k;
                        if (ix < a.X || iy < a.Y || ix >= a.X + a.W || iy >= a.Y + a.H || joined[ix - a.X, iy - a.Y] || IsWall(objects[ix, iy])) break;
                        if (ground[ix, iy] == null || ground[ix, iy].IndexOf("Lava", StringComparison.Ordinal) < 0 || Protects(objects[ix, iy])) continue;
                        ground[ix, iy] = LavaPath;
                        objects[ix, iy] = "Abyss Partial Volcanic Floor";
                    }
                }

            foreach (AbyssPrefabs.Door door in room.FreeDoors)
            {
                int sx = a.X + door.X - Math.Abs(door.DY), sy = a.Y + door.Y - Math.Abs(door.DX);
                string wall = IsWall(objects[sx, sy]) ? objects[sx, sy] : Wall;
                for (int i = 0; i < CorridorWidth; i++)
                {
                    int gx = a.X + door.X + i * Math.Abs(door.DY), gy = a.Y + door.Y + i * Math.Abs(door.DX);
                    if (IsWall(objects[gx, gy])) continue;
                    objects[gx, gy] = wall;
                    ground[gx, gy] = Composite;
                }
            }
        }

        private static bool[,] Joined(string[,] ground, string[,] objects, Rect a, int sx, int sy)
        {
            var joined = new bool[a.W, a.H];
            Func<int, int, bool> safe = (x, y) => ground[x, y] != null && ground[x, y] != Composite && !IsWall(objects[x, y])
                && (ground[x, y].IndexOf("Lava", StringComparison.Ordinal) < 0 || Protects(objects[x, y]));
            int best = int.MaxValue, start = -1;
            for (int y = a.Y; y < a.Y + a.H; y++)
                for (int x = a.X; x < a.X + a.W; x++)
                {
                    int d = (x - sx) * (x - sx) + (y - sy) * (y - sy);
                    if (d < best && safe(x, y)) { best = d; start = x + y * Width; }
                }
            if (start < 0) return joined;
            var queue = new Queue<int>();
            queue.Enqueue(start);
            joined[start % Width - a.X, start / Width - a.Y] = true;
            while (queue.Count > 0)
            {
                int cell = queue.Dequeue(), cx = cell % Width, cy = cell / Width;
                for (int d = 0; d < 4; d++)
                {
                    int nx = cx + (d == 0 ? -1 : d == 1 ? 1 : 0), ny = cy + (d == 2 ? -1 : d == 3 ? 1 : 0);
                    if (nx < a.X || ny < a.Y || nx >= a.X + a.W || ny >= a.Y + a.H || joined[nx - a.X, ny - a.Y] || !safe(nx, ny)) continue;
                    joined[nx - a.X, ny - a.Y] = true;
                    queue.Enqueue(nx + ny * Width);
                }
            }
            return joined;
        }

        private static string Statue(Random random)
        {
            int roll = random.Next(100);
            return roll < 82 ? "Abyss Common Statue" : roll < 95 ? "Abyss Rare Statue" : "Abyss Legendary Statue";
        }

        public static bool Protects(string obj)
        {
            return obj != null && (obj.StartsWith("Abyss Partial ", StringComparison.Ordinal) || obj == "Abyss Bricks");
        }

        private static bool IsWall(string obj)
        {
            return obj == Wall || obj == "Abyss Fort Wall" || obj == "Abyss Column Wall";
        }

        private static bool Walkable(string tile)
        {
            return tile != null && tile != Composite;
        }

        private static void Ring(string[,] ground, string[,] objects)
        {
            var add = new List<int>();
            for (int y = 1; y < Height - 1; y++)
                for (int x = 1; x < Width - 1; x++)
                {
                    if (ground[x, y] != null) continue;
                    bool near = false;
                    for (int dy = -1; dy <= 1 && !near; dy++)
                        for (int dx = -1; dx <= 1 && !near; dx++)
                            near = Walkable(ground[x + dx, y + dy]) && !IsWall(objects[x + dx, y + dy]);
                    if (near) add.Add(x + y * Width);
                }
            foreach (int cell in add)
            {
                ground[cell % Width, cell / Width] = Composite;
                objects[cell % Width, cell / Width] = Wall;
            }
        }

        private static void Dress(string[,] ground, string[,] objects, bool[,] plain, Random random)
        {
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    if (!plain[x, y] || objects[x, y] != null) continue;
                    string tile = ground[x, y];
                    int roll = random.Next(10000);
                    if (tile == LavaPath) objects[x, y] = "Abyss Partial Volcanic Floor";
                    else if (tile == Lava)
                    {
                        if (roll < 800) objects[x, y] = "Abyss Fireball";
                        else if (roll < 870) objects[x, y] = "Abyss Hot Rock";
                        else if (roll < 890) objects[x, y] = "Abyss Sunken Statue";
                    }
                    else if (tile == Volcanic)
                    {
                        if (roll < 89) objects[x, y] = "Abyss Flame 1";
                        else if (roll < 162) objects[x, y] = "Abyss Flame 2";
                        else if (roll < 220) objects[x, y] = "Abyss Rock";
                        else if (roll < 251) objects[x, y] = "Abyss Skull";
                        else if (roll < 296) objects[x, y] = "Abyss Props";
                    }
                }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
