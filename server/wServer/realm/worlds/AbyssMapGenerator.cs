using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;

namespace wServer.realm.worlds
{
    public static class AbyssMapGenerator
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

        private static int Counted(Piece piece)
        {
            return piece != null && piece.Prefab == AbyssPrefabs.FortQuad ? 4 : 1;
        }

        private static int Pick(Random random, int[][] table)
        {
            int total = 0;
            foreach (int[] row in table) total += row[row.Length - 1];
            int roll = random.Next(total);
            for (int i = 0; i < table.Length; i++)
            {
                roll -= table[i][table[i].Length - 1];
                if (roll < 0) return i;
            }
            return table.Length - 1;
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

        private static Layout BuildLayout(Random random, Variant v)
        {
            var layout = new Layout();
            int sx = Width / 2 - SpawnSize / 2 + random.Next(-20, 21), sy = Height / 2 - SpawnSize / 2 + random.Next(-20, 21);
            int spawnW = SpawnSize, spawnH = SpawnSize;
            if (random.Next(7) < 4)
            {
                if (random.Next(4) == 0) spawnH -= 2;
                else spawnW -= 2;
            }
            layout.Spawn = new Room { Area = new Rect(sx, sy, spawnW, spawnH), Kind = RoomKind.Spawn };
            if (v.Spawn != null)
            {
                layout.Spawn.Piece = new Piece(v.Spawn, 0);
                layout.Spawn.Area = new Rect(sx, sy, v.Spawn.Width, v.Spawn.Height);
                layout.Spawn.FreeDoors.AddRange(layout.Spawn.Piece.Doors);
            }
            layout.Rooms.Add(layout.Spawn);
            layout.Count = 1;

            layout.Route = random.Next(MinimumRoute, MaximumRoute + 1);
            Room parent = layout.Spawn;
            for (int step = 1; step < layout.Route; step++)
            {
                Room next = null;
                for (int attempt = 0; attempt < 40 && next == null; attempt++)
                    next = Attach(layout, parent, NormalKind(random), null, random);
                if (next == null) return null;
                parent = next;
            }
            for (int attempt = 0; attempt < 60 && layout.Boss == null; attempt++)
                layout.Boss = Attach(layout, parent, RoomKind.Boss, new Piece(v.BossRoom, Turned(random, v)), random);
            if (layout.Boss == null) return null;

            int fortsWanted = random.Next(v.MinForts, v.MaxForts + 1);
            int plainWanted = random.Next(MinimumPlain, MaximumPlain + 1);
            bool treasure = random.Next(TreasureOdds) == 0 && v.Treasure;
            for (int attempt = 0; attempt < 800 && (layout.Plain < plainWanted || layout.Forts < fortsWanted || (treasure && layout.Treasure == null)); attempt++)
            {
                Room from = layout.Rooms[random.Next(layout.Rooms.Count)];
                if (from == layout.Boss || from == layout.Treasure) continue;
                if (treasure && layout.Treasure == null && layout.Count >= MinimumRooms / 2)
                {
                    layout.Treasure = Attach(layout, from, RoomKind.Treasure, new Piece(AbyssPrefabs.Treasure, random.Next(4)), random);
                    continue;
                }
                if (layout.Forts < fortsWanted && (layout.Plain >= plainWanted || random.Next(3) == 0))
                {
                    var fort = v.Forts[Pick(random, v.FortChances)];
                    for (int tries = 0; tries < 12; tries++)
                    {
                        Room at = layout.Rooms[random.Next(layout.Rooms.Count)];
                        if (at == layout.Boss || at == layout.Treasure) continue;
                        if (Attach(layout, at, RoomKind.Fort, new Piece(fort, Turned(random, v)), random) == null) continue;
                        layout.Forts++;
                        break;
                    }
                    continue;
                }
                if (layout.Plain < plainWanted) Attach(layout, from, NormalKind(random), null, random);
            }
            if (layout.Plain < plainWanted || layout.Count < MinimumRooms || layout.Count > MaximumRooms) return null;
            if (treasure && layout.Treasure == null) return null;
            return layout;
        }

        private static int Turned(Random random, Variant v)
        {
            int turns = random.Next(4);
            return v.Turn ? turns : 0;
        }

        private static RoomKind NormalKind(Random random)
        {
            return random.Next(100) < 12 ? RoomKind.Round : RoomKind.Square;
        }

        private static Room Attach(Layout layout, Room parent, RoomKind kind, Piece piece, Random random)
        {
            int x, y, dx, dy;
            AbyssPrefabs.Door used = null;
            Rect from = parent.Area;
            if (parent.Piece != null)
            {
                if (parent.FreeDoors.Count == 0) return null;
                used = parent.FreeDoors[random.Next(parent.FreeDoors.Count)];
                dx = used.DX;
                dy = used.DY;
                x = from.X + used.X + dx;
                y = from.Y + used.Y + dy;
            }
            else
            {
                int side = random.Next(4);
                dx = side == 0 ? -1 : side == 1 ? 1 : 0;
                dy = side == 2 ? -1 : side == 3 ? 1 : 0;
                bool round = parent.Kind == RoomKind.Round;
                int alongX = round ? from.W / 2 - CorridorWidth / 2 : random.Next(0, from.W - CorridorWidth + 1);
                int alongY = round ? from.H / 2 - CorridorWidth / 2 : random.Next(0, from.H - CorridorWidth + 1);
                x = dx < 0 ? from.X - 1 : dx > 0 ? from.X + from.W : from.X + alongX;
                y = dy < 0 ? from.Y - 1 : dy > 0 ? from.Y + from.H : from.Y + alongY;
            }

            int length = CorridorLengths[Pick(random, CorridorLengths)][0];
            int endX = x + dx * (length - 1), endY = y + dy * (length - 1);
            bool vertical = dx == 0;
            var corridor = new Corridor
            {
                Area = vertical ? new Rect(x, Math.Min(y, endY), CorridorWidth, length) : new Rect(Math.Min(x, endX), y, length, CorridorWidth),
                Vertical = vertical
            };

            var room = new Room { Kind = kind, Depth = parent.Depth + 1, Piece = piece };
            AbyssPrefabs.Door door = null;
            if (piece != null)
            {
                var fits = piece.Doors.FindAll(d => d.DX == -dx && d.DY == -dy);
                if (fits.Count == 0) return null;
                door = fits[random.Next(fits.Count)];
                room.Area = new Rect(endX + dx - door.X, endY + dy - door.Y, piece.Width, piece.Height);
            }
            else
            {
                int w, h;
                if (kind == RoomKind.Round) w = h = RoundSizes[Pick(random, RoundSizes)][0];
                else
                {
                    int[] size = SquareSizes[Pick(random, SquareSizes)];
                    bool turned = random.Next(2) == 0;
                    w = turned ? size[1] : size[0];
                    h = turned ? size[0] : size[1];
                }
                int along = kind == RoomKind.Round ? w / 2 - CorridorWidth / 2 : random.Next(0, (vertical ? w : h) - CorridorWidth + 1);
                room.Area = vertical
                    ? new Rect(x - along, dy < 0 ? endY - h : endY + 1, w, h)
                    : new Rect(dx < 0 ? endX - w : endX + 1, y - along, w, h);
            }

            Rect footprint = room.Footprint, walls = corridor.Area.Grown(1);
            if (!footprint.Inside() || !walls.Inside()) return null;
            foreach (Room other in layout.Rooms)
            {
                if (other.Footprint.Touches(footprint, 1)) return null;
                if (other != parent && other.Footprint.Touches(walls, 1)) return null;
            }
            foreach (Corridor other in layout.Corridors)
                if (other.Area.Touches(footprint, 2) || other.Area.Touches(corridor.Area, 3)) return null;

            if (used != null)
            {
                parent.FreeDoors.Remove(used);
                parent.UsedDoors.Add(used);
            }
            else parent.Entries.Add(new[] { x + Math.Abs(dy) * 2, y + Math.Abs(dx) * 2, -dx, -dy });
            if (piece != null)
            {
                room.FreeDoors.AddRange(piece.Doors);
                room.FreeDoors.Remove(door);
                room.UsedDoors.Add(door);
            }
            else room.Entries.Add(new[] { endX + Math.Abs(dy) * 2, endY + Math.Abs(dx) * 2, dx, dy });
            layout.Corridors.Add(corridor);
            layout.CorridorLengths.Add(length);
            layout.Rooms.Add(room);
            layout.Count += Counted(piece);
            if (piece == null) layout.Plain++;
            return room;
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

        private const int CoolRoomOdds = 7, CoolCorridorOdds = 11;

        private static void Mark(bool[,] cells, Rect area)
        {
            for (int y = area.Y; y < area.Y + area.H; y++)
                for (int x = area.X; x < area.X + area.W; x++)
                    cells[x, y] = true;
        }

        private static void Streaks(Layout layout, bool[,] plain, bool[,] cool, LavaField field, out double spread, out double coherence)
        {
            var angles = new List<double>();
            var scores = new List<double>();
            var lava = new HashSet<int>();
            foreach (Room room in layout.Rooms)
            {
                if (room.Piece != null) continue;
                Rect r = room.Area;
                lava.Clear();
                for (int y = r.Y; y < r.Y + r.H; y++)
                    for (int x = r.X; x < r.X + r.W; x++)
                        if (plain[x, y] && !cool[x, y] && field.IsLava(x, y)) lava.Add(x << 16 | y);
                if (lava.Count < 12) continue;
                double best = -1;
                int bestDeg = 0;
                for (int deg = 0; deg < 180; deg += 5)
                {
                    double ux = Math.Cos(deg * Math.PI / 180), uy = Math.Sin(deg * Math.PI / 180);
                    int hit = 0, tot = 0;
                    foreach (int c in lava)
                        for (int k = 2; k <= 4; k++)
                        {
                            int qx = (c >> 16) + (int)Math.Round(ux * k), qy = (c & 0xffff) + (int)Math.Round(uy * k);
                            if (qx < r.X || qy < r.Y || qx >= r.X + r.W || qy >= r.Y + r.H || !plain[qx, qy]) continue;
                            tot++;
                            if (lava.Contains(qx << 16 | qy)) hit++;
                        }
                    double score = hit / (double)Math.Max(1, tot);
                    if (score > best) { best = score; bestDeg = deg; }
                }
                angles.Add(bestDeg);
                scores.Add(best);
            }
            spread = 0;
            coherence = 1;
            if (angles.Count == 0) return;
            double cx = 0, sy = 0;
            foreach (double a in angles) { cx += Math.Cos(2 * a * Math.PI / 180); sy += Math.Sin(2 * a * Math.PI / 180); }
            double len = Math.Sqrt(cx * cx + sy * sy) / angles.Count;
            spread = len < 1 ? Math.Sqrt(-2 * Math.Log(Math.Max(len, 1e-9))) * 180 / Math.PI / 2 : 0;
            scores.Sort();
            int n = scores.Count;
            coherence = n % 2 == 1 ? scores[n / 2] : (scores[n / 2 - 1] + scores[n / 2]) / 2;
        }

        private static void Fill(string[,] ground, bool[,] plain, Rect area, bool round)
        {
            int cut = area.W / 4;
            for (int y = area.Y; y < area.Y + area.H; y++)
                for (int x = area.X; x < area.X + area.W; x++)
                {
                    if (round && Math.Min(x - area.X, area.X + area.W - 1 - x) + Math.Min(y - area.Y, area.Y + area.H - 1 - y) < cut) continue;
                    ground[x, y] = Volcanic;
                    plain[x, y] = true;
                }
        }

        private sealed class LavaField
        {
            private const double Reach = 420, Step = 0.25;
            private readonly double nx, ny, tx, ty;
            private readonly double[] bendX = new double[2], bendY = new double[2], bendPhase = new double[2], bendSize = new double[2];
            private readonly double wobbleLength, wobblePhase;
            private readonly bool[] lava;
            public readonly double Angle;

            private static readonly int[][] Thickness = { new[] { 1, 22 }, new[] { 2, 37 }, new[] { 3, 20 }, new[] { 4, 11 }, new[] { 5, 4 }, new[] { 6, 2 }, new[] { 7, 1 }, new[] { 8, 2 }, new[] { 10, 1 } };
            private static readonly int[][] Gap = { new[] { 2, 4 }, new[] { 3, 27 }, new[] { 4, 30 }, new[] { 5, 19 }, new[] { 6, 10 }, new[] { 7, 5 }, new[] { 8, 1 }, new[] { 10, 2 }, new[] { 11, 1 } };

            public LavaField(Random random)
            {
                Angle = random.NextDouble() * 180;
                double a = Angle * Math.PI / 180;
                tx = Math.Cos(a);
                ty = Math.Sin(a);
                nx = -ty;
                ny = tx;
                for (int i = 0; i < 2; i++)
                {
                    double b = random.NextDouble() * Math.PI * 2, length = 30 + random.NextDouble() * 30;
                    bendX[i] = Math.Cos(b) * 2 * Math.PI / length;
                    bendY[i] = Math.Sin(b) * 2 * Math.PI / length;
                    bendPhase[i] = random.NextDouble() * Math.PI * 2;
                    bendSize[i] = length * (0.07 + random.NextDouble() * 0.05);
                }
                wobbleLength = 6 + random.NextDouble() * 6;
                wobblePhase = random.NextDouble() * Math.PI * 2;
                lava = new bool[(int)(Reach * 2 / Step)];
                double s = -Reach + random.NextDouble() * 8;
                while (s < Reach)
                {
                    double thick = Thickness[Pick(random, Thickness)][0] + random.NextDouble() * 0.8;
                    for (double u = s; u < s + thick && u < Reach; u += Step) lava[(int)((u + Reach) / Step)] = true;
                    s += thick + Gap[Pick(random, Gap)][0] + 1 + random.NextDouble();
                }
            }

            public bool IsLava(int x, int y)
            {
                double px = x + 0.5, py = y + 0.5;
                double s = px * nx + py * ny, along = px * tx + py * ty;
                for (int i = 0; i < 2; i++) s += bendSize[i] * Math.Sin(px * bendX[i] + py * bendY[i] + bendPhase[i]);
                s += 0.2 * Math.Sin(along * 2 * Math.PI / wobbleLength + wobblePhase);
                int index = (int)((s + Reach) / Step);
                return index >= 0 && index < lava.Length && lava[index];
            }
        }

        private static void CrossCorridor(string[,] ground, Corridor corridor, Random random)
        {
            Rect a = corridor.Area;
            if (corridor.Vertical)
                Walk(ground, a.X + 1 + random.Next(2), a.Y, a.X + 1 + random.Next(2), a.Y + a.H - 1, new Rect(a.X, a.Y, CorridorWidth - 1, a.H), 6, random, true);
            else
                Walk(ground, a.X, a.Y + 1 + random.Next(2), a.X + a.W - 1, a.Y + 1 + random.Next(2), new Rect(a.X, a.Y, a.W, CorridorWidth - 1), 6, random, true);
        }

        private static void CrossRoom(string[,] ground, Room room, Random random)
        {
            Rect a = room.Area;
            int cx = a.X + a.W / 2, cy = a.Y + a.H / 2;
            Rect bounds = room.Kind == RoomKind.Round ? new Rect(a.X + a.W / 4, a.Y + a.H / 4, a.W / 2, a.H / 2) : new Rect(a.X + 1, a.Y + 1, a.W - 3, a.H - 3);
            var doors = room.Entries.ConvertAll(e => new[] { e[0] + e[2], e[1] + e[3] });
            int wx = bounds.X + random.Next(Math.Max(1, bounds.W)), wy = bounds.Y + random.Next(Math.Max(1, bounds.H));
            if (room.Kind == RoomKind.Spawn || doors.Count < 2)
            {
                if (room.Kind == RoomKind.Spawn) { wx = cx; wy = cy; }
                foreach (int[] door in doors)
                    Walk(ground, door[0], door[1], wx, wy, bounds, 2, random);
                return;
            }
            foreach (int[] door in doors)
                Walk(ground, door[0], door[1], wx, wy, bounds, 2, random, false, 1);
            var lava = new List<int[]>();
            for (int y = a.Y; y < a.Y + a.H; y++)
                for (int x = a.X; x < a.X + a.W; x++)
                    if (ground[x, y] == Lava || ground[x, y] == LavaPath) lava.Add(new[] { x, y });
            int want = (int)Math.Round(0.18 * lava.Count);
            for (int tries = 0; want > 0 && tries < lava.Count * 4; tries++)
            {
                int[] c = lava[random.Next(lava.Count)];
                if (ground[c[0], c[1]] != Lava) continue;
                int length = 1 + random.Next(3);
                bool alongX = random.Next(2) == 0;
                for (int s = 0; s < length && want > 0; s++)
                    for (int k = 0; k < 2 && want > 0; k++)
                    {
                        int nx = c[0] + (alongX ? s : k), ny = c[1] + (alongX ? k : s);
                        if (nx >= a.X && ny >= a.Y && nx < a.X + a.W && ny < a.Y + a.H && ground[nx, ny] == Lava)
                        {
                            ground[nx, ny] = LavaPath;
                            want--;
                        }
                    }
            }
        }

        private static void Walk(string[,] ground, int x, int y, int toX, int toY, Rect bounds, int wander, Random random, bool aroundLava = false, int lanes = 2)
        {
            Pave(ground, x, y, Math.Abs(toX - x) >= Math.Abs(toY - y), lanes);
            for (int steps = 0; x != toX || y != toY; steps++)
            {
                int dx = toX - x, dy = toY - y;
                bool mainX = Math.Abs(dx) >= Math.Abs(dy);
                int dodge = 0;
                if (aroundLava && steps < 200 && Math.Max(Math.Abs(dx), Math.Abs(dy)) > Math.Min(Math.Abs(dx), Math.Abs(dy)) + 1)
                {
                    int ax = mainX ? x + Math.Sign(dx) : x, ay = mainX ? y : y + Math.Sign(dy);
                    if (Hot(ground, ax, ay, mainX))
                        foreach (int side in random.Next(2) == 0 ? new[] { -1, 1 } : new[] { 1, -1 })
                        {
                            int sx = mainX ? x : x + side, sy = mainX ? y + side : y;
                            if (sx < bounds.X || sy < bounds.Y || sx >= bounds.X + bounds.W || sy >= bounds.Y + bounds.H) continue;
                            if (!Hot(ground, mainX ? sx + Math.Sign(dx) : sx, mainX ? sy : sy + Math.Sign(dy), mainX)) { dodge = side; break; }
                        }
                }
                if (dodge != 0 || (steps < 200 && random.Next(wander) == 0 && Math.Max(Math.Abs(dx), Math.Abs(dy)) > Math.Min(Math.Abs(dx), Math.Abs(dy)) + 1))
                {
                    int side = dodge != 0 ? dodge : random.Next(2) == 0 ? -1 : 1;
                    int sx = mainX ? x : x + side, sy = mainX ? y + side : y;
                    if (sx >= bounds.X && sy >= bounds.Y && sx < bounds.X + bounds.W && sy < bounds.Y + bounds.H)
                    {
                        x = sx;
                        y = sy;
                        Pave(ground, x, y, !mainX, lanes);
                        continue;
                    }
                }
                bool stepX = dy == 0 || (dx != 0 && random.Next(Math.Abs(dx) + Math.Abs(dy)) < Math.Abs(dx));
                if (stepX) x += Math.Sign(dx);
                else y += Math.Sign(dy);
                Pave(ground, x, y, stepX, lanes);
            }
        }

        private static bool Hot(string[,] ground, int x, int y, bool alongX)
        {
            for (int k = 0; k < 2; k++)
            {
                int px = alongX ? x : x + k, py = alongX ? y + k : y;
                if (px >= 0 && py >= 0 && px < Width && py < Height && ground[px, py] == Lava) return true;
            }
            return false;
        }

        private static void Pave(string[,] ground, int x, int y, bool alongX, int lanes = 2)
        {
            for (int k = 0; k < lanes; k++)
            {
                int px = alongX ? x : x + k, py = alongX ? y + k : y;
                if (ground[px, py] == Lava) ground[px, py] = LavaPath;
            }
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

        private static readonly string[] CrowdNames =
        {
            "Brute of the Abyss", "Brute Warrior of the Abyss", "Imp of the Abyss", "Blacksmith of the Abyss", "Demon of the Abyss",
            "Demon Mage of the Abyss", "Demon Warrior of the Abyss", WhiteDemon
        };
        private static readonly int[][] Crowd = { new[] { 135 }, new[] { 132 }, new[] { 59 }, new[] { 51 }, new[] { 51 }, new[] { 46 }, new[] { 44 }, new[] { 10 } };
        private static readonly int[][] RoomCrowd = { new[] { 3, 4 }, new[] { 4, 8 }, new[] { 5, 19 }, new[] { 6, 20 }, new[] { 7, 25 }, new[] { 8, 12 }, new[] { 9, 11 } };
        private static readonly int[][] CorridorCrowd = { new[] { 0, 47 }, new[] { 1, 19 }, new[] { 2, 7 }, new[] { 3, 4 } };

        private static string[] FortCrew(AbyssPrefabs.Prefab prefab)
        {
            if (prefab == AbyssPrefabs.FortQuad) return new[] { "Brute of the Abyss", "Brute Warrior of the Abyss", "Demon of the Abyss", "Imp of the Abyss", WhiteDemon };
            if (prefab == AbyssPrefabs.FortHall)
                return new[] { "Blacksmith of the Abyss", "Brute of the Abyss", "Brute of the Abyss", "Brute Warrior of the Abyss", "Brute Warrior of the Abyss",
                    "Demon of the Abyss", "Imp of the Abyss", "Imp of the Abyss", WhiteDemon };
            if (prefab == AbyssPrefabs.FortPlus)
                return new[] { "Blacksmith of the Abyss", "Blacksmith of the Abyss", "Brute of the Abyss", "Brute of the Abyss", "Brute of the Abyss", "Brute of the Abyss",
                    "Brute Warrior of the Abyss", "Brute Warrior of the Abyss", "Brute Warrior of the Abyss", "Brute Warrior of the Abyss",
                    "Demon Warrior of the Abyss", "Demon Warrior of the Abyss", WhiteDemon };
            return new[] { "Brute of the Abyss", "Brute of the Abyss", "Brute of the Abyss", "Brute of the Abyss", "Brute of the Abyss", "Demon of the Abyss",
                "Demon Mage of the Abyss", "Demon Mage of the Abyss", "Demon Warrior of the Abyss", "Demon Warrior of the Abyss", "Imp of the Abyss", WhiteDemon };
        }

        private static int AddEnemies(JmMap map, Layout layout, Random random, Summary summary, Variant v)
        {
            int placed = 0;
            foreach (Room room in layout.Rooms)
            {
                if (room.Kind == RoomKind.Spawn || room.Kind == RoomKind.Boss || room.Kind == RoomKind.Treasure) continue;
                if (room.Piece != null && v.Placed != null)
                {
                    int cut = PlaceCut(map, room, v);
                    placed += cut;
                    summary.FortCrews.Add(room.Piece.Prefab.Name + ": " + cut);
                    continue;
                }
                if (room.Piece != null)
                {
                    string[] crew = FortCrew(room.Piece.Prefab);
                    int fortPlaced = 0;
                    var areas = new List<Rect>();
                    Rect a = room.Area;
                    if (room.Piece.Prefab == AbyssPrefabs.FortQuad)
                        for (int q = 0; q < 4; q++)
                            areas.Add(new Rect(a.X + (q % 2) * (a.W / 2), a.Y + (q / 2) * (a.H / 2), a.W / 2, a.H / 2));
                    else areas.Add(a);
                    bool[] hall = FortFloor(map, a);
                    foreach (Rect area in areas)
                        foreach (string id in crew)
                            if (Place(map, area, id, random, hall)) fortPlaced++;
                    placed += fortPlaced;
                    summary.FortCrews.Add(room.Piece.Prefab.Name + ": " + fortPlaced);
                    continue;
                }
                int count = RoomCrowd[Pick(random, RoomCrowd)][0], roomPlaced = 0;
                for (int i = 0; i < count; i++)
                    if (Place(map, room.Area, (v.CrowdNames ?? CrowdNames)[Pick(random, v.Crowd ?? Crowd)], random)) roomPlaced++;
                placed += roomPlaced;
                summary.RoomCrowds.Add(roomPlaced);
            }

            Room boss = layout.Boss;
            summary.BossX = boss.Area.X + boss.Piece.SpotX;
            summary.BossY = boss.Area.Y + boss.Piece.SpotY;
            PaintEntity(map, summary.BossX, summary.BossY, v.BossName, null);
            if (v.Placed != null) placed += PlaceCut(map, boss, v);
            else for (int i = 0; i < 6; i++)
            {
                double angle = Math.PI / 3 * i + Math.PI / 6;
                if (PlaceNear(map, summary.BossX + (int)Math.Round(Math.Cos(angle) * 13), summary.BossY + (int)Math.Round(Math.Sin(angle) * 13), WhiteDemon)) placed++;
            }

            if (layout.Treasure != null)
            {
                Room t = layout.Treasure;
                summary.IdolX = t.Area.X + t.Piece.SpotX;
                summary.IdolY = t.Area.Y + t.Piece.SpotY;
                PaintEntity(map, summary.IdolX, summary.IdolY, Idol, null);
                foreach (string minion in new[] { "Brute of the Abyss", "Brute Warrior of the Abyss", "Imp of the Abyss", "Demon Warrior of the Abyss" })
                    if (Place(map, t.Area, minion, random)) placed++;
            }

            foreach (Corridor corridor in layout.Corridors)
            {
                int count = CorridorCrowd[Pick(random, CorridorCrowd)][0], corridorPlaced = 0;
                for (int i = 0; i < count; i++)
                    if (Place(map, corridor.Area, (v.CrowdNames ?? CrowdNames)[Pick(random, v.Crowd ?? Crowd)], random)) corridorPlaced++;
                placed += corridorPlaced;
                summary.CorridorCrowds.Add(corridorPlaced);
            }
            return placed;
        }

        private static bool Safe(JmMap map, int index)
        {
            string tile = map.Ground[index];
            return tile != null && tile != Composite && map.Object[index] == null && map.Region[index] == null;
        }

        private static bool[] FortFloor(JmMap map, Rect a)
        {
            var hall = new bool[map.Ground.Length];
            Func<int, int, bool> floor = (x, y) => map.Ground[map.Index(x, y)] != null && map.Ground[map.Index(x, y)] != Composite
                && map.Object[map.Index(x, y)] != Wall;
            for (int y = a.Y; y + 7 <= a.Y + a.H; y++)
                for (int x = a.X; x + 7 <= a.X + a.W; x++)
                {
                    bool fits = true;
                    for (int dy = 0; dy < 7 && fits; dy++)
                        for (int dx = 0; dx < 7 && fits; dx++)
                            fits = floor(x + dx, y + dy);
                    if (!fits) continue;
                    for (int dy = 0; dy < 7; dy++)
                        for (int dx = 0; dx < 7; dx++)
                            hall[map.Index(x + dx, y + dy)] = true;
                }
            return hall;
        }

        private static bool Place(JmMap map, Rect area, string id, Random random, bool[] within = null)
        {
            var free = new List<int>();
            var lava = new List<int>();
            int paved = 0;
            for (int y = area.Y; y < area.Y + area.H; y++)
                for (int x = area.X; x < area.X + area.W; x++)
                {
                    int index = map.Index(x, y);
                    if (within != null && !within[index]) continue;
                    if (Safe(map, index))
                    {
                        free.Add(index);
                        if (map.Ground[index] == Lava) lava.Add(index);
                    }
                    else if (map.Ground[index] == LavaPath) paved++;
                }
            if (free.Count == 0) return false;
            int pick = random.Next(free.Count + (lava.Count > 0 ? paved : 0));
            map.Object[pick < free.Count ? free[pick] : lava[random.Next(lava.Count)]] = id;
            return true;
        }

        private static int PlaceCut(JmMap map, Room room, Variant v)
        {
            int count = 0;
            foreach (var thing in v.Placed(room.Piece.Prefab))
            {
                if (PlaceNear(map, room.Area.X + thing.Value[0], room.Area.Y + thing.Value[1], thing.Key)) count++;
            }
            return count;
        }

        private static bool PlaceNear(JmMap map, int x, int y, string id)
        {
            for (int r = 0; r < 6; r++)
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        int index = map.Index(x + dx, y + dy);
                        if (!Safe(map, index)) continue;
                        map.Object[index] = id;
                        return true;
                    }
            return false;
        }

        private static void PaintEntity(JmMap map, int x, int y, string objectId, string region)
        {
            int index = map.Index(x, y);
            map.Object[index] = objectId;
            map.Region[index] = region;
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
