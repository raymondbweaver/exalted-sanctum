using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;

namespace wServer.realm.worlds
{
    public static class OceanTrenchMapGenerator
    {
        public const int Width = 256, Height = 256;
        public const int Route = 7;
        public const int MinSide = 5, MaxSide = 6;
        public const string HallGround = "OT Sanddark", HallWall = "OT Wall", UnderWall = "Space";
        public const string Boss = "OT Thessal the Mermaid Goddess", Barrier = "OT Coral Barrier", Vent = "OT Ocean Vent";
        public const double BarrierChance = 77 / 912.0, CoralChance = 63 / 912.0;
        private static readonly string[] HallCoral = { "OT Small Coral Pink", "OT Small Coral Yellow", "OT Small Coral Blue", "OT Small Coral Green" };
        private const int Lane = 4;

        public sealed class Summary
        {
            public int Rooms, Hallways, Barriers, Enemies, Vents, RouteRooms, SideRooms;
            public int SpawnX, SpawnY, BossX, BossY;
            public int DryX = -1, DryY = -1;
            public readonly List<int[]> RoomSpots = new List<int[]>();
            public readonly List<string> Pieces = new List<string>();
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
                int side;
                RoomDungeon layout = BuildLayout(random, out side);
                if (layout != null) return Paint(layout, side, random, out summary);
            }
            throw new InvalidOperationException("The Ocean Trench found no layout for seed " + seed + ".");
        }

        private static RoomDungeon.Style NewStyle()
        {
            return new RoomDungeon.Style
            {
                Width = Width,
                Height = Height,
                Lane = Lane,
                Rooms = OceanTrenchPrefabs.Rooms,
                HallLengths = OceanTrenchPrefabs.HallLengths,
                FloorGround = g => g != UnderWall,
                PaintLane = (ground, objects, x, y, ring) =>
                {
                    ground[x, y] = HallGround;
                    objects[x, y] = null;
                },
                PaintSide = (ground, objects, x, y, ring) =>
                {
                    if (ground[x, y] != null) return;
                    ground[x, y] = UnderWall;
                    objects[x, y] = HallWall;
                }
            };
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
            if (!OceanTrenchPrefabs.Doors.TryGetValue(r.Prefab.Name, out slots)) return list;
            foreach (string slot in slots)
            {
                char side = slot[0];
                int o = int.Parse(slot.Substring(1));
                list.Add(new Door { Side = side, Lane = (side == 'N' || side == 'S' ? r.X : r.Y) + o });
            }
            return list;
        }

        private sealed class Placing
        {
            public RoomDungeon Layout;
            public readonly Dictionary<RoomDungeon.Room, List<Door>> Used = new Dictionary<RoomDungeon.Room, List<Door>>();
            public readonly List<int[]> HallBoxes = new List<int[]>();
            public readonly HashSet<int> Templates = new HashSet<int>();

            public List<Door> Free(RoomDungeon.Room r)
            {
                List<Door> used;
                Used.TryGetValue(r, out used);
                return DoorsOf(r).FindAll(d => used == null || !used.Exists(u => u.Side == d.Side && Math.Abs(u.Lane - d.Lane) < Lane + 2));
            }

            public void Use(RoomDungeon.Room r, Door d)
            {
                if (!Used.ContainsKey(r)) Used[r] = new List<Door>();
                Used[r].Add(d);
            }

            public int Degree(RoomDungeon.Room r)
            {
                List<Door> used;
                return Used.TryGetValue(r, out used) ? used.Count : 0;
            }
        }

        private static RoomDungeon.Room Attach(Placing pl, RoomDungeon.Room from, RoomPrefab prefab, RoomDungeon.Kind kind, Random random)
        {
            var layout = pl.Layout;
            var doors = pl.Free(from);
            for (int tries = 0; tries < 16 && doors.Count > 0; tries++)
            {
                Door fd = doors[random.Next(doors.Count)];
                var room = layout.NewRoom(prefab, kind);
                room.X = room.Y = 0;
                var mine = DoorsOf(room).FindAll(d => d.Side == Opposite(fd.Side));
                if (mine.Count == 0) continue;
                Door td = mine[random.Next(mine.Count)];
                int[] lengths = OceanTrenchPrefabs.HallLengths;
                int gap = lengths[random.Next(lengths.Length)] - 2;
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
                    if (other != from && other.Overlaps(room.X, room.Y, room.W, room.H, 1)) { clash = true; break; }
                if (clash || from.Overlaps(room.X, room.Y, room.W, room.H, 0)) continue;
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
                    if (hw > 0 && hh > 0 && other != from && other.Overlaps(hx, hy, hw, hh, 0)) { clash = true; break; }
                foreach (var b in pl.HallBoxes)
                {
                    if (hw > 0 && hh > 0 && b[0] - 1 < hx + hw && hx < b[0] + b[2] + 1 && b[1] - 1 < hy + hh && hy < b[1] + b[3] + 1) { clash = true; break; }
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
                if (hw > 0 && hh > 0) pl.HallBoxes.Add(new[] { hx, hy, hw, hh });
                pl.Use(from, fd);
                pl.Use(room, placed);
                return room;
            }
            return null;
        }

        private static int TemplateOf(RoomPrefab p)
        {
            int t;
            return OceanTrenchPrefabs.Template.TryGetValue(p.Name, out t) ? t : -1;
        }

        private static RoomDungeon.Room AttachPlain(Placing pl, RoomDungeon.Room from, bool through, Random random)
        {
            if (pl.Degree(from) >= 3) return null;
            var fresh = Array.FindAll(OceanTrenchPrefabs.Rooms, p => !pl.Templates.Contains(TemplateOf(p)));
            for (int tries = 0; tries < 16; tries++)
            {
                var pool = fresh.Length > 0 && tries < 12 ? fresh : OceanTrenchPrefabs.Rooms;
                var prefab = pool[random.Next(pool.Length)];
                string[] slots;
                if (through && (!OceanTrenchPrefabs.Doors.TryGetValue(prefab.Name, out slots) || slots.Length < 2)) continue;
                var room = Attach(pl, from, prefab, RoomDungeon.Kind.Plain, random);
                if (room == null) continue;
                pl.Templates.Add(TemplateOf(prefab));
                return room;
            }
            return null;
        }

        private static RoomDungeon BuildLayout(Random random, out int sideCount)
        {
            sideCount = 0;
            var layout = new RoomDungeon(NewStyle());
            var pl = new Placing { Layout = layout };
            var spawn = layout.NewRoom(OceanTrenchPrefabs.Spawns[random.Next(OceanTrenchPrefabs.Spawns.Length)], RoomDungeon.Kind.Spawn);
            spawn.X = Width / 2 - spawn.W / 2 + random.Next(-50, 51);
            spawn.Y = Height / 2 - spawn.H / 2 + random.Next(-50, 51);
            if (!layout.Inside(spawn.X, spawn.Y, spawn.W, spawn.H)) return null;
            layout.Spawn = spawn;
            layout.Rooms.Add(spawn);
            pl.Templates.Add(TemplateOf(spawn.Prefab));

            var route = new List<RoomDungeon.Room> { spawn };
            RoomDungeon.Room parent = spawn;
            for (int i = 0; i < Route; i++)
            {
                RoomDungeon.Room next = AttachPlain(pl, parent, true, random);
                if (next == null) return null;
                route.Add(next);
                parent = next;
            }
            var bossPiece = OceanTrenchPrefabs.Bosses[random.Next(OceanTrenchPrefabs.Bosses.Length)];
            RoomDungeon.Room boss = Attach(pl, parent, bossPiece, RoomDungeon.Kind.Boss, random);
            if (boss == null) return null;
            layout.Boss = boss;

            int side = random.Next(MinSide, MaxSide + 1);
            sideCount = side;
            int first = 1 + random.Next(side - 1);
            foreach (int length in new[] { first, side - first })
            {
                RoomDungeon.Room tip = null;
                for (int tries = 0; tries < 40 && tip == null; tries++)
                {
                    var root = route[random.Next(route.Count)];
                    tip = AttachPlain(pl, root, false, random);
                }
                if (tip == null) return null;
                for (int k = 1; k < length; k++)
                {
                    RoomDungeon.Room next = AttachPlain(pl, tip, true, random);
                    if (next == null)
                    {
                        RoomDungeon.Room other = null;
                        for (int tries = 0; tries < 40 && other == null; tries++)
                            other = AttachPlain(pl, route[random.Next(route.Count)], false, random);
                        if (other == null) return null;
                        next = other;
                    }
                    tip = next;
                }
            }
            return layout;
        }

        private static JmMap Paint(RoomDungeon layout, int side, Random random, out Summary summary)
        {
            var ground = new string[Width, Height];
            var objects = new string[Width, Height];
            summary = new Summary { Rooms = layout.Rooms.Count, Hallways = layout.Hallways.Count, Layout = layout, SideRooms = side };
            layout.Paint(ground, objects);
            RoomDungeon.Room bossRoom = layout.Boss;
            for (int x = bossRoom.X; x < bossRoom.X + bossRoom.W; x++)
                for (int y = bossRoom.Y; y < bossRoom.Y + bossRoom.H; y++)
                    if (objects[x, y] == "OT Deep Sea Beast") objects[x, y] = null;

            foreach (RoomDungeon.Hallway h in layout.Hallways)
            {
                bool across = h.DX != 0;
                for (int x = 0; x < Width; x++)
                    for (int y = 0; y < Height; y++)
                    {
                        if (ground[x, y] != HallGround || objects[x, y] != null) continue;
                        int line = across ? y : x;
                        if (line < h.Start || line >= h.Start + Lane) continue;
                        bool mouth = Inside(h.From, x, y) && !h.From.Floor(x, y) || Inside(h.To, x, y) && !h.To.Floor(x, y);
                        if (!mouth && (InRoom(layout, x, y) || !Between(h, x, y))) continue;
                        double roll = random.NextDouble();
                        if (roll < BarrierChance) objects[x, y] = Barrier;
                        else if (roll < BarrierChance + CoralChance) objects[x, y] = HallCoral[random.Next(HallCoral.Length)];
                    }
            }

            RoomDungeon.Hallway first = layout.Hallways.Find(h => h.From == layout.Spawn || h.To == layout.Spawn);
            if (first != null)
            {
                RoomDungeon.Room a = first.From, b = first.To;
                int mid;
                if (first.DX != 0) { mid = (Math.Min(a.X + a.W, b.X + b.W) + Math.Max(a.X, b.X)) / 2; summary.DryX = mid; summary.DryY = first.Start + 1; }
                else { mid = (Math.Min(a.Y + a.H, b.Y + b.H) + Math.Max(a.Y, b.Y)) / 2; summary.DryX = first.Start + 1; summary.DryY = mid; }
                if (objects[summary.DryX, summary.DryY] == Barrier) objects[summary.DryX, summary.DryY] = null;
            }

            var routeSet = new HashSet<RoomDungeon.Room>();
            for (RoomDungeon.Room at = layout.Boss; at != null; )
            {
                routeSet.Add(at);
                RoomDungeon.Hallway back = layout.Hallways.Find(h => h.To == at);
                at = back == null ? null : back.From;
            }
            summary.RouteRooms = routeSet.Count;
            foreach (RoomDungeon.Room room in layout.Rooms)
            {
                summary.RoomSpots.Add(new[] { room.SpotX, room.SpotY });
                summary.Pieces.Add(room.Prefab.Name);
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
                    if (o == Barrier) summary.Barriers++;
                    else if (o == Vent) summary.Vents++;
                    else if (IsEnemy(o)) summary.Enemies++;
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

        private static bool Inside(RoomDungeon.Room r, int x, int y)
        {
            return x >= r.X && x < r.X + r.W && y >= r.Y && y < r.Y + r.H;
        }

        private static bool InRoom(RoomDungeon layout, int x, int y)
        {
            foreach (var r in layout.Rooms)
                if (x >= r.X && x < r.X + r.W && y >= r.Y && y < r.Y + r.H) return true;
            return false;
        }

        private static bool Between(RoomDungeon.Hallway h, int x, int y)
        {
            RoomDungeon.Room a = h.From, b = h.To;
            if (h.DX != 0)
            {
                int lo = Math.Min(a.X + a.W, b.X + b.W), hi = Math.Max(a.X, b.X);
                return x >= lo && x < hi;
            }
            int top = Math.Min(a.Y + a.H, b.Y + b.H), bottom = Math.Max(a.Y, b.Y);
            return y >= top && y < bottom;
        }

        public static bool IsEnemy(string o)
        {
            return o.StartsWith("OT ") && (o.Contains("Fishman") || o.Contains("Fishmancer") || o.Contains("Sea Horse") || o.Contains("Sea Mare")
                || o.Contains("Cnidarian") || o.Contains("Turret") || o.Contains("Slurp Home") || o.Contains("Squid") || o.Contains("Ink Bubble")
                || o.Contains("Marlin") || o.Contains("Hermit") || o.Contains("Deep Sea Beast") || o.Contains("Gigantic Clam"));
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
