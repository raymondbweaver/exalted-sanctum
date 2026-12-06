using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;

namespace wServer.realm.worlds
{
    public static class UndeadLairMapGenerator
    {
        public const int Width = 256, Height = 256;
        public const int Route = 8;
        public const int MinRooms = 23, MaxRooms = 31;
        public const string Inside = "UDL Inside Hallway Tile", Outside = "UDL Outside Hallway Tile";
        public const string HallWall = "UDL Hallway Wall", CornerWall = "UDL Hallway Corner Wall", UnderWall = "Space";
        public const string Boss = "Septavius the Ghost God", Star = "Lair Spectral Skeleton";

        public sealed class Summary
        {
            public int Rooms, Hallways, Enemies, Traps, Skeletons, Ghosts;
            public int StarRooms, StarDeadEnds, StarsOnRoute;
            public int SpawnX, SpawnY, BossX, BossY;
            public readonly List<int[]> RoomSpots = new List<int[]>();
        }

        private static readonly HashSet<RoomPrefab> Stars = new HashSet<RoomPrefab>(
            Array.FindAll(UndeadLairPrefabs.Rooms, p => Array.Exists(p.Cells, c => c.EndsWith("|" + Star))));

        public static bool IsStar(RoomPrefab prefab)
        {
            return Stars.Contains(prefab);
        }

        private static readonly RoomDungeon.Style Style = new RoomDungeon.Style
        {
            Width = Width,
            Height = Height,
            Rooms = UndeadLairPrefabs.Rooms,
            HallLengths = UndeadLairPrefabs.HallLengths,
            IsStar = IsStar,
            FloorGround = g => g != UnderWall,
            FlatMouths = true,
            PaintLane = (ground, objects, x, y, ring) =>
            {
                ground[x, y] = ring ? Outside : Inside;
                objects[x, y] = null;
            },
            PaintSide = (ground, objects, x, y, ring) =>
            {
                if (ground[x, y] == null)
                {
                    ground[x, y] = UnderWall;
                    objects[x, y] = HallWall;
                }
                else if (ring && objects[x, y] != null && objects[x, y].EndsWith(" Wall")) objects[x, y] = CornerWall;
            },
            StarChance = 11 / 111.0
        };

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
                RoomDungeon layout = BuildLayout(random);
                if (layout != null) return Paint(layout, out summary);
            }
            throw new InvalidOperationException("The Undead Lair found no layout for seed " + seed + ".");
        }

        private static readonly int[][] Ways = { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } };

        private static RoomDungeon BuildLayout(Random random)
        {
            var layout = new RoomDungeon(Style);
            var spawns = UndeadLairPrefabs.Spawns;
            var spawn = layout.NewRoom(spawns[random.Next(spawns.Length)], RoomDungeon.Kind.Spawn);
            spawn.X = Width / 2 - spawn.W / 2 + random.Next(-60, 61);
            spawn.Y = Height / 2 - spawn.H / 2 + random.Next(-60, 61);
            if (!layout.Inside(spawn.X, spawn.Y, spawn.W, spawn.H)) return null;
            layout.Spawn = spawn;
            layout.Rooms.Add(spawn);

            var unused = new List<RoomPrefab>(UndeadLairPrefabs.Rooms);
            RoomDungeon.Room parent = spawn;
            for (int i = 0; i < Route; i++)
            {
                RoomDungeon.Room next = layout.AttachPlain(parent, unused, random, false);
                if (next == null) return null;
                parent = next;
            }
            var bosses = UndeadLairPrefabs.Bosses;
            var piece = bosses[random.Next(bosses.Length)];
            RoomDungeon.Room boss = null;
            for (int tries = 0; tries < 12 && boss == null; tries++)
            {
                int[] way = Ways[random.Next(Ways.Length)];
                boss = layout.Attach(parent, piece, RoomDungeon.Kind.Boss, way[0], way[1], false, false, -1, random);
            }
            if (boss == null) return null;
            layout.Boss = boss;

            int side = random.Next(MinRooms, MaxRooms + 1) - 2 - Route;
            for (int tries = 0; tries < 300 && side > 0; tries++)
            {
                RoomDungeon.Room from = layout.Rooms[random.Next(layout.Rooms.Count)];
                if (from.Kind == RoomDungeon.Kind.Star) continue;
                if (layout.AttachPlain(from, unused, random, true) != null) side--;
            }
            return side > 0 ? null : layout;
        }

        private static JmMap Paint(RoomDungeon layout, out Summary summary)
        {
            var ground = new string[Width, Height];
            var objects = new string[Width, Height];
            summary = new Summary { Rooms = layout.Rooms.Count, Hallways = layout.Hallways.Count };
            layout.Paint(ground, objects);
            var route = new HashSet<RoomDungeon.Room>();
            for (RoomDungeon.Room at = layout.Boss; at != null; )
            {
                route.Add(at);
                RoomDungeon.Hallway back = layout.Hallways.Find(h => h.To == at);
                at = back == null ? null : back.From;
            }
            foreach (RoomDungeon.Room room in layout.Rooms)
            {
                summary.RoomSpots.Add(new[] { room.SpotX, room.SpotY });
                if (room.Kind != RoomDungeon.Kind.Star) continue;
                summary.StarRooms++;
                if (layout.HallwaysOf(room) == 1) summary.StarDeadEnds++;
                if (route.Contains(room)) summary.StarsOnRoute++;
            }

            var map = new JmMap(Width, Height);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int index = map.Index(x, y);
                    map.Ground[index] = ground[x, y];
                    map.Object[index] = objects[x, y];
                    string o = objects[x, y];
                    if (o == null) continue;
                    if (o.EndsWith(" Trap")) summary.Traps++;
                    else if (o == Star) { summary.Skeletons++; summary.Enemies++; }
                    else if (o.StartsWith("Lair Ghost ")) { summary.Ghosts++; summary.Enemies++; }
                    else if (o.StartsWith("Lair ")) summary.Enemies++;
                }
            RoomDungeon.Room s = layout.Spawn;
            summary.SpawnX = s.SpotX;
            summary.SpawnY = s.SpotY;
            int spawn = map.Index(s.SpotX, s.SpotY);
            map.Object[spawn] = "Portal of Cowardice";
            map.Region[spawn] = "Spawn";
            summary.BossX = layout.Boss.SpotX;
            summary.BossY = layout.Boss.SpotY;
            return map;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
