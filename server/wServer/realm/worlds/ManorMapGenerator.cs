using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;

namespace wServer.realm.worlds
{
    public static class ManorMapGenerator
    {
        public const int Width = 512, Height = 512, Lane = 4;
        public const string HallFloor = "Gothic Floor Slabs 2", DoorFloor = "Gothic Big Tile", HallWall = "Gothic Bricks",
            DoorPillar = "Gothic Pillar", Shut = "Gothic Bookshelf", Secret = "Gothic Bookshelf Destructible", UnderWall = "Space";
        public const string Boss = "Lord Ruthven", Coffin = "Coffin", CoffinDeux = "Coffin Deux", Nosferatu = "Nosferatu";
        public const int MinRoute = 8, MaxRoute = 9;
        private static readonly int[] BranchDepth = { 3, 2, 4 };

        public sealed class Summary
        {
            public int Rooms, Hallways, RouteRooms, Enemies, Boxes, CoffinDeuxes;
            public int SpawnX, SpawnY, BossX, BossY;
            public char BossEntry;
            public bool Treasure, Fork;
            public int TreasureX, TreasureY;
            public readonly List<int> BranchDepths = new List<int>();
            public readonly List<int[]> SecretWalls = new List<int[]>();
            public readonly List<int[]> RoomSpots = new List<int[]>();
            public readonly List<string> RoomNames = new List<string>();
            public readonly Dictionary<string, int> EnemyCounts = new Dictionary<string, int>();
            public RoomDungeon Layout;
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
                Plan plan = BuildLayout(random);
                if (plan != null) return Paint(plan, random, out summary);
            }
            throw new InvalidOperationException("The Manor found no layout for seed " + seed + ".");
        }

        public struct Door
        {
            public char Side;
            public int Lane;
        }

        private static char Opposite(char side)
        {
            return side == 'N' ? 'S' : side == 'S' ? 'N' : side == 'W' ? 'E' : 'W';
        }

        public static List<Door> DoorsOf(RoomDungeon.Room r)
        {
            var list = new List<Door>();
            string[] slots;
            if (!ManorPrefabs.Doors.TryGetValue(r.Prefab.Name, out slots)) return list;
            foreach (string slot in slots)
            {
                char side = slot[0];
                int o = int.Parse(slot.Substring(1));
                list.Add(new Door { Side = side, Lane = (side == 'N' || side == 'S' ? r.X : r.Y) + o });
            }
            return list;
        }

        private sealed class Plan
        {
            public RoomDungeon Layout;
            public readonly Dictionary<RoomDungeon.Room, List<Door>> Used = new Dictionary<RoomDungeon.Room, List<Door>>();
            public readonly List<int[]> HallBoxes = new List<int[]>();
            public readonly List<RoomDungeon.Room> Route = new List<RoomDungeon.Room>();
            public readonly List<List<RoomDungeon.Room>> Branches = new List<List<RoomDungeon.Room>>();
            public RoomDungeon.Room Treasure, TreasureHost;
            public Door TreasureDoor;
            public bool Fork;

            public List<Door> Free(RoomDungeon.Room r)
            {
                List<Door> used;
                Used.TryGetValue(r, out used);
                return DoorsOf(r).FindAll(d => used == null || !used.Exists(u => u.Side == d.Side && u.Lane == d.Lane));
            }

            public void Use(RoomDungeon.Room r, Door d)
            {
                if (!Used.ContainsKey(r)) Used[r] = new List<Door>();
                Used[r].Add(d);
            }
        }

        private static RoomDungeon.Style NewStyle()
        {
            return new RoomDungeon.Style
            {
                Width = Width,
                Height = Height,
                Lane = Lane,
                Rooms = ManorPrefabs.Rooms,
                HallLengths = ManorPrefabs.HallGaps,
                FloorGround = g => g != UnderWall && g != "Black Water",
                PaintLane = (ground, objects, x, y, ring) =>
                {
                    ground[x, y] = ring ? DoorFloor : HallFloor;
                    objects[x, y] = null;
                },
                PaintSide = (ground, objects, x, y, ring) =>
                {
                    if (ground[x, y] == null)
                    {
                        ground[x, y] = UnderWall;
                        objects[x, y] = HallWall;
                    }
                    else if (ring && IsWall(objects[x, y]))
                        objects[x, y] = DoorPillar;
                }
            };
        }

        public static bool IsWall(string o)
        {
            return o != null && (o.StartsWith("Gothic Arch") || o.StartsWith("Gothic Bricks") || o.StartsWith("Gothic Pillar") ||
                                 o.StartsWith("Gothic Window 1") || o.StartsWith("Gothic Portrait") || o.StartsWith("Gothic Bookshelf") ||
                                 o.StartsWith("Gothic Landscape"));
        }

        private static RoomDungeon.Room Attach(Plan pl, RoomDungeon.Room from, RoomPrefab prefab, RoomDungeon.Kind kind, string sides, Random random)
        {
            var layout = pl.Layout;
            var doors = pl.Free(from).FindAll(d => sides == null || sides.IndexOf(d.Side) >= 0);
            for (int tries = 0; tries < 16 && doors.Count > 0; tries++)
            {
                Door fd = doors[random.Next(doors.Count)];
                var room = layout.NewRoom(prefab, kind);
                room.X = room.Y = 0;
                var mine = DoorsOf(room).FindAll(d => d.Side == Opposite(fd.Side));
                if (mine.Count == 0) continue;
                Door td = mine[random.Next(mine.Count)];
                int gap = ManorPrefabs.HallGaps[random.Next(ManorPrefabs.HallGaps.Length)];
                bool across = fd.Side == 'W' || fd.Side == 'E';
                if (across) room.Y = fd.Lane - td.Lane;
                else room.X = fd.Lane - td.Lane;
                if (fd.Side == 'N') room.Y = from.Y - gap - room.H;
                else if (fd.Side == 'S') room.Y = from.Y + from.H + gap;
                else if (fd.Side == 'W') room.X = from.X - gap - room.W;
                else room.X = from.X + from.W + gap;
                if (!layout.Inside(room.X, room.Y, room.W, room.H)) continue;
                bool clash = false;
                foreach (var other in layout.Rooms)
                    if (other.Overlaps(room.X, room.Y, room.W, room.H, 1)) { clash = true; break; }
                if (clash) continue;
                int hx, hy, hw, hh;
                if (across)
                {
                    hx = fd.Side == 'E' ? from.X + from.W : room.X + room.W;
                    hw = (fd.Side == 'E' ? room.X : from.X) - hx;
                    hy = fd.Lane - 1;
                    hh = Lane + 2;
                }
                else
                {
                    hy = fd.Side == 'S' ? from.Y + from.H : room.Y + room.H;
                    hh = (fd.Side == 'S' ? room.Y : from.Y) - hy;
                    hx = fd.Lane - 1;
                    hw = Lane + 2;
                }
                foreach (var other in layout.Rooms)
                    if (other != from && other.Overlaps(hx, hy, hw, hh, 0)) { clash = true; break; }
                foreach (var b in pl.HallBoxes)
                {
                    if (b[0] - 1 < hx + hw && hx < b[0] + b[2] + 1 && b[1] - 1 < hy + hh && hy < b[1] + b[3] + 1) { clash = true; break; }
                    if (room.Overlaps(b[0], b[1], b[2], b[3], 0)) { clash = true; break; }
                }
                if (clash) continue;
                Door placed = new Door { Side = td.Side, Lane = td.Lane + (across ? room.Y : room.X) };
                layout.Rooms.Add(room);
                layout.Hallways.Add(new RoomDungeon.Hallway
                {
                    From = from, To = room, Start = fd.Lane,
                    DX = fd.Side == 'E' ? 1 : fd.Side == 'W' ? -1 : 0, DY = fd.Side == 'S' ? 1 : fd.Side == 'N' ? -1 : 0
                });
                pl.HallBoxes.Add(new[] { hx, hy, hw, hh });
                pl.Use(from, fd);
                pl.Use(room, placed);
                return room;
            }
            return null;
        }

        private static RoomPrefab Pick(Random random, int doors, RoomPrefab not)
        {
            var some = new List<RoomPrefab>();
            int total = 0;
            foreach (var p in ManorPrefabs.Rooms)
            {
                string[] slots;
                if (p == not || !ManorPrefabs.Doors.TryGetValue(p.Name, out slots) || slots.Length < doors) continue;
                some.Add(p);
                total += ManorPrefabs.Seen[p.Name];
            }
            int roll = random.Next(total);
            foreach (var p in some)
            {
                roll -= ManorPrefabs.Seen[p.Name];
                if (roll < 0) return p;
            }
            return some[some.Count - 1];
        }

        private static RoomDungeon.Room AttachPlain(Plan pl, RoomDungeon.Room from, int doors, string sides, Random random)
        {
            for (int tries = 0; tries < 16; tries++)
            {
                var room = Attach(pl, from, Pick(random, doors, from.Prefab), RoomDungeon.Kind.Plain, sides, random);
                if (room != null) return room;
            }
            return null;
        }

        private static Plan BuildLayout(Random random)
        {
            var layout = new RoomDungeon(NewStyle());
            var pl = new Plan { Layout = layout };
            int spawnRoll = random.Next(ManorPrefabs.Seen["Spawn1"] + ManorPrefabs.Seen["Spawn2"]);
            var spawn = layout.NewRoom(spawnRoll < ManorPrefabs.Seen["Spawn1"] ? ManorPrefabs.Spawn1 : ManorPrefabs.Spawn2, RoomDungeon.Kind.Spawn);
            spawn.X = Width / 2 - spawn.W / 2 + random.Next(-40, 41);
            spawn.Y = Height - 12 - spawn.H;
            if (!layout.Inside(spawn.X, spawn.Y, spawn.W, spawn.H)) return null;
            layout.Spawn = spawn;
            layout.Rooms.Add(spawn);

            int count = random.Next(MinRoute, MaxRoute + 1);
            int[] at = { 2 + random.Next(3), 4 + random.Next(3), count - 1 + random.Next(2) };
            at[2] = Math.Min(at[2], count);
            RoomDungeon.Room parent = spawn;
            for (int i = 1; i <= count; i++)
            {
                int need = 2 + Array.FindAll(at, a => a == i).Length;
                RoomDungeon.Room next = AttachPlain(pl, parent, need, i == 1 ? "N" : "NEW", random);
                if (next == null) return null;
                pl.Route.Add(next);
                parent = next;
            }
            RoomDungeon.Room boss = Attach(pl, parent, ManorPrefabs.Boss1, RoomDungeon.Kind.Boss, "N", random);
            if (boss == null) return null;
            layout.Boss = boss;

            for (int b = 0; b < BranchDepth.Length; b++)
            {
                var chain = new List<RoomDungeon.Room>();
                RoomDungeon.Room from = pl.Route[at[b] - 1];
                for (int d = 0; d < BranchDepth[b]; d++)
                {
                    RoomDungeon.Room next = AttachPlain(pl, from, d == BranchDepth[b] - 1 ? 1 : 2, null, random);
                    if (next == null) return null;
                    chain.Add(next);
                    from = next;
                }
                pl.Branches.Add(chain);
            }
            if (random.Next(3) == 0)
            {
                var hosts = new List<RoomDungeon.Room>();
                foreach (var chain in pl.Branches)
                    for (int i = 0; i < chain.Count - 1; i++) hosts.Add(chain[i]);
                for (int tries = 0; tries < 12 && !pl.Fork; tries++)
                    pl.Fork = AttachPlain(pl, hosts[random.Next(hosts.Count)], 1, null, random) != null;
                if (!pl.Fork) return null;
            }
            if (random.Next(3) == 0)
            {
                var hosts = new List<RoomDungeon.Room>();
                foreach (var chain in pl.Branches) hosts.AddRange(chain);
                for (int tries = 0; tries < 24 && pl.Treasure == null; tries++)
                {
                    var host = hosts[random.Next(hosts.Count)];
                    int before = pl.Used.ContainsKey(host) ? pl.Used[host].Count : 0;
                    var t = Attach(pl, host, ManorPrefabs.Treasure1, RoomDungeon.Kind.Star, "N", random);
                    if (t == null) continue;
                    pl.Treasure = t;
                    pl.TreasureHost = host;
                    pl.TreasureDoor = pl.Used[host][before];
                }
                if (pl.Treasure == null) return null;
            }
            return pl;
        }

        private static JmMap Paint(Plan pl, Random random, out Summary summary)
        {
            var layout = pl.Layout;
            var ground = new string[Width, Height];
            var objects = new string[Width, Height];
            summary = new Summary
            {
                Rooms = layout.Rooms.Count, Hallways = layout.Hallways.Count, Layout = layout, RouteRooms = pl.Route.Count,
                Fork = pl.Fork, Treasure = pl.Treasure != null
            };
            foreach (var chain in pl.Branches) summary.BranchDepths.Add(chain.Count);
            layout.Paint(ground, objects);

            if (pl.Treasure != null)
            {
                RoomDungeon.Room t = pl.Treasure;
                for (int x = t.X; x < t.X + t.W; x++)
                {
                    string[] c = t.Cell(x, t.Y + t.H - 1).Split('|');
                    ground[x, t.Y + t.H - 1] = c[0].Length > 0 ? c[0] : null;
                    objects[x, t.Y + t.H - 1] = c[1].Length > 0 ? c[1] : null;
                }
                RoomDungeon.Room h = pl.TreasureHost;
                for (int k = 0; k < Lane; k++)
                {
                    int x = pl.TreasureDoor.Lane + k, y = h.Y;
                    ground[x, y] = DoorFloor;
                    objects[x, y] = Secret;
                    summary.SecretWalls.Add(new[] { x, y });
                }
                objects[pl.TreasureDoor.Lane - 1, h.Y] = "Gothic Arch";
                objects[pl.TreasureDoor.Lane + Lane, h.Y] = "Gothic Arch";
                summary.TreasureX = t.X + t.W / 2;
                summary.TreasureY = t.Y + t.H / 2;
            }

            foreach (RoomDungeon.Room room in layout.Rooms)
            {
                summary.RoomSpots.Add(new[] { room.SpotX, room.SpotY });
                summary.RoomNames.Add(room.Prefab.Name);
                for (int y = room.Y + 1; y < room.Y + room.H - 2; y++)
                    for (int x = room.X + 1; x < room.X + room.W - 2; x++)
                        if (objects[x, y - 1] == Secret && objects[x - 1, y] == Secret && objects[x, y] == null && objects[x + 1, y - 1] == Secret
                            && objects[x - 1, y + 1] == Secret && room.Kind != RoomDungeon.Kind.Star)
                        {
                            bool deux = random.Next(6) == 0;
                            objects[x, y] = deux ? CoffinDeux : Nosferatu;
                            summary.Boxes++;
                            if (deux) summary.CoffinDeuxes++;
                        }
                string[] sets;
                if (room.Kind == RoomDungeon.Kind.Plain && ManorPrefabs.Enemies.TryGetValue(room.Prefab.Name, out sets) && sets.Length > 0)
                    foreach (string e in sets[random.Next(sets.Length)].Split(';'))
                    {
                        int at = e.IndexOf('@'), comma = e.IndexOf(',', at);
                        string name = e.Substring(0, at);
                        int ex = room.X + int.Parse(e.Substring(at + 1, comma - at - 1)), ey = room.Y + int.Parse(e.Substring(comma + 1));
                        int[] spot = FreeFloor(room, objects, ex, ey);
                        if (spot == null) continue;
                        objects[spot[0], spot[1]] = name;
                    }
            }

            var map = new JmMap(Width, Height);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int index = map.Index(x, y);
                    map.Ground[index] = ground[x, y];
                    map.Object[index] = objects[x, y];
                    string o = objects[x, y];
                    if (o == null || IsWall(o) || o.StartsWith("Gothic ") || o == "Rags" || o == "Abyss Bones") continue;
                    summary.Enemies++;
                    int n;
                    summary.EnemyCounts.TryGetValue(o, out n);
                    summary.EnemyCounts[o] = n + 1;
                }
            RoomDungeon.Room s0 = layout.Spawn;
            summary.SpawnX = s0.SpotX;
            summary.SpawnY = s0.SpotY;
            int spawn = map.Index(s0.SpotX, s0.SpotY);
            map.Object[spawn] = "Portal of Cowardice";
            map.Region[spawn] = "Spawn";
            summary.BossX = layout.Boss.SpotX;
            summary.BossY = layout.Boss.SpotY;
            RoomDungeon.Hallway into = layout.Hallways.Find(hw => hw.To == layout.Boss);
            summary.BossEntry = into.DY < 0 ? 'S' : into.DY > 0 ? 'N' : into.DX > 0 ? 'W' : 'E';
            return map;
        }

        private static int[] FreeFloor(RoomDungeon.Room room, string[,] objects, int x, int y)
        {
            for (int r = 0; r < 4; r++)
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        int px = x + dx, py = y + dy;
                        if (px < room.X || py < room.Y || px >= room.X + room.W || py >= room.Y + room.H) continue;
                        if (room.Floor(px, py) && objects[px, py] == null) return new[] { px, py };
                    }
            return null;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
