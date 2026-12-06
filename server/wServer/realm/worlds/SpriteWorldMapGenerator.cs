using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;

namespace wServer.realm.worlds
{
    public static class SpriteWorldMapGenerator
    {
        public const int Width = 128, Height = 128;
        public const int Margin = 2;
        public const int Between = 5;
        public const string Space = "Space";
        public const string Boss = "Limon the Sprite God";
        public static readonly string[] Walkway = { "Sprite Square White TL", "Sprite Square White TR", "Sprite Square White BL", "Sprite Square White BR" };
        public static readonly string[] Elements = { "Limon Element 1", "Limon Element 2", "Limon Element 3", "Limon Element 4" };
        private static readonly string[] ArenaDoors = { "N0", "N15", "W13", "N10", "S19", "W19", "N14", "E16" };

        public sealed class Summary
        {
            public int Rooms, Walkways, Trees, Enemies, Portals;
            public int SpawnX, SpawnY, ArenaX, ArenaY;
            public readonly List<string> Route = new List<string>();
        }

        private enum Kind
        {
            Spawn,
            Plain,
            Boss
        }

        private sealed class Room
        {
            public SpriteWorldPrefabs.Prefab Prefab;
            public SpriteWorldPrefabs.Sighting Sighting;
            public Kind Kind;
            public int X, Y, W, H;
            public Room Parent;
            public readonly List<string> Used = new List<string>();

            public string Name { get { return Prefab == null ? "Arena" : Prefab.Name; } }

            public IEnumerable<string> Doors()
            {
                if (Prefab == null)
                {
                    foreach (string d in ArenaDoors) yield return d;
                    yield break;
                }
                var seen = new HashSet<string>();
                foreach (var s in Prefab.Sightings)
                    foreach (string d in s.Doors)
                        if (seen.Add(d)) yield return d;
            }

            public bool Free(string door)
            {
                foreach (string u in Used)
                    if (u[0] == door[0] && Math.Abs(int.Parse(u.Substring(1)) - int.Parse(door.Substring(1))) < 3) return false;
                return true;
            }

            public bool Overlaps(int x, int y, int w, int h, int gap)
            {
                return X - gap < x + w && x < X + W + gap && Y - gap < y + h && y < Y + H + gap;
            }
        }

        private sealed class Way
        {
            public int X, Y;
        }

        private sealed class Layout
        {
            public readonly List<Room> Rooms = new List<Room>();
            public readonly List<Way> Ways = new List<Way>();
            public Room Spawn, Arena;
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
                Layout layout = BuildLayout(random);
                if (layout != null) return Paint(layout, random, out summary);
            }
            throw new InvalidOperationException("The Sprite World found no layout for seed " + seed + ".");
        }

        private static SpriteWorldPrefabs.Prefab SpawnPrefab
        {
            get
            {
                foreach (var p in SpriteWorldPrefabs.Rooms)
                    if (p.Spawn) return p;
                throw new InvalidOperationException("SpriteWorldPrefabs has no spawn room.");
            }
        }

        private static Layout BuildLayout(Random random)
        {
            var layout = new Layout();
            var prefab = SpawnPrefab;
            var spawn = new Room { Prefab = prefab, Kind = Kind.Spawn, W = prefab.Width, H = prefab.Height };
            spawn.Sighting = prefab.Sightings[random.Next(prefab.Sightings.Length)];
            spawn.X = random.Next(Margin, Width - Margin - spawn.W);
            spawn.Y = random.Next(Margin, Height - Margin - spawn.H);
            layout.Spawn = spawn;
            layout.Rooms.Add(spawn);

            Room at = spawn;
            for (int i = 0; i < Between; i++)
            {
                at = AttachAny(layout, at, random);
                if (at == null) return null;
            }
            Room arena = null;
            for (int tries = 0; tries < 30 && arena == null; tries++)
                arena = Attach(layout, at, null, random);
            if (arena == null) return null;
            layout.Arena = arena;

            int target = random.Next(20, 24);
            for (int tries = 0; tries < 600 && layout.Rooms.Count < target; tries++)
                AttachAny(layout, layout.Rooms[random.Next(layout.Rooms.Count)], random);
            return layout.Rooms.Count >= 20 ? layout : null;
        }

        private static Room AttachAny(Layout layout, Room from, Random random)
        {
            var plain = new List<SpriteWorldPrefabs.Prefab>();
            foreach (var p in SpriteWorldPrefabs.Rooms)
                if (!p.Spawn) plain.Add(p);
            for (int tries = 0; tries < 30; tries++)
            {
                Room room = Attach(layout, from, plain[random.Next(plain.Count)], random);
                if (room != null) return room;
            }
            return null;
        }

        private static char Opposite(char side)
        {
            return side == 'N' ? 'S' : side == 'S' ? 'N' : side == 'E' ? 'W' : 'E';
        }

        private static Room Attach(Layout layout, Room from, SpriteWorldPrefabs.Prefab prefab, Random random)
        {
            var room = new Room { Prefab = prefab, Kind = prefab == null ? Kind.Boss : Kind.Plain, Parent = from };
            room.W = prefab == null ? SpriteWorldPrefabs.ArenaSize : prefab.Width;
            room.H = prefab == null ? SpriteWorldPrefabs.ArenaSize : prefab.Height;
            if (prefab != null) room.Sighting = prefab.Sightings[random.Next(prefab.Sightings.Length)];
            var outs = new List<string>();
            foreach (string d in from.Doors())
                if (from.Free(d)) outs.Add(d);
            if (outs.Count == 0) return null;
            string door = outs[random.Next(outs.Count)];
            var ins = new List<string>();
            foreach (string d in room.Doors())
                if (d[0] == Opposite(door[0])) ins.Add(d);
            if (ins.Count == 0) return null;
            string entry = ins[random.Next(ins.Count)];
            int o = int.Parse(door.Substring(1)), c = int.Parse(entry.Substring(1));
            var way = new Way();
            switch (door[0])
            {
                case 'E':
                    way.X = from.X + from.W; way.Y = from.Y + o;
                    room.X = from.X + from.W + 2; room.Y = way.Y - c;
                    break;
                case 'W':
                    way.X = from.X - 2; way.Y = from.Y + o;
                    room.X = from.X - 2 - room.W; room.Y = way.Y - c;
                    break;
                case 'S':
                    way.X = from.X + o; way.Y = from.Y + from.H;
                    room.Y = from.Y + from.H + 2; room.X = way.X - c;
                    break;
                default:
                    way.X = from.X + o; way.Y = from.Y - 2;
                    room.Y = from.Y - 2 - room.H; room.X = way.X - c;
                    break;
            }
            if (room.X < Margin || room.Y < Margin || room.X + room.W > Width - Margin || room.Y + room.H > Height - Margin) return null;
            foreach (Room other in layout.Rooms)
                if (other.Overlaps(room.X, room.Y, room.W, room.H, 2)) return null;
            foreach (Room other in layout.Rooms)
                if (other != from && other.Overlaps(way.X, way.Y, 2, 2, 1)) return null;
            from.Used.Add(door);
            room.Used.Add(entry);
            layout.Rooms.Add(room);
            layout.Ways.Add(way);
            return room;
        }

        private static JmMap Paint(Layout layout, Random random, out Summary summary)
        {
            summary = new Summary { Rooms = layout.Rooms.Count, Walkways = layout.Ways.Count };
            var map = new JmMap(Width, Height);
            for (int i = 0; i < map.Ground.Length; i++) map.Ground[i] = Space;
            foreach (Room room in layout.Rooms)
            {
                for (int y = 0; y < room.H; y++)
                    for (int x = 0; x < room.W; x++)
                    {
                        string g = room.Prefab == null
                            ? SpriteWorldPrefabs.ArenaGround(SpriteWorldPrefabs.ArenaInitial, x, y)
                            : room.Prefab.Ground(x, y);
                        if (!string.IsNullOrEmpty(g)) map.Ground[map.Index(room.X + x, room.Y + y)] = g;
                    }
                if (room.Sighting == null) continue;
                foreach (var t in room.Sighting.Things)
                {
                    int tx = room.X + Math.Max(0, Math.Min(room.W - 1, (int)t.X)), ty = room.Y + Math.Max(0, Math.Min(room.H - 1, (int)t.Y));
                    int index = map.Index(tx, ty);
                    if (map.Object[index] != null) continue;
                    if (t.Name == "Portal of Cowardice")
                    {
                        map.Object[index] = t.Name;
                        map.Region[index] = "Spawn";
                        summary.SpawnX = tx;
                        summary.SpawnY = ty;
                        continue;
                    }
                    map.Object[index] = t.Name;
                    if (t.Name == "Sprite Tree") summary.Trees++;
                    else if (t.Name == "Sprite Portal Generator") summary.Portals++;
                    else summary.Enemies++;
                }
            }
            foreach (Way w in layout.Ways)
                for (int k = 0; k < 4; k++)
                {
                    int index = map.Index(w.X + k % 2, w.Y + k / 2);
                    map.Ground[index] = Walkway[k];
                    if (random.Next(SpriteWorldPrefabs.WalkwaysSeen) < SpriteWorldPrefabs.WalkwayTrees[k])
                    {
                        map.Object[index] = "Sprite Tree";
                        summary.Trees++;
                    }
                }
            Room a = layout.Arena;
            summary.ArenaX = a.X;
            summary.ArenaY = a.Y;
            int last = SpriteWorldPrefabs.ArenaSize - 1;
            map.Object[map.Index(a.X + SpriteWorldPrefabs.ArenaSize / 2, a.Y + SpriteWorldPrefabs.ArenaSize / 2)] = Boss;
            map.Object[map.Index(a.X, a.Y)] = Elements[0];
            map.Object[map.Index(a.X + last, a.Y)] = Elements[1];
            map.Object[map.Index(a.X, a.Y + last)] = Elements[2];
            map.Object[map.Index(a.X + last, a.Y + last)] = Elements[3];
            summary.Enemies++;
            for (Room r = a; r != null; r = r.Parent) summary.Route.Insert(0, r.Name);
            return map;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
