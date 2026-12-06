using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;

namespace wServer.realm.worlds
{
    public static class ForbiddenJungleMapGenerator
    {
        public const int Width = 256, Height = 256;
        public const int Belt = 15;
        public const int Margin = Belt + 4;
        public const int Route = 10;
        public const int Side = 5;
        public const double HallHalf = 2.0;
        public const string Boss = "Mixcoatl the Masked God";
        public const string HallGround = "Hallway Dirt", JungleGround = "SpiderDirt", HoleGround = "Spider Dirt Hole";
        private const string Tree = "Jungle Tree Big", Plant = "Jungle Plant Unbreakable", Flowers = "Jungle Flowers Solid", Grass = "Jungle Grass Solid";

        public sealed class Summary
        {
            public int Rooms, Hallways, Enemies, Solids, RouteLength;
            public int SpawnX, SpawnY, BossX, BossY;
            public readonly List<int[]> RoomSpots = new List<int[]>();
            public readonly List<string> Prefabs = new List<string>();
        }

        private sealed class Room
        {
            public RoomPrefab Prefab;
            public bool FlipX, FlipY;
            public int X, Y;
            public Room Parent;
            public int Depth;
            public int W { get { return Prefab.Width; } }
            public int H { get { return Prefab.Height; } }
            public double CX { get { return X + W / 2.0; } }
            public double CY { get { return Y + H / 2.0; } }
            public double R { get { return Math.Max(W, H) / 2.0; } }

            public string Cell(int mx, int my)
            {
                int x = mx - X, y = my - Y;
                if (x < 0 || y < 0 || x >= W || y >= H) return "|";
                return Prefab.Cell(FlipX ? W - 1 - x : x, FlipY ? H - 1 - y : y);
            }

            public bool Floor(int mx, int my)
            {
                return Cell(mx, my).Split('|')[0].Length > 0;
            }

            public int SpotX { get { return X + (FlipX ? W - 1 - Prefab.SpotX : Prefab.SpotX); } }
            public int SpotY { get { return Y + (FlipY ? H - 1 - Prefab.SpotY : Prefab.SpotY); } }
        }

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
                var rooms = Layout(random);
                if (rooms != null) return Paint(rooms, random, out summary);
            }
            throw new InvalidOperationException("The Forbidden Jungle found no layout for seed " + seed + ".");
        }

        private static List<Room> Layout(Random random)
        {
            var rooms = new List<Room>();
            var floor = new bool[Width, Height];
            var spawn = new Room { Prefab = ForbiddenJunglePrefabs.Spawns[random.Next(ForbiddenJunglePrefabs.Spawns.Length)] };
            Flip(spawn, random);
            spawn.X = Width / 2 - spawn.W / 2 + random.Next(-40, 41);
            spawn.Y = Height / 2 - spawn.H / 2 + random.Next(-40, 41);
            rooms.Add(spawn);
            Mark(floor, spawn, null);

            var pool = new List<RoomPrefab>(ForbiddenJunglePrefabs.Rooms);
            Shuffle(pool, random);
            int next = 0;
            Room parent = spawn;
            for (int i = 0; i < Route - 1; i++)
            {
                Room room = Attach(rooms, floor, parent, pool[next++], random);
                if (room == null) return null;
                parent = room;
            }
            Room boss = Attach(rooms, floor, parent, ForbiddenJunglePrefabs.Bosses[0], random, false);
            if (boss == null) return null;
            for (int tries = 0; tries < 200 && rooms.Count < Route + 1 + Side; tries++)
            {
                Room from = rooms[1 + random.Next(rooms.Count - 1)];
                if (from == boss) continue;
                if (Attach(rooms, floor, from, pool[next], random) != null) next++;
            }
            return rooms.Count == Route + 1 + Side ? rooms : null;
        }

        private static void Flip(Room room, Random random)
        {
            room.FlipX = random.Next(2) == 0;
            room.FlipY = random.Next(2) == 0;
        }

        private static Room Attach(List<Room> rooms, bool[,] floor, Room from, RoomPrefab prefab, Random random, bool flip = true)
        {
            for (int tries = 0; tries < 24; tries++)
            {
                var room = new Room { Prefab = prefab, Parent = from, Depth = from.Depth + 1 };
                if (flip) Flip(room, random);
                double angle = random.NextDouble() * 2 * Math.PI, gap = 1 + random.NextDouble() * 3;
                double d = from.R + room.R + gap;
                room.X = (int) Math.Round(from.CX + Math.Cos(angle) * d - room.W / 2.0);
                room.Y = (int) Math.Round(from.CY + Math.Sin(angle) * d - room.H / 2.0);
                if (room.X < Margin || room.Y < Margin || room.X + room.W > Width - Margin || room.Y + room.H > Height - Margin) continue;
                var mine = new List<int[]>();
                for (int y = room.Y; y < room.Y + room.H; y++)
                    for (int x = room.X; x < room.X + room.W; x++)
                        if (room.Floor(x, y)) mine.Add(new[] { x, y });
                foreach (var c in Hall(from, room))
                    if (!room.Floor(c[0], c[1]) && !from.Floor(c[0], c[1])) mine.Add(c);
                bool clash = false;
                foreach (var c in mine)
                {
                    for (int dy = -2; dy <= 2 && !clash; dy++)
                        for (int dx = -2; dx <= 2 && !clash; dx++)
                        {
                            int x = c[0] + dx, y = c[1] + dy;
                            if (floor[x, y] && !from.Floor(x, y)) clash = true;
                        }
                    if (clash) break;
                }
                if (clash) continue;
                bool touch = false;
                for (int y = room.Y; y < room.Y + room.H && !touch; y++)
                    for (int x = room.X; x < room.X + room.W && !touch; x++)
                    {
                        if (!room.Floor(x, y)) continue;
                        for (int dy = -1; dy <= 1 && !touch; dy++)
                            for (int dx = -1; dx <= 1 && !touch; dx++)
                                if (from.Floor(x + dx, y + dy)) touch = true;
                    }
                if (touch) continue;
                rooms.Add(room);
                Mark(floor, room, from);
                return room;
            }
            return null;
        }

        private static void Mark(bool[,] floor, Room room, Room from)
        {
            for (int y = room.Y; y < room.Y + room.H; y++)
                for (int x = room.X; x < room.X + room.W; x++)
                    if (room.Floor(x, y)) floor[x, y] = true;
            if (from != null)
                foreach (var c in Hall(from, room)) floor[c[0], c[1]] = true;
        }

        private static List<int[]> Hall(Room a, Room b)
        {
            var o = new List<int[]>();
            double ax = a.CX, ay = a.CY, bx = b.CX, by = b.CY, dx = bx - ax, dy = by - ay, len2 = dx * dx + dy * dy;
            int x0 = (int) Math.Floor(Math.Min(ax, bx) - 3), x1 = (int) Math.Ceiling(Math.Max(ax, bx) + 3);
            int y0 = (int) Math.Floor(Math.Min(ay, by) - 3), y1 = (int) Math.Ceiling(Math.Max(ay, by) + 3);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    if (x < 0 || y < 0 || x >= Width || y >= Height) continue;
                    double px = x + 0.5, py = y + 0.5, t = len2 == 0 ? 0 : Math.Max(0, Math.Min(1, ((px - ax) * dx + (py - ay) * dy) / len2));
                    double ex = px - ax - t * dx, ey = py - ay - t * dy;
                    if (ex * ex + ey * ey <= HallHalf * HallHalf) o.Add(new[] { x, y });
                }
            return o;
        }

        private static void Shuffle<T>(List<T> list, Random random)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                T t = list[i];
                list[i] = list[j];
                list[j] = t;
            }
        }

        private static JmMap Paint(List<Room> rooms, Random random, out Summary summary)
        {
            var ground = new string[Width, Height];
            var objects = new string[Width, Height];
            Room boss = rooms[Route];
            summary = new Summary { Rooms = rooms.Count, Hallways = rooms.Count - 1, RouteLength = boss.Depth };
            foreach (Room room in rooms)
                if (room.Parent != null)
                    foreach (var c in Hall(room.Parent, room))
                        ground[c[0], c[1]] = HallGround;
            foreach (Room room in rooms)
            {
                summary.Prefabs.Add(room.Prefab.Name);
                summary.RoomSpots.Add(new[] { room.SpotX, room.SpotY });
                for (int y = room.Y; y < room.Y + room.H; y++)
                    for (int x = room.X; x < room.X + room.W; x++)
                    {
                        string[] c = room.Cell(x, y).Split('|');
                        if (c[0].Length == 0) continue;
                        ground[x, y] = c[0];
                        objects[x, y] = c[1].Length > 0 ? c[1] : null;
                        if (objects[x, y] != null && IsEnemy(objects[x, y])) summary.Enemies++;
                    }
            }

            var reached = new bool[Width, Height];
            var walk = new Queue<int>();
            reached[rooms[0].SpotX, rooms[0].SpotY] = true;
            walk.Enqueue(rooms[0].SpotY * Width + rooms[0].SpotX);
            while (walk.Count > 0)
            {
                int i = walk.Dequeue(), x = i % Width, y = i / Width;
                foreach (var o in new[] { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } })
                {
                    int nx = x + o[0], ny = y + o[1];
                    if (reached[nx, ny] || ground[nx, ny] == null || objects[nx, ny] != null && Blocks(objects[nx, ny]) && objects[nx, ny] != "Jungle Plant Solid") continue;
                    reached[nx, ny] = true;
                    walk.Enqueue(ny * Width + nx);
                }
            }
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    if (ground[x, y] != null && !reached[x, y] && (objects[x, y] == null || !Blocks(objects[x, y])))
                    {
                        if (objects[x, y] != null && IsEnemy(objects[x, y])) summary.Enemies--;
                        ground[x, y] = null;
                        objects[x, y] = null;
                    }

            var dist = new int[Width, Height];
            var queue = new Queue<int>();
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    bool open = ground[x, y] != null && (objects[x, y] == null || !Blocks(objects[x, y]));
                    dist[x, y] = open ? 0 : -1;
                    if (open) queue.Enqueue(y * Width + x);
                }
            while (queue.Count > 0)
            {
                int i = queue.Dequeue(), x = i % Width, y = i / Width;
                if (dist[x, y] >= Belt) continue;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= Width || ny >= Height || dist[nx, ny] >= 0 || ground[nx, ny] != null) continue;
                        dist[nx, ny] = dist[x, y] + 1;
                        queue.Enqueue(ny * Width + nx);
                    }
            }
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    if (dist[x, y] <= 0 || ground[x, y] != null) continue;
                    string solid;
                    int roll = random.Next(100);
                    if (dist[x, y] == 1) solid = roll < 77 ? Tree : Plant;
                    else if (roll < 15) solid = null;
                    else
                    {
                        roll = random.Next(100);
                        solid = roll < 35 ? Tree : roll < 58 ? Plant : roll < 82 ? Flowers : Grass;
                    }
                    int hole = random.Next(100);
                    ground[x, y] = solid == Tree && hole < 30 || solid == Plant && hole < 19 ? HoleGround : JungleGround;
                    objects[x, y] = solid;
                    if (solid != null) summary.Solids++;
                }

            var map = new JmMap(Width, Height);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int index = map.Index(x, y);
                    map.Ground[index] = ground[x, y];
                    map.Object[index] = objects[x, y];
                }
            Room s = rooms[0];
            summary.SpawnX = s.SpotX;
            summary.SpawnY = s.SpotY;
            int spawn = map.Index(s.SpotX, s.SpotY);
            map.Object[spawn] = "Portal of Cowardice";
            map.Region[spawn] = "Spawn";
            summary.BossX = boss.SpotX;
            summary.BossY = boss.SpotY;
            return map;
        }

        private static bool Blocks(string o)
        {
            return o == "Jungle Rock" || o == "Jungle Plant Solid" || o == "Jungle Brazier" || o == Tree || o == Plant || o == Flowers || o == Grass;
        }

        private static readonly HashSet<string> Enemies = new HashSet<string>
        {
            "Totem Spirit", "Basilisk Baby", "Basilisk", "Mask Shaman", "Mask Hunter", "Mask Warrior", "Jungle Fire", "Jungle Totem", "Boss Totem", Boss
        };

        public static bool IsEnemy(string o)
        {
            return Enemies.Contains(o);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
