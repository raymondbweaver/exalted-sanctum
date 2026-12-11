using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;

namespace wServer.realm.worlds
{
    public static class HeroicUndeadLairMapGenerator
    {
        public const int Width = 256, Height = 256;
        public const int Margin = 3;
        public const int Lane = 5;
        public const int Route = 10;
        public const int MinRooms = 27, MaxRooms = 32;
        public const string Hall = "HUDL Brick Tile", HallWall = "HUDL Normal Wall", UnderWall = "Space";
        public const string Boss = "HUDL Septavius the Ghost God";

        public sealed class Summary
        {
            public int Rooms, Route, Hallways, Enemies, Traps, Skeletons;
            public int StarRooms, StarDeadEnds;
            public int SpawnX, SpawnY, BossX, BossY, VestibuleX, VestibuleY, EntryX, EntryY;
            public readonly List<int[]> Closers = new List<int[]>();
            public readonly List<int[]> Mouth = new List<int[]>();
        }

        private static readonly HashSet<RoomPrefab> Stars = new HashSet<RoomPrefab>(
            Array.FindAll(HeroicUndeadLairPrefabs.Rooms, p => Array.Exists(p.Cells, c => c.EndsWith("|Heroic Lair Spectral Skeleton"))));

        public static bool IsStar(RoomPrefab prefab)
        {
            return Stars.Contains(prefab);
        }

        private static readonly RoomDungeon.Style Style = new RoomDungeon.Style
        {
            Width = Width,
            Height = Height,
            Margin = Margin,
            Lane = Lane,
            Rooms = HeroicUndeadLairPrefabs.Rooms,
            HallLengths = HeroicUndeadLairPrefabs.HallLengths,
            SharedWalls = true,
            IsStar = IsStar,
            FloorGround = g => g != UnderWall && !g.StartsWith("HUDL Nowalk") && !g.StartsWith("O3 ") && !g.StartsWith("SpecPen"),
            PaintLane = (ground, objects, x, y, ring) =>
            {
                ground[x, y] = Hall;
                objects[x, y] = null;
            },
            PaintSide = (ground, objects, x, y, ring) =>
            {
                if (ground[x, y] != null) return;
                ground[x, y] = UnderWall;
                objects[x, y] = HallWall;
            }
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
            throw new InvalidOperationException("The Heroic Undead Lair found no layout for seed " + seed + ".");
        }

        private static RoomDungeon BuildLayout(Random random)
        {
            var layout = new RoomDungeon(Style);
            var spawns = HeroicUndeadLairPrefabs.Spawns;
            var spawn = layout.NewRoom(spawns[random.Next(spawns.Length)], RoomDungeon.Kind.Spawn);
            spawn.X = Width / 2 - spawn.W / 2 + random.Next(-60, 61);
            spawn.Y = Height / 2 - spawn.H / 2 + random.Next(-60, 61);
            if (!layout.Inside(spawn.X, spawn.Y, spawn.W, spawn.H)) return null;
            layout.Spawn = spawn;
            layout.Rooms.Add(spawn);

            var unused = new List<RoomPrefab>(HeroicUndeadLairPrefabs.Rooms);
            RoomDungeon.Room parent = spawn;
            for (int i = 0; i < Route; i++)
            {
                RoomDungeon.Room next = layout.AttachPlain(parent, unused, random, false);
                if (next == null) return null;
                parent = next;
            }
            var bosses = HeroicUndeadLairPrefabs.Bosses;
            var piece = bosses[random.Next(bosses.Length)];
            RoomDungeon.Room boss = layout.Attach(parent, piece, RoomDungeon.Kind.Boss, 0, -1, false, false, piece.DoorX, random);
            if (boss == null) return null;
            layout.Boss = boss;

            int side = random.Next(MinRooms, MaxRooms + 1) - 1 - Route;
            for (int tries = 0; tries < 200 && side > 0; tries++)
            {
                RoomDungeon.Room from = layout.Rooms[random.Next(layout.Rooms.Count)];
                if (from.Kind == RoomDungeon.Kind.Boss || from.Kind == RoomDungeon.Kind.Star) continue;
                if (layout.AttachPlain(from, unused, random, true) != null) side--;
            }
            return side > 0 ? null : layout;
        }

        private static JmMap Paint(RoomDungeon layout, out Summary summary)
        {
            var ground = new string[Width, Height];
            var objects = new string[Width, Height];
            summary = new Summary { Rooms = layout.Rooms.Count - 1, Hallways = layout.Hallways.Count, Route = Route };
            layout.Paint(ground, objects);
            FindDoor(layout.Boss, summary);
            foreach (RoomDungeon.Room room in layout.Rooms)
            {
                if (room.Kind != RoomDungeon.Kind.Star) continue;
                summary.StarRooms++;
                if (layout.HallwaysOf(room) == 1) summary.StarDeadEnds++;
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
                    else if (o == "Heroic Lair Spectral Skeleton") { summary.Skeletons++; summary.Enemies++; }
                    else if (o.StartsWith("Lair ") || o.StartsWith("HUDL ") && !o.EndsWith(" Wall") && !Props.Contains(o)) summary.Enemies++;
                }
            RoomDungeon.Room s = layout.Spawn;
            summary.SpawnX = s.SpotX;
            summary.SpawnY = s.SpotY;
            int spawn = map.Index(s.SpotX, s.SpotY);
            map.Object[spawn] = "Portal of Cowardice";
            map.Region[spawn] = "Spawn";
            RoomDungeon.Room b = layout.Boss;
            summary.BossX = b.SpotX;
            summary.BossY = b.SpotY;
            summary.VestibuleX = b.SpotX;
            summary.VestibuleY = b.SpotY + 26;
            summary.EntryX = b.SpotX;
            summary.EntryY = b.SpotY + 10;
            return map;
        }

        private static void FindDoor(RoomDungeon.Room b, Summary summary)
        {
            for (int dx = -Lane / 2; dx <= Lane / 2; dx++)
            {
                for (int dy = 13; dy <= 15; dy++) summary.Mouth.Add(new[] { b.SpotX + dx, b.SpotY + dy });
                for (int dy = 16; dy <= 25; dy++) summary.Closers.Add(new[] { b.SpotX + dx, b.SpotY + dy });
            }
        }

        private static readonly HashSet<string> Props = new HashSet<string>
        {
            "HUDL Banner", "HUDL Armor Stand", "HUDL Statue", "HUDL Glow Torch", "HUDL Empty Torch", "HUDL Small Armor", "HUDL Pillar",
            "HUDL Living Armor Trigger", "HUDL Treasure"
        };
    }
}
// Last modified by raymond at 11:23 AM EST December 11th, 2026
