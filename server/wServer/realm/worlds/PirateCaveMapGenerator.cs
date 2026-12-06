using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;

namespace wServer.realm.worlds
{
    public static class PirateCaveMapGenerator
    {
        public const int Width = 128;
        public const int Height = 128;
        public const int SafeMargin = 14;

        private const int RoomClearance = 4;
        private const int CorridorClearance = 3;
        private const int TargetRooms = 15;
        private const int MinimumRooms = 11;
        private const int SpawnRadius = 10;
        private const int SideBeachRadius = 8;

        private enum RoomKind
        {
            Sand,
            WoodHorizontal,
            WoodVertical,
            Hut,
            Ship
        }

        private sealed class Rect
        {
            public int X, Y, W, H;

            public Rect(int x, int y, int w, int h)
            {
                X = x;
                Y = y;
                W = w;
                H = h;
            }

            public bool Touches(Rect other, int gap)
            {
                return X - gap < other.X + other.W && other.X < X + W + gap && Y - gap < other.Y + other.H && other.Y < Y + H + gap;
            }

            public bool Inside()
            {
                return X >= SafeMargin && Y >= SafeMargin && X + W <= Width - SafeMargin && Y + H <= Height - SafeMargin;
            }
        }

        private sealed class Room
        {
            public Rect Area;
            public RoomKind Kind;
            public int Depth;
            public PirateCavePrefabs.Prefab Prefab;
            public List<PirateCavePrefabs.Door> FreeDoors = new List<PirateCavePrefabs.Door>();
        }

        private sealed class Layout
        {
            public readonly List<Room> Rooms = new List<Room>();
            public readonly List<Rect> Corridors = new List<Rect>();
            public readonly List<bool> CorridorVertical = new List<bool>();
            public Room Ship;
            public Room Spawn;
        }

        public static JmMap Generate(int seed)
        {
            for (int attempt = 0; attempt < 200; attempt++)
            {
                var random = new Random(unchecked(seed + attempt * 6151));
                Layout layout = BuildLayout(random);
                if (layout != null) return Paint(layout, random);
            }
            throw new InvalidOperationException("Pirate Cave found no layout for seed " + seed + ".");
        }

        private static Layout BuildLayout(Random random)
        {
            var layout = new Layout();
            var prefab = PirateCavePrefabs.Ship;
            int left = SafeMargin + random.Next(0, 5);
            int right = Width - SafeMargin - prefab.Width - random.Next(0, 5);
            int top = SafeMargin + random.Next(0, 5);
            int bottom = Height - SafeMargin - prefab.Height - random.Next(0, 5);
            var ship = new Room
            {
                Area = new Rect(random.Next(2) == 0 ? left : right, random.Next(2) == 0 ? top : bottom, prefab.Width, prefab.Height),
                Kind = RoomKind.Ship,
                Prefab = prefab
            };
            ship.FreeDoors.AddRange(prefab.Doors);
            layout.Ship = ship;
            layout.Rooms.Add(ship);

            int wood = 0, huts = 0, beaches = 0;
            for (int attempt = 0; attempt < 900 && wood < TargetRooms; attempt++)
            {
                Room parent = layout.Rooms[random.Next(layout.Rooms.Count)];
                RoomKind kind = random.Next(2) == 0 ? RoomKind.WoodHorizontal : RoomKind.WoodVertical;
                if (huts < 2 && random.Next(4) == 0) kind = RoomKind.Hut;
                else if (beaches < 1 && random.Next(8) == 0) kind = RoomKind.Sand;
                Room child = Attach(layout, parent, kind, SideBeachRadius, random);
                if (child == null) continue;
                if (kind == RoomKind.Hut) huts++;
                else if (kind == RoomKind.Sand) beaches++;
                else wood++;
            }
            if (wood < MinimumRooms || huts == 0) return null;

            var deepest = new List<Room>(layout.Rooms);
            deepest.Sort((a, b) => b.Depth.CompareTo(a.Depth));
            foreach (Room parent in deepest)
            {
                if (parent.Depth < 3) break;
                for (int attempt = 0; attempt < 40; attempt++)
                {
                    layout.Spawn = Attach(layout, parent, RoomKind.Sand, SpawnRadius, random);
                    if (layout.Spawn != null) return layout;
                }
            }
            return null;
        }

        private static Room Attach(Layout layout, Room parent, RoomKind kind, int radius, Random random)
        {
            int x, y, dx, dy;
            PirateCavePrefabs.Door used = null;
            Rect from = parent.Area;
            if (parent.Prefab != null)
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
                bool sand = parent.Kind == RoomKind.Sand;
                x = dx < 0 ? from.X - 1 : dx > 0 ? from.X + from.W : sand ? from.X + from.W / 2 : from.X + random.Next(from.W - 1);
                y = dy < 0 ? from.Y - 1 : dy > 0 ? from.Y + from.H : sand ? from.Y + from.H / 2 : from.Y + random.Next(from.H - 1);
            }

            int length = random.Next(4, 14);
            int endX = x + dx * (length - 1);
            int endY = y + dy * (length - 1);
            bool vertical = dx == 0;
            Rect corridor = vertical
                ? new Rect(x, Math.Min(y, endY), 2, length)
                : new Rect(Math.Min(x, endX), y, length, 2);

            var room = new Room { Kind = kind, Depth = parent.Depth + 1 };
            int width, height;
            if (kind == RoomKind.Hut)
            {
                room.Prefab = PirateCavePrefabs.Hut;
                PirateCavePrefabs.Door door = Array.Find(room.Prefab.Doors, d => d.DX == -dx && d.DY == -dy);
                if (door == null) return null;
                room.Area = new Rect(endX + dx - door.X, endY + dy - door.Y, room.Prefab.Width, room.Prefab.Height);
            }
            else
            {
                width = kind == RoomKind.Sand ? radius * 2 + 1 : random.Next(6, 15);
                height = kind == RoomKind.Sand ? radius * 2 + 1 : random.Next(6, 13);
                int along = vertical ? (kind == RoomKind.Sand ? radius : random.Next(width - 1)) : (kind == RoomKind.Sand ? radius : random.Next(height - 1));
                room.Area = vertical
                    ? new Rect(x - along, dy < 0 ? endY - height : endY + 1, width, height)
                    : new Rect(dx < 0 ? endX - width : endX + 1, y - along, width, height);
            }

            if (!room.Area.Inside() || !corridor.Inside()) return null;
            foreach (Room other in layout.Rooms)
            {
                if (other.Area.Touches(room.Area, RoomClearance)) return null;
                if (other != parent && other.Area.Touches(corridor, CorridorClearance)) return null;
            }
            foreach (Rect other in layout.Corridors)
                if (other.Touches(room.Area, CorridorClearance) || other.Touches(corridor, CorridorClearance)) return null;

            if (kind == RoomKind.Sand) corridor = Extend(corridor, dx, dy, 2);
            if (parent.Kind == RoomKind.Sand) corridor = Extend(corridor, -dx, -dy, 2);
            if (used != null) parent.FreeDoors.Remove(used);
            layout.Corridors.Add(corridor);
            layout.CorridorVertical.Add(vertical);
            layout.Rooms.Add(room);
            return room;
        }

        private static Rect Extend(Rect rect, int dx, int dy, int by)
        {
            if (dx != 0) return new Rect(dx < 0 ? rect.X - by : rect.X, rect.Y, rect.W + by, rect.H);
            return new Rect(rect.X, dy < 0 ? rect.Y - by : rect.Y, rect.W, rect.H + by);
        }

        private static JmMap Paint(Layout layout, Random random)
        {
            var ground = new string[Width, Height];
            var objects = new string[Width, Height];

            for (int i = 0; i < layout.Corridors.Count; i++)
                PaintCorridor(ground, layout.Corridors[i], layout.CorridorVertical[i]);
            foreach (Room room in layout.Rooms)
                PaintRoom(ground, objects, room, random);

            PaintSurroundings(ground, objects, random);
            AddBeachDressing(ground, objects, layout, random);
            AddFlotsam(ground, objects, random);

            var map = new JmMap(Width, Height);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int index = map.Index(x, y);
                    map.Ground[index] = ground[x, y];
                    map.Object[index] = objects[x, y];
                }

            Rect spawn = layout.Spawn.Area;
            int middle = SpawnRadius;
            PaintEntity(map, spawn.X + middle + 4, spawn.Y + middle + 4, "Portal to Nexus", "Spawn");
            AddEnemies(map, layout, random);
            return map;
        }

        private static void PaintCorridor(string[,] ground, Rect corridor, bool vertical)
        {
            for (int y = corridor.Y; y < corridor.Y + corridor.H; y++)
                for (int x = corridor.X; x < corridor.X + corridor.W; x++)
                {
                    if (vertical) ground[x, y] = x == corridor.X ? "PC Vertical Wood Edge L" : "PC Vertical Wood Edge R";
                    else ground[x, y] = y == corridor.Y ? "PC Horizontal Wood Edge L" : "PC Horizontal Wood Edge R";
                }
        }

        private static void PaintRoom(string[,] ground, string[,] objects, Room room, Random random)
        {
            Rect area = room.Area;
            if (room.Prefab != null)
            {
                for (int y = 0; y < area.H; y++)
                    for (int x = 0; x < area.W; x++)
                    {
                        string[] parts = room.Prefab.Cell(x, y).Split('|');
                        if (parts[0].Length > 0) ground[area.X + x, area.Y + y] = parts[0];
                        if (parts[1].Length > 0) objects[area.X + x, area.Y + y] = parts[1];
                    }
                return;
            }

            if (room.Kind == RoomKind.Sand)
            {
                int radius = area.W / 2;
                for (int y = -radius; y <= radius; y++)
                    for (int x = -radius; x <= radius; x++)
                        if (x * x + y * y <= radius * radius + radius / 2)
                            ground[area.X + radius + x, area.Y + radius + y] = random.Next(100) < 4 ? "PC Sand Alt" : "PC Sand";
                return;
            }

            for (int y = 0; y < area.H; y++)
                for (int x = 0; x < area.W; x++)
                {
                    int gx = area.X + x, gy = area.Y + y;
                    if (room.Kind == RoomKind.WoodHorizontal)
                        ground[gx, gy] = y == 0 ? "PC Horizontal Wood Edge L" : y == area.H - 1 ? "PC Horizontal Wood Edge R" : Plank("Horizontal", 23, random);
                    else
                        ground[gx, gy] = x == 0 ? "PC Vertical Wood Edge L" : x == area.W - 1 ? "PC Vertical Wood Edge R" : Plank("Vertical", 38, random);
                }
        }

        private static string Plank(string direction, int crackedPercent, Random random)
        {
            int roll = random.Next(1000);
            if (roll < 4) return direction == "Horizontal" ? "PC Horizontal Wood Blood " + random.Next(2, 4) : "PC Vertical Wood Blood 1";
            if (roll < crackedPercent * 10) return "PC " + direction + " Wood Cracked " + random.Next(1, 5);
            return "PC " + direction + " Wood";
        }

        private static void PaintSurroundings(string[,] ground, string[,] objects, Random random)
        {
            int[,] distance = DistanceFromDeck(ground);
            const int Block = 5;
            var shore = new int[Width / Block + 1, Height / Block + 1];
            for (int y = 0; y < shore.GetLength(1); y++)
                for (int x = 0; x < shore.GetLength(0); x++)
                    shore[x, y] = random.Next(4) == 0 ? 3 : 4;

            var open = new bool[Width, Height];
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    open[x, y] = ground[x, y] != null || distance[x, y] <= shore[x / Block, y / Block];
            SmoothShore(open, ground);

            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    if (ground[x, y] != null) continue;
                    if (open[x, y])
                        ground[x, y] = Touches(open, x, y, false) || random.Next(100) < 3 ? "PC Dark Water" : "PC Water";
                    else if (Touches(open, x, y, true))
                    {
                        ground[x, y] = "Composite";
                        if (objects[x, y] == null) objects[x, y] = "PC Cave Wall";
                    }
                }

            int[] px = { 1, -1, 0, 0 };
            int[] py = { 0, 0, 1, -1 };
            for (int y = 1; y < Height - 1; y++)
                for (int x = 1; x < Width - 1; x++)
                {
                    if (ground[x, y] != "PC Water" || random.Next(100) >= 8) continue;
                    ground[x, y] = "PC Bright Water";
                    int side = random.Next(4);
                    if (ground[x + px[side], y + py[side]] == "PC Water") ground[x + px[side], y + py[side]] = "PC Bright Water";
                }
        }

        private static void SmoothShore(bool[,] open, string[,] ground)
        {
            bool changed = true;
            for (int pass = 0; pass < 8 && changed; pass++)
            {
                changed = false;
                for (int y = 1; y < Height - 1; y++)
                    for (int x = 1; x < Width - 1; x++)
                    {
                        int sides = (open[x - 1, y] ? 1 : 0) + (open[x + 1, y] ? 1 : 0) + (open[x, y - 1] ? 1 : 0) + (open[x, y + 1] ? 1 : 0);
                        bool next = open[x, y] ? sides >= 2 || ground[x, y] != null : sides >= 3;
                        if (next == open[x, y]) continue;
                        open[x, y] = next;
                        changed = true;
                    }
            }

            for (changed = true; changed;)
            {
                changed = false;
                for (int y = 1; y < Height - 1; y++)
                    for (int x = 1; x < Width - 1; x++)
                    {
                        if (open[x, y]) continue;
                        int sides = (open[x - 1, y] ? 1 : 0) + (open[x + 1, y] ? 1 : 0) + (open[x, y - 1] ? 1 : 0) + (open[x, y + 1] ? 1 : 0);
                        if (sides < 3) continue;
                        open[x, y] = true;
                        changed = true;
                    }
            }
        }

        private static bool Touches(bool[,] open, int x, int y, bool wanted)
        {
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx, ny = y + dy;
                    if (nx >= 0 && ny >= 0 && nx < Width && ny < Height && open[nx, ny] == wanted) return true;
                }
            return false;
        }

        private static void AddBeachDressing(string[,] ground, string[,] objects, Layout layout, Random random)
        {
            foreach (Room room in layout.Rooms)
            {
                if (room.Kind != RoomKind.Sand) continue;
                Rect area = room.Area;
                int middle = area.W / 2;
                if (room == layout.Spawn)
                {
                    ground[area.X + middle, area.Y + middle] = "PC X 1";
                    ground[area.X + middle + 1, area.Y + middle] = "PC X 2";
                    ground[area.X + middle, area.Y + middle + 1] = "PC X 3";
                    ground[area.X + middle + 1, area.Y + middle + 1] = "PC X 4";
                }
                PlaceOnSand(ground, objects, area, "PC Large Palm Tree", random.Next(4, 8), random);
                PlaceOnSand(ground, objects, area, "PC SandCastle", random.Next(0, 4), random);
            }
        }

        private static void PlaceOnSand(string[,] ground, string[,] objects, Rect area, string id, int count, Random random)
        {
            for (int attempt = 0; attempt < count * 20 && count > 0; attempt++)
            {
                int x = area.X + random.Next(area.W);
                int y = area.Y + random.Next(area.H);
                int fromMiddleX = x - area.X - area.W / 2, fromMiddleY = y - area.Y - area.H / 2;
                if (ground[x, y] != "PC Sand" || objects[x, y] != null) continue;
                if (fromMiddleX * fromMiddleX + fromMiddleY * fromMiddleY < 25) continue;
                objects[x, y] = id;
                count--;
            }
        }

        private static void AddFlotsam(string[,] ground, string[,] objects, Random random)
        {
            for (int placed = 0, attempt = 0; placed < 50 && attempt < 4000; attempt++)
            {
                int x = random.Next(Width), y = random.Next(Height);
                if (ground[x, y] != "PC Water" || objects[x, y] != null) continue;
                objects[x, y] = random.Next(3) == 0 ? "PC Floating Booze" : "PC Floating Crate";
                placed++;
            }
        }

        private static void AddEnemies(JmMap map, Layout layout, Random random)
        {
            string[] crew = { "Cave Pirate Sailor", "Cave Pirate Veteran", "Cave Pirate Brawler" };
            string[] rare = { "Cave Pirate Cabin Boy", "Cave Pirate Hunchback", "Cave Pirate Moll", "Cave Pirate Monkey", "Cave Pirate Parrot", "Cave Pirate Macaw" };
            string[] officers = { "Pirate Lieutenant", "Pirate Lieutenant", "Pirate Captain", "Pirate Commander", "Pirate Admiral" };
            foreach (Room room in layout.Rooms)
            {
                if (room == layout.Spawn) continue;
                int count = room.Kind == RoomKind.Ship ? 14 : room.Kind == RoomKind.Hut ? 4 : random.Next(3, 6);
                for (int i = 0; i < count; i++)
                    PlaceOnDeck(map, room.Area, random.Next(6) == 0 ? rare[random.Next(rare.Length)] : crew[random.Next(crew.Length)], random);
                int leaders = room.Kind == RoomKind.Ship ? 4 : random.Next(4) == 0 ? 0 : 1;
                for (int i = 0; i < leaders; i++)
                    PlaceOnDeck(map, room.Area, officers[random.Next(officers.Length)], random);
            }

            Rect ship = layout.Ship.Area;
            int bossX = ship.X + layout.Ship.Prefab.BossX, bossY = ship.Y + layout.Ship.Prefab.BossY;
            PaintEntity(map, bossX, bossY, "Dreadstump the Pirate King", null);
            PaintEntity(map, bossX - 3, bossY - 2, "Cave Pirate Sailor", null);
            PaintEntity(map, bossX + 3, bossY - 2, "Cave Pirate Veteran", null);
            PaintEntity(map, bossX - 3, bossY + 2, "Cave Pirate Brawler", null);
            PaintEntity(map, bossX + 3, bossY + 2, "Cave Pirate Cabin Boy", null);
        }

        private static void PlaceOnDeck(JmMap map, Rect area, string id, Random random)
        {
            for (int attempt = 0; attempt < 30; attempt++)
            {
                int index = map.Index(area.X + random.Next(area.W), area.Y + random.Next(area.H));
                string ground = map.Ground[index];
                if (map.Object[index] != null || ground == null || ground.IndexOf("Wood", StringComparison.Ordinal) < 0) continue;
                map.Object[index] = id;
                return;
            }
        }

        private static int[,] DistanceFromDeck(string[,] ground)
        {
            var distance = new int[Width, Height];
            var queue = new Queue<int>();
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    distance[x, y] = int.MaxValue;
                    if (ground[x, y] == null) continue;
                    distance[x, y] = 0;
                    queue.Enqueue(x + y * Width);
                }

            while (queue.Count > 0)
            {
                int cell = queue.Dequeue();
                int cx = cell % Width, cy = cell / Width;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int x = cx + dx, y = cy + dy;
                        if (x < 0 || y < 0 || x >= Width || y >= Height || distance[x, y] <= distance[cx, cy] + 1) continue;
                        distance[x, y] = distance[cx, cy] + 1;
                        queue.Enqueue(x + y * Width);
                    }
            }
            return distance;
        }

        private static void PaintEntity(JmMap map, int x, int y, string objectId, string region)
        {
            int index = map.Index(x, y);
            map.Object[index] = objectId;
            map.Region[index] = region;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
