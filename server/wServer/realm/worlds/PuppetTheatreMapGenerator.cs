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
            public readonly List<int[]> TreasureSpots = new List<int[]>();
            public readonly List<int[]> RoomSpots = new List<int[]>();
            public readonly List<int[]> RouteSpots = new List<int[]>();
            public readonly List<int[]> BreakableSpots = new List<int[]>();
            public readonly Dictionary<string, int> Kinds = new Dictionary<string, int>();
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

        private struct Door
        {
            public char Side;
            public int Lane;
        }

        private static char Opposite(char side)
        {
            return side == 'N' ? 'S' : side == 'S' ? 'N' : side == 'W' ? 'E' : 'W';
        }

        private static List<Door> DoorsOf(RoomDungeon.Room r)
        {
            var list = new List<Door>();
            string[] slots;
            if (!PuppetTheatrePrefabs.Doors.TryGetValue(r.Prefab.Name, out slots)) return list;
            foreach (string slot in slots)
            {
                char side = slot[0];
                int o = int.Parse(slot.Substring(1));
                if (side == 'N' || side == 'S')
                {
                    if (r.MirrorX) o = r.W - Lane - o;
                    if (r.MirrorY) side = Opposite(side);
                    list.Add(new Door { Side = side, Lane = r.X + o });
                }
                else
                {
                    if (r.MirrorY) o = r.H - Lane - o;
                    if (r.MirrorX) side = Opposite(side);
                    list.Add(new Door { Side = side, Lane = r.Y + o });
                }
            }
            return list;
        }

        private static int Slots(RoomPrefab p)
        {
            string[] slots;
            return PuppetTheatrePrefabs.Doors.TryGetValue(p.Name, out slots) ? slots.Length : 0;
        }

        private sealed class Placing
        {
            public RoomDungeon Layout;
            public readonly Dictionary<RoomDungeon.Room, List<Door>> Used = new Dictionary<RoomDungeon.Room, List<Door>>();
            public readonly List<int[]> HallBoxes = new List<int[]>();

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
        }

        private static RoomDungeon.Room Attach(Placing pl, RoomDungeon.Room from, RoomPrefab prefab, RoomDungeon.Kind kind, bool mirror,
            Random random, bool mirrorY = true)
        {
            var layout = pl.Layout;
            var doors = pl.Free(from);
            int[] lengths = PuppetTheatrePrefabs.HallLengths;
            for (int tries = 0; tries < 16 && doors.Count > 0; tries++)
            {
                Door fd = doors[random.Next(doors.Count)];
                var room = layout.NewRoom(prefab, kind);
                room.MirrorX = mirror && random.Next(2) == 0;
                room.MirrorY = mirror && mirrorY && random.Next(2) == 0;
                room.X = room.Y = 0;
                var mine = DoorsOf(room).FindAll(d => d.Side == Opposite(fd.Side));
                if (mine.Count == 0) continue;
                Door td = mine[random.Next(mine.Count)];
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

        private static RoomDungeon.Room AttachPlain(Placing pl, RoomDungeon.Room from, List<RoomPrefab> unused, bool through, Random random)
        {
            for (int tries = 0; tries < 12; tries++)
            {
                if (unused.Count == 0) unused.AddRange(PuppetTheatrePrefabs.Rooms);
                var prefab = unused[random.Next(unused.Count)];
                if (through && Slots(prefab) < 2) continue;
                var room = Attach(pl, from, prefab, RoomDungeon.Kind.Plain, true, random);
                if (room == null) continue;
                unused.Remove(prefab);
                return room;
            }
            return null;
        }

        private static RoomDungeon BuildLayout(Random random)
        {
            var layout = new RoomDungeon(NewStyle());
            var pl = new Placing { Layout = layout };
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
                boss = Attach(pl, parent, PuppetTheatrePrefabs.Bosses[random.Next(PuppetTheatrePrefabs.Bosses.Length)], RoomDungeon.Kind.Boss,
                    false, random);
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
                    room = Attach(pl, from, piece, RoomDungeon.Kind.Star, true, random, false);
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
// Last modified by raymond at 12:52 AM EST December 6th, 2026
