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
            public List<int[]> Buttons { get; } = new List<int[]>();
        }

        private const int BossSouthLane = 5, BossNorthLane = 11, TreasureLane = 27;

        private static readonly RoomDungeon.Style Style = new RoomDungeon.Style
        {
            Width = Width,
            Height = Height,
            Margin = Margin,
            Lane = Lane,
            Rooms = SnakePitPrefabs.Rooms,
            GapOnce = random => random.Next(3, 5),
            Slide = 4,
            Spacing = 1,
            FloorGround = g => g != UnderWall,
            IsWall = o => Walls.Contains(o) || o == Breakable,
            Mirrored = (cell, mirrorX, mirrorY) =>
                mirrorX && cell.EndsWith("|Snakepit Dart Thrower") ? cell + " 2"
                : mirrorX && cell.EndsWith("|Snakepit Dart Thrower 2") ? cell.Substring(0, cell.Length - 2) : cell,
            PaintLane = (ground, objects, x, y, ring) =>
            {
                ground[x, y] = Hall;
                objects[x, y] = Breakable;
            },
            PaintSide = (ground, objects, x, y, ring) =>
            {
                if (ground[x, y] == null)
                {
                    ground[x, y] = UnderWall;
                    objects[x, y] = PathWall;
                }
                else if (objects[x, y] != null && Walls.Contains(objects[x, y]) && objects[x, y] != PathWall)
                    objects[x, y] = EndWall;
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
            throw new InvalidOperationException("The Snake Pit found no layout for seed " + seed + ".");
        }

        private static RoomDungeon BuildLayout(Random random)
        {
            var layout = new RoomDungeon(Style);
            var spawn = layout.NewRoom(SnakePitPrefabs.Spawn, RoomDungeon.Kind.Spawn);
            spawn.X = Width / 2 - spawn.W / 2 + random.Next(-30, 31);
            spawn.Y = Height / 2 - spawn.H / 2 + random.Next(-30, 31);
            if (!layout.Inside(spawn.X, spawn.Y, spawn.W, spawn.H)) return null;
            layout.Spawn = spawn;
            layout.Rooms.Add(spawn);

            var unused = new List<RoomPrefab>(SnakePitPrefabs.Rooms);
            RoomDungeon.Room parent = spawn;
            for (int i = 0; i < Route; i++)
            {
                RoomDungeon.Room next = layout.AttachPlain(parent, unused, random, false);
                if (next == null) return null;
                parent = next;
            }
            RoomDungeon.Room boss = null;
            foreach (int dy in random.Next(2) == 0 ? new[] { 1, -1 } : new[] { -1, 1 })
            {
                boss = layout.Attach(parent, SnakePitPrefabs.Boss, RoomDungeon.Kind.Boss, 0, dy, false, false, dy > 0 ? BossNorthLane : BossSouthLane, random);
                if (boss != null) break;
            }
            if (boss == null) return null;
            layout.Boss = boss;

            int side = random.Next(2, 6);
            for (int tries = 0; tries < 40 && side > 0; tries++)
            {
                RoomDungeon.Room from = layout.Rooms[random.Next(layout.Rooms.Count)];
                if (from.Kind == RoomDungeon.Kind.Boss || from.Kind == RoomDungeon.Kind.Star) continue;
                if (layout.AttachPlain(from, unused, random, false) != null) side--;
            }
            int roll = random.Next(10), treasures = roll < 4 ? 0 : roll < 6 ? 1 : 2;
            for (int tries = 0; tries < 40 && treasures > 0; tries++)
            {
                RoomDungeon.Room from = layout.Rooms[random.Next(layout.Rooms.Count)];
                if (from.Kind == RoomDungeon.Kind.Boss || from.Kind == RoomDungeon.Kind.Star) continue;
                bool east = random.Next(2) == 0;
                if (layout.Attach(from, SnakePitPrefabs.Treasure, RoomDungeon.Kind.Star, east ? 1 : -1, 0, east, false, TreasureLane, random) != null) treasures--;
            }
            return layout;
        }

        private static JmMap Paint(RoomDungeon layout, out Summary summary)
        {
            var ground = new string[Width, Height];
            var objects = new string[Width, Height];
            summary = new Summary { Rooms = layout.Rooms.Count, Hallways = layout.Hallways.Count, Route = Route };
            foreach (RoomDungeon.Room room in layout.Rooms.FindAll(r => r.Kind == RoomDungeon.Kind.Star))
            {
                summary.Treasures++;
                summary.Buttons.Add(new[] { room.SpotX, room.SpotY });
            }
            layout.Paint(ground, objects);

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

        private static readonly HashSet<string> Enemies = new HashSet<string>
        {
            "Pit Snake", "Pit Viper", "Yellow Python", "Brown Python", "Fire Python", "Greater Pit Snake", "Greater Pit Viper", Boss
        };
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
