using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;

namespace wServer.realm.worlds
{
    public static class PuppetTheatreMapGenerator
    {
        public const int Width = 128, Height = 128, Margin = 1, Lane = 3;
        public const int Route = 7;
        public const int MinSide = 11, MaxSide = 13;
        public const double TreasureChance = 3.0 / 36;
        public const string Floor = "Wood Plank Floor", Wall = "Brown Wall", UnderWall = "Space", Breakable = "Destructible Brown Wall";
        public const string Boss = "The Puppet Master", Treasure = "Oryx Puppet";

        public sealed class Summary
        {
            public int Rooms, Hallways, Treasures, Breakables, Enemies, RouteRooms;
            public int SpawnX, SpawnY, BossX, BossY;
            public List<int[]> TreasureSpots { get; } = new List<int[]>();
            public List<int[]> RoomSpots { get; } = new List<int[]>();
            public List<int[]> RouteSpots { get; } = new List<int[]>();
            public List<int[]> BreakableSpots { get; } = new List<int[]>();
            public Dictionary<string, int> Kinds { get; } = new Dictionary<string, int>();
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
                RoomDungeon layout = BuildLayout(random);
                if (layout != null) return Paint(layout, out summary);
            }
            throw new InvalidOperationException("The Puppet Master's Theatre found no layout for seed " + seed + ".");
        }

        private static RoomDungeon.Style NewStyle()
        {
            return new RoomDungeon.Style
            {
                Width = Width,
                Height = Height,
                Margin = Margin,
                Lane = Lane,
                Rooms = PuppetTheatrePrefabs.Rooms,
                HallLengths = PuppetTheatrePrefabs.HallLengths,
                FloorGround = g => g != UnderWall,
                PaintLane = (ground, objects, x, y, ring) =>
                {
                    ground[x, y] = Floor;
                    objects[x, y] = Breakable;
                },
                PaintSide = (ground, objects, x, y, ring) =>
                {
                    if (ground[x, y] != null) return;
                    ground[x, y] = UnderWall;
                    objects[x, y] = Wall;
                }
            };
        }

        private static int Slots(RoomPrefab p)
        {
            string[] slots;
            return PuppetTheatrePrefabs.Doors.TryGetValue(p.Name, out slots) ? slots.Length : 0;
        }

        private static RoomDungeon.Room AttachPlain(RoomDungeon.Doorways pl, RoomDungeon.Room from, List<RoomPrefab> unused, bool through, Random random)
        {
            for (int tries = 0; tries < 12; tries++)
            {
                if (unused.Count == 0) unused.AddRange(PuppetTheatrePrefabs.Rooms);
                var prefab = unused[random.Next(unused.Count)];
                if (through && Slots(prefab) < 2) continue;
                var room = pl.Attach(from, prefab, RoomDungeon.Kind.Plain, PuppetTheatrePrefabs.HallLengths, random, null, true, true);
                if (room == null) continue;
                unused.Remove(prefab);
                return room;
            }
            return null;
        }

        private static RoomDungeon BuildLayout(Random random)
        {
            var layout = new RoomDungeon(NewStyle());
            var pl = new RoomDungeon.Doorways(layout, PuppetTheatrePrefabs.Doors) { Apart = Lane + 2 };
            var spawn = layout.NewRoom(PuppetTheatrePrefabs.Spawns[random.Next(PuppetTheatrePrefabs.Spawns.Length)], RoomDungeon.Kind.Spawn);
            spawn.MirrorX = random.Next(2) == 0;
            spawn.MirrorY = random.Next(2) == 0;
            spawn.X = Margin + random.Next(Width - 2 * Margin - spawn.W);
            spawn.Y = Margin + random.Next(Height - 2 * Margin - spawn.H);
            layout.Spawn = spawn;
            layout.Rooms.Add(spawn);

            var unused = new List<RoomPrefab>(PuppetTheatrePrefabs.Rooms);
            RoomDungeon.Room parent = spawn;
            for (int i = 0; i < Route; i++)
            {
                RoomDungeon.Room next = AttachPlain(pl, parent, unused, true, random);
                if (next == null) return null;
                parent = next;
            }
            RoomDungeon.Room boss = null;
            for (int tries = 0; tries < 8 && boss == null; tries++)
                boss = pl.Attach(parent, PuppetTheatrePrefabs.Bosses[random.Next(PuppetTheatrePrefabs.Bosses.Length)], RoomDungeon.Kind.Boss,
                    PuppetTheatrePrefabs.HallLengths, random);
            if (boss == null) return null;
            layout.Boss = boss;

            int side = random.Next(MinSide, MaxSide + 1);
            bool? treasure = null;
            for (int tries = 0; tries < 400 && side > 0; tries++)
            {
                if (treasure == null) treasure = random.NextDouble() < TreasureChance;
                RoomDungeon.Room from = layout.Rooms[random.Next(layout.Rooms.Count)];
                RoomDungeon.Room room;
                if (treasure.Value)
                {
                    var piece = PuppetTheatrePrefabs.Treasures[random.Next(PuppetTheatrePrefabs.Treasures.Length)];
                    room = pl.Attach(from, piece, RoomDungeon.Kind.Star, PuppetTheatrePrefabs.HallLengths, random, null, true);
                }
                else room = AttachPlain(pl, from, unused, false, random);
                if (room == null) continue;
                side--;
                treasure = null;
            }
            return side > 0 ? null : layout;
        }

        private static JmMap Paint(RoomDungeon layout, out Summary summary)
        {
            var ground = new string[Width, Height];
            var objects = new string[Width, Height];
            summary = new Summary { Rooms = layout.Rooms.Count, Hallways = layout.Hallways.Count };
            layout.Paint(ground, objects);

            for (RoomDungeon.Room at = layout.Boss; at != null; )
            {
                summary.RouteSpots.Insert(0, new[] { at.SpotX, at.SpotY });
                RoomDungeon.Hallway back = layout.Hallways.Find(h => h.To == at);
                at = back == null ? null : back.From;
            }
            summary.RouteRooms = summary.RouteSpots.Count;
            foreach (RoomDungeon.Room room in layout.Rooms)
            {
                summary.RoomSpots.Add(new[] { room.SpotX, room.SpotY });
                if (room.Kind == RoomDungeon.Kind.Star) summary.Treasures++;
            }

            var map = new JmMap(Width, Height);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int index = map.Index(x, y);
                    string o = objects[x, y];
                    map.Ground[index] = ground[x, y];
                    map.Object[index] = o;
                    if (o == null) continue;
                    if (o == Breakable) { summary.Breakables++; summary.BreakableSpots.Add(new[] { x, y }); }
                    else if (o == Treasure) summary.TreasureSpots.Add(new[] { x, y });
                    else if (o.EndsWith(" Puppet") || o.StartsWith("Puppet "))
                    {
                        summary.Enemies++;
                        int n;
                        summary.Kinds.TryGetValue(o, out n);
                        summary.Kinds[o] = n + 1;
                    }
                }
            RoomDungeon.Room s0 = layout.Spawn;
            summary.SpawnX = s0.SpotX;
            summary.SpawnY = s0.SpotY;
            int spawn = map.Index(s0.SpotX, s0.SpotY);
            map.Object[spawn] = "Portal of Cowardice";
            map.Region[spawn] = "Spawn";
            summary.BossX = layout.Boss.SpotX;
            summary.BossY = layout.Boss.SpotY;
            return map;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
