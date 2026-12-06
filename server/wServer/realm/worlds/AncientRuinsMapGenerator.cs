using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;

namespace wServer.realm.worlds
{
    public static class AncientRuinsMapGenerator
    {
        public const int Width = 256, Height = 256;
        public const int Route = 8;
        public const int Rooms = 18;
        public const double TreasureChance = 0.5;
        public const string HallGround = "Ancient Ruins Tile 2", Wall = "Ancient Ruins Wall", UnderWall = "Composite";
        public const string NoSink = "Ancient Ruins Quicksand No Sink", RockCover = "Ancient Ruins Rock Cover";
        public const string Boss = "Ruins Boss Golem", Lamp = "Ruins Lamp";

        public sealed class Summary
        {
            public int Rooms, Hallways, Enemies, RockCovers, NoSinkTiles, Between;
            public bool Treasure, TreasureDeadEnd, TreasureOnRoute;
            public int SpawnX, SpawnY, BossX, BossY, LampX = -1, LampY = -1;
            public string BossPiece;
            public readonly List<int[]> RoomSpots = new List<int[]>();
            public readonly List<string> Pieces = new List<string>();
        }

        public static JmMap Generate(int seed, out Summary summary, bool? treasure = null)
        {
            bool star = treasure ?? new Random(seed).NextDouble() < TreasureChance;
            for (int attempt = 0; attempt < 400; attempt++)
            {
                var random = new Random(unchecked(seed + attempt * 7919));
                var lanes = new List<int[]>();
                RoomDungeon layout = BuildLayout(random, lanes, star);
                if (layout == null) continue;
                JmMap map = Paint(layout, lanes, random, out summary);
                if (map != null) return map;
            }
            throw new InvalidOperationException("The Ancient Ruins found no layout for seed " + seed + ".");
        }

        private static RoomDungeon.Style NewStyle(List<int[]> lanes)
        {
            return new RoomDungeon.Style
            {
                Width = Width,
                Height = Height,
                Lane = 4,
                Rooms = AncientRuinsPrefabs.Rooms,
                HallLengths = AncientRuinsPrefabs.HallLengths,
                FloorGround = g => g != UnderWall,
                FlatMouths = true,
                PaintLane = (ground, objects, x, y, ring) =>
                {
                    ground[x, y] = HallGround;
                    objects[x, y] = null;
                    lanes.Add(new[] { x, y });
                },
                PaintSide = (ground, objects, x, y, ring) =>
                {
                    if (ground[x, y] != null) return;
                    ground[x, y] = UnderWall;
                    objects[x, y] = Wall;
                }
            };
        }

        private static readonly int[][] Ways = { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } };

        private static RoomDungeon BuildLayout(Random random, List<int[]> lanes, bool star)
        {
            lanes.Clear();
            var layout = new RoomDungeon(NewStyle(lanes));
            var spawns = AncientRuinsPrefabs.Spawns;
            var spawn = layout.NewRoom(spawns[random.Next(spawns.Length)], RoomDungeon.Kind.Spawn);
            spawn.MirrorX = random.Next(2) == 0;
            spawn.MirrorY = random.Next(2) == 0;
            spawn.X = Width / 2 - spawn.W / 2 + random.Next(-70, 71);
            spawn.Y = Height / 2 - spawn.H / 2 + random.Next(-70, 71);
            if (!layout.Inside(spawn.X, spawn.Y, spawn.W, spawn.H)) return null;
            layout.Spawn = spawn;
            layout.Rooms.Add(spawn);

            var unused = new List<RoomPrefab>(AncientRuinsPrefabs.Rooms);
            RoomDungeon.Room parent = spawn;
            for (int i = 0; i < Route; i++)
            {
                RoomDungeon.Room next = layout.AttachPlain(parent, unused, random, false);
                if (next == null) return null;
                parent = next;
            }
            var bosses = AncientRuinsPrefabs.Bosses;
            RoomDungeon.Room boss = layout.AttachAnyWay(parent, bosses[random.Next(bosses.Length)], RoomDungeon.Kind.Boss, random);
            if (boss == null) return null;
            layout.Boss = boss;

            int side = Rooms - 2 - Route;
            if (star)
            {
                RoomDungeon.Room lamp = null;
                for (int tries = 0; tries < 40 && lamp == null; tries++)
                {
                    RoomDungeon.Room from = layout.Rooms[1 + random.Next(Route)];
                    var pieces = AncientRuinsPrefabs.Treasures;
                    lamp = layout.AttachAnyWay(from, pieces[random.Next(pieces.Length)], RoomDungeon.Kind.Star, random);
                }
                if (lamp == null) return null;
                side--;
            }
            for (int tries = 0; tries < 300 && side > 0; tries++)
            {
                RoomDungeon.Room from = layout.Rooms[random.Next(layout.Rooms.Count)];
                if (from.Kind != RoomDungeon.Kind.Plain) continue;
                if (layout.AttachPlain(from, unused, random, false) != null) side--;
            }
            return side > 0 ? null : layout;
        }

        private static JmMap Paint(RoomDungeon layout, List<int[]> lanes, Random random, out Summary summary)
        {
            var ground = new string[Width, Height];
            var objects = new string[Width, Height];
            summary = new Summary { Rooms = layout.Rooms.Count, Hallways = layout.Hallways.Count };
            layout.Paint(ground, objects);
            FloorHallways(layout, lanes, ground, random);
            if (!SealPockets(ground, objects, layout.Spawn.SpotX, layout.Spawn.SpotY)) return null;

            var route = new HashSet<RoomDungeon.Room>();
            for (RoomDungeon.Room at = layout.Boss; at != null; )
            {
                route.Add(at);
                RoomDungeon.Hallway back = layout.Hallways.Find(h => h.To == at);
                at = back == null ? null : back.From;
            }
            summary.Between = route.Count - 2;
            foreach (RoomDungeon.Room room in layout.Rooms)
            {
                summary.RoomSpots.Add(new[] { room.SpotX, room.SpotY });
                summary.Pieces.Add(room.Prefab.Name);
                if (room.Kind != RoomDungeon.Kind.Star) continue;
                summary.Treasure = true;
                summary.TreasureDeadEnd = layout.HallwaysOf(room) == 1;
                summary.TreasureOnRoute = route.Contains(room);
                summary.LampX = room.SpotX;
                summary.LampY = room.SpotY;
            }

            var map = new JmMap(Width, Height);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int index = map.Index(x, y);
                    map.Ground[index] = ground[x, y];
                    string o = objects[x, y];
                    if (ground[x, y] == NoSink) summary.NoSinkTiles++;
                    if (o == null && ground[x, y] == NoSink) { o = RockCover; summary.RockCovers++; }
                    map.Object[index] = o;
                    if (o != null && o.StartsWith("Ruins ")) summary.Enemies++;
                }
            RoomDungeon.Room s = layout.Spawn;
            summary.SpawnX = s.SpotX;
            summary.SpawnY = s.SpotY;
            int spawn = map.Index(s.SpotX, s.SpotY);
            map.Object[spawn] = "Portal of Cowardice";
            map.Region[spawn] = "Spawn";
            summary.BossX = layout.Boss.SpotX;
            summary.BossY = layout.Boss.SpotY;
            summary.BossPiece = layout.Boss.Prefab.Name;
            return map;
        }

        private static void FloorHallways(RoomDungeon layout, List<int[]> lanes, string[,] ground, Random random)
        {
            var strips = AncientRuinsPrefabs.HallStrips;
            foreach (RoomDungeon.Hallway h in layout.Hallways)
            {
                bool across = h.DX != 0;
                int lo = across ? Math.Min(h.From.X, h.To.X) : Math.Min(h.From.Y, h.To.Y);
                int hi = across ? Math.Max(h.From.X + h.From.W, h.To.X + h.To.W) : Math.Max(h.From.Y + h.From.H, h.To.Y + h.To.H);
                var mine = lanes.FindAll(t =>
                {
                    int line = across ? t[1] : t[0], along = across ? t[0] : t[1];
                    return line >= h.Start && line < h.Start + 4 && along >= lo && along < hi;
                });
                if (mine.Count == 0) continue;
                int first = int.MaxValue, last = int.MinValue;
                foreach (int[] t in mine)
                {
                    int along = across ? t[0] : t[1];
                    first = Math.Min(first, along);
                    last = Math.Max(last, along);
                }
                int length = last - first + 1;
                var fit = new List<string[]>(Array.FindAll(strips, s => s[0].Length >= length));
                string[] strip = fit.Count > 0 ? fit[random.Next(fit.Count)] : strips[random.Next(strips.Length)];
                bool flipAlong = random.Next(2) == 0, flipLanes = random.Next(2) == 0;
                int offset = strip[0].Length > length ? random.Next(strip[0].Length - length + 1) : 0;
                foreach (int[] t in mine)
                {
                    int lane = (across ? t[1] : t[0]) - h.Start, along = (across ? t[0] : t[1]) - first;
                    if (flipLanes) lane = 3 - lane;
                    if (flipAlong) along = length - 1 - along;
                    char c = strip[lane][(along + offset) % strip[lane].Length];
                    ground[t[0], t[1]] = AncientRuinsPrefabs.HallGrounds[c - 'A'];
                }
            }
        }

        private static bool SealPockets(string[,] ground, string[,] objects, int sx, int sy)
        {
            var seen = new bool[Width, Height];
            Flood(ground, objects, seen, sx, sy);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    if (seen[x, y] || !Walkable(ground, objects, x, y)) continue;
                    List<int[]> pocket = Flood(ground, objects, seen, x, y);
                    if (pocket.Count > 8) return false;
                    foreach (int[] c in pocket)
                    {
                        ground[c[0], c[1]] = UnderWall;
                        objects[c[0], c[1]] = Wall;
                    }
                }
            return true;
        }

        private static List<int[]> Flood(string[,] ground, string[,] objects, bool[,] seen, int sx, int sy)
        {
            var cells = new List<int[]>();
            var stack = new Stack<int[]>();
            stack.Push(new[] { sx, sy });
            seen[sx, sy] = true;
            while (stack.Count > 0)
            {
                int[] c = stack.Pop();
                cells.Add(c);
                foreach (int[] d in Ways)
                {
                    int x = c[0] + d[0], y = c[1] + d[1];
                    if (x < 0 || y < 0 || x >= Width || y >= Height || seen[x, y] || !Walkable(ground, objects, x, y)) continue;
                    seen[x, y] = true;
                    stack.Push(new[] { x, y });
                }
            }
            return cells;
        }

        private static bool Walkable(string[,] ground, string[,] objects, int x, int y)
        {
            return ground[x, y] != null && ground[x, y] != UnderWall && (objects[x, y] == null || !objects[x, y].EndsWith(" Wall"));
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
