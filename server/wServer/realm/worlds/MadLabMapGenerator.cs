using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;

namespace wServer.realm.worlds
{
    public static class MadLabMapGenerator
    {
        public const int Width = 512, Height = 512;
        public const int MinRoute = 7, MaxRoute = 9;
        public const int MinSide = 5, MaxSide = 6;
        public const string Floor = "Lab Floor", HallWall = "Lab Wall", CornerWall = "Lab Emergency Wall", UnderWall = "Space";
        public const string Boss = "Dr Terrible", Coil = "Tesla Coil", Breakable = "Lab Destructible Wall", SecretWall = "Blue Torch Wall";
        public const int CreationDX = -1, CreationDY = -22;

        public sealed class Summary
        {
            public int Rooms, Hallways, Coils, Enemies, ClosedRooms, Breakables, RouteRooms;
            public int CoilsInVats;
            public int SpawnX, SpawnY, BossX, BossY, CreationX, CreationY;
            public List<int[]> SecretWalls { get; } = new List<int[]>();
            public List<int[]> RoomSpots { get; } = new List<int[]>();
            public List<int[]> CoilSpots { get; } = new List<int[]>();
            public List<int[]> BreakableSpots { get; } = new List<int[]>();
            public RoomDungeon Layout;
        }

        private static readonly HashSet<string> Corners = new HashSet<string>(MadLabPrefabs.Corners);

        public static bool IsVat(string ground) { return ground != null && ground.StartsWith("Lab ") && ground.Contains(" Vat "); }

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
                List<RoomDungeon.Room> closed;
                List<int[]> sides;
                RoomDungeon layout = BuildLayout(random, out closed, out sides);
                if (layout != null) return Paint(layout, closed, sides, random, out summary);
            }
            throw new InvalidOperationException("The Mad Lab found no layout for seed " + seed + ".");
        }

        private static RoomDungeon.Style NewStyle(List<int[]> sides)
        {
            return new RoomDungeon.Style
            {
                Width = Width,
                Height = Height,
                Lane = 4,
                Rooms = MadLabPrefabs.Rooms,
                HallLengths = MadLabPrefabs.HallLengths,
                FloorGround = g => g != UnderWall,
                PaintLane = (ground, objects, x, y, ring) =>
                {
                    ground[x, y] = Floor;
                    objects[x, y] = null;
                },
                PaintSide = (ground, objects, x, y, ring) =>
                {
                    if (ground[x, y] == null)
                    {
                        ground[x, y] = UnderWall;
                        objects[x, y] = HallWall;
                    }
                    else if (ring && objects[x, y] != null && objects[x, y].EndsWith(" Wall"))
                    {
                        objects[x, y] = CornerWall;
                        sides.Add(new[] { x, y });
                    }
                }
            };
        }

        public static List<RoomDungeon.Door> DoorsOf(RoomDungeon.Room r) { return RoomDungeon.DoorsOf(r, MadLabPrefabs.Doors); }

        private static RoomDungeon.Room AttachPlain(RoomDungeon.Doorways pl, RoomDungeon.Room from, List<RoomPrefab> unused, bool through, Random random)
        {
            for (int tries = 0; tries < 12; tries++)
            {
                if (unused.Count == 0) unused.AddRange(MadLabPrefabs.Rooms);
                var prefab = unused[random.Next(unused.Count)];
                string[] slots;
                if (through && (!MadLabPrefabs.Doors.TryGetValue(prefab.Name, out slots) || slots.Length < 2)) continue;
                var room = pl.Attach(from, prefab, RoomDungeon.Kind.Plain, LengthsBetween(from.Prefab, prefab), random, null, true, true);
                if (room == null) continue;
                unused.Remove(prefab);
                return room;
            }
            return null;
        }

        private static readonly int[] Adjacent = { 1 };

        private static readonly int[] PlainLengths = Array.FindAll(MadLabPrefabs.HallLengths, n => n > 1);
        private static readonly string[] SharedWall = { "Room23", "Room25", "Room27" };

        private static int[] LengthsBetween(RoomPrefab a, RoomPrefab b)
        {
            bool cluster = a.Name == "Room24" && Array.IndexOf(SharedWall, b.Name) >= 0 || b.Name == "Room24" && Array.IndexOf(SharedWall, a.Name) >= 0;
            return cluster ? Adjacent : PlainLengths;
        }

        private static RoomDungeon BuildLayout(Random random, out List<RoomDungeon.Room> closed, out List<int[]> sides)
        {
            sides = new List<int[]>();
            closed = new List<RoomDungeon.Room>();
            var style = NewStyle(sides);
            var layout = new RoomDungeon(style);
            var pl = new RoomDungeon.Doorways(layout, MadLabPrefabs.Doors) { RoomGap = 0, FromGap = null };
            var spawn = layout.NewRoom(MadLabPrefabs.Spawns[random.Next(MadLabPrefabs.Spawns.Length)], RoomDungeon.Kind.Spawn);
            spawn.X = Width / 2 - spawn.W / 2 + random.Next(-40, 41);
            spawn.Y = Height - 120 + random.Next(-20, 21);
            if (!layout.Inside(spawn.X, spawn.Y, spawn.W, spawn.H)) return null;
            layout.Spawn = spawn;
            layout.Rooms.Add(spawn);

            RoomPrefab[] spawnVats = Array.FindAll(MadLabPrefabs.Vats, p => p.Width == 10), bossVats = Array.FindAll(MadLabPrefabs.Vats, p => p.Width == 8);
            RoomDungeon.Room vat = pl.Attach(spawn, spawnVats[random.Next(spawnVats.Length)], RoomDungeon.Kind.Plain, Adjacent, random, "N");
            if (vat == null) return null;

            var unused = new List<RoomPrefab>(MadLabPrefabs.Rooms);
            var route = new List<RoomDungeon.Room>();
            RoomDungeon.Room parent = vat;
            int plain = random.Next(MinRoute, MaxRoute + 1);
            for (int i = 0; i < plain; i++)
            {
                RoomDungeon.Room next = AttachPlain(pl, parent, unused, true, random);
                if (next == null) return null;
                route.Add(next);
                parent = next;
            }
            RoomDungeon.Room bossVat = null, boss = null;
            var bossPiece = MadLabPrefabs.Bosses[random.Next(MadLabPrefabs.Bosses.Length)];
            for (int tries = 0; tries < 12 && boss == null; tries++)
            {
                int boxes = pl.HallBoxes.Count;
                bossVat = pl.Attach(parent, bossVats[random.Next(bossVats.Length)], RoomDungeon.Kind.Plain, PlainLengths, random, "N");
                if (bossVat == null) continue;
                boss = pl.Attach(bossVat, bossPiece, RoomDungeon.Kind.Boss, Adjacent, random, "N");
                if (boss == null)
                {
                    layout.Rooms.Remove(bossVat);
                    layout.Hallways.RemoveAll(h => h.To == bossVat);
                    pl.Used[parent].RemoveAt(pl.Used[parent].Count - 1);
                    pl.HallBoxes.RemoveRange(boxes, pl.HallBoxes.Count - boxes);
                    bossVat = null;
                }
            }
            if (boss == null) return null;
            layout.Boss = boss;

            var fixedRooms = new HashSet<RoomDungeon.Room> { spawn, vat, bossVat, boss };
            int side = random.Next(MinSide, MaxSide + 1);
            for (int tries = 0; tries < 300 && side > 0; tries++)
            {
                RoomDungeon.Room from = layout.Rooms[random.Next(layout.Rooms.Count)];
                if (fixedRooms.Contains(from)) continue;
                if (AttachPlain(pl, from, unused, false, random) != null) side--;
            }
            if (side > 0) return null;

            int shut = random.Next(1, 3);
            var candidates = new List<RoomDungeon.Room>(route);
            while (shut-- > 0 && candidates.Count > 0)
            {
                var r = candidates[random.Next(candidates.Count)];
                candidates.Remove(r);
                closed.Add(r);
            }
            return layout;
        }

        private static JmMap Paint(RoomDungeon layout, List<RoomDungeon.Room> closed, List<int[]> sides, Random random, out Summary summary)
        {
            var ground = new string[Width, Height];
            var objects = new string[Width, Height];
            summary = new Summary { Rooms = layout.Rooms.Count, Hallways = layout.Hallways.Count, ClosedRooms = closed.Count, Layout = layout };
            layout.Paint(ground, objects);
            foreach (int[] s in sides)
            {
                RoomDungeon.Room owner = layout.Rooms.Find(r => s[0] >= r.X && s[0] < r.X + r.W && s[1] >= r.Y && s[1] < r.Y + r.H);
                if (owner != null && !Corners.Contains(owner.Prefab.Name)) objects[s[0], s[1]] = HallWall;
            }
            foreach (RoomDungeon.Room room in closed)
                foreach (RoomDungeon.Hallway h in layout.Hallways)
                {
                    if (h.From != room && h.To != room) continue;
                    bool across = h.DX != 0;
                    int step = room == h.To ? h.DX + h.DY : -(h.DX + h.DY);
                    for (int k = 0; k < layout.S.Lane; k++)
                    {
                        int line = h.Start + k;
                        int lo = across ? room.X : room.Y, hi = lo + (across ? room.W : room.H) - 1;
                        for (int t = step > 0 ? lo + 1 : hi - 1; t >= lo + 1 && t <= hi - 1; t += step)
                        {
                            int x = across ? t : line, y = across ? line : t;
                            if (!room.Floor(x, y)) continue;
                            int rx = across ? t - step : line, ry = across ? line : t - step;
                            objects[rx, ry] = Breakable;
                            summary.BreakableSpots.Add(new[] { rx, ry });
                            break;
                        }
                    }
                }
            summary.Breakables = summary.BreakableSpots.Count;

            var routeSet = new HashSet<RoomDungeon.Room>();
            for (RoomDungeon.Room at = layout.Boss; at != null; )
            {
                routeSet.Add(at);
                RoomDungeon.Hallway back = layout.Hallways.Find(h => h.To == at);
                at = back == null ? null : back.From;
            }
            summary.RouteRooms = routeSet.Count;
            foreach (RoomDungeon.Room room in layout.Rooms)
                summary.RoomSpots.Add(new[] { room.SpotX, room.SpotY });

            var map = new JmMap(Width, Height);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int index = map.Index(x, y);
                    string o = objects[x, y];
                    if (o == SecretWall)
                    {
                        summary.SecretWalls.Add(new[] { x, y });
                        o = null;
                    }
                    map.Ground[index] = ground[x, y];
                    map.Object[index] = o;
                    if (o == null) continue;
                    if (o == Coil) { summary.Coils++; summary.CoilSpots.Add(new[] { x, y }); if (IsVat(ground[x, y])) summary.CoilsInVats++; }
                    else if (o == "Mini Bot" || o == "Rampage Cyborg" || o == "Escaped Experiment" || o == "Enforcer Bot 3000" || o == "Crusher Abomination")
                        summary.Enemies++;
                }
            RoomDungeon.Room s0 = layout.Spawn;
            summary.SpawnX = s0.SpotX;
            summary.SpawnY = s0.SpotY;
            int spawn = map.Index(s0.SpotX, s0.SpotY);
            map.Object[spawn] = "Portal of Cowardice";
            map.Region[spawn] = "Spawn";
            summary.BossX = layout.Boss.SpotX;
            summary.BossY = layout.Boss.SpotY;
            summary.CreationX = summary.BossX + CreationDX;
            summary.CreationY = summary.BossY + CreationDY;
            return map;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
