using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;

namespace wServer.realm.worlds
{
    public static class CultistHideoutMapGenerator
    {
        public const int Width = 256, Height = 256, Lane = 7, Margin = 3;
        public const string Floor = "LH Cult Main Tile", BloodyFloor = "LH Cult Bloody Tile", BeamRow = "LH Cult Top Tile H",
            BeamColumn = "LH Cult Top Tile V", Wall = "LH Cult Wall", BloodyWall = "LH Cult Bloody Wall";
        public const string Malus = "LH Malus", Controller = "LH Cult Controller", Portrait = "LH Cult Portrait", Circle = "LH Cultists Spawner";
        public const int DeadEnd = 28;
        public const double LoreChance = 0.5;

        private static readonly int[] SpawnRun = { 104, 66 }, SpawnFall = { 19 };
        private static readonly int[] Runs = { 12, 87, 40 }, Falls = { 21, 21 };
        public const int Approach = 12;
        private static readonly double[] GroupGaps = { 11.7, 21.0, 13.1, 18.0, 18.9, 15.5, 11.9, 14.9, 10.4, 25.6, 23.7, 13.3, 15.2, 15.2, 15.0, 13.0, 16.2 };
        private static readonly double[] FirstGroup = { 17.9, 17.3, 20.0 };

        private static readonly string[][] SpawnGroups =
        {
            new[] { "Yellow", "Purple", "Blue" }, new[] { "Red", "Blue", "Purple" }, new[] { "Red", "Blue", "Purple" },
            new[] { "Yellow", "Red", "Blue" }, new[] { "Blue", "Red", "Red", "Blue" }
        };
        private static readonly string[][] Groups =
        {
            new[] { "White", "Green", "White" }, new[] { "Yellow", "Yellow", "Yellow" }, new[] { "White", "Blue", "White" },
            new[] { "White", "Black", "White" }, new[] { "Purple", "Purple", "Purple" }, new[] { "Blue", "Yellow", "Blue" },
            new[] { "White", "Black", "White" }, new[] { "White", "White", "White", "White" }, new[] { "Red", "Red", "Red" },
            new[] { "Black" }, new[] { "White", "Red", "White" }, new[] { "Red", "Red", "Red" }, new[] { "Blue", "Yellow", "Blue" },
            new[] { "Purple", "Purple", "Purple" }, new[] { "Blue", "Yellow", "Blue" }, new[] { "White", "Yellow", "White" },
            new[] { "Black", "Green" }, new[] { "Blue", "Yellow", "Blue" }, new[] { "Black", "White" }, new[] { "White", "Yellow", "White" },
            new[] { "Yellow", "Yellow", "Yellow" }, new[] { "Blue", "Yellow", "Blue" }, new[] { "White", "White" }
        };
        private static readonly string[] Props =
        {
            "LH Small Candle", "LH Small Candle", "LH Small Candle", "LH Big Candle", "LH Cult Prop1", "LH Cult Prop2", "LH Cult Prop3",
            "LH Cult Prop4", "LH Cult Prop5", "LH Cult Prop6", "LH Cult Prop7", "LH Cult Prop8", "LH Cult Prop9", "LH Remains"
        };
        private const double PropChance = 21.0 / 29;

        public static string Cultist(string colour)
        {
            return "LH " + colour + " Cultist";
        }

        public sealed class Fork
        {
            public int MouthX, MouthY;
            public char Side;
            public bool MouthBeam;
            public bool WayOnBeam;
        }

        public sealed class Summary
        {
            public int SpawnX, SpawnY, BossX, BossY, Enemies, Props, Beams;
            public bool Lore;
            public int LoreX, LoreY;
            public readonly List<int> Legs = new List<int>();
            public readonly List<char> Turns = new List<char>();
            public readonly List<Fork> Forks = new List<Fork>();
            public readonly List<int[]> GroupSpots = new List<int[]>();
            public readonly Dictionary<string, int> EnemyCounts = new Dictionary<string, int>();
        }

        private sealed class Box
        {
            public int X0, Y0, X1, Y1;
            public bool Horizontal;
            public Box(int x0, int y0, int x1, int y1, bool h) { X0 = x0; Y0 = y0; X1 = x1; Y1 = y1; Horizontal = h; }
            public bool Hits(Box o, int pad) { return X0 - pad <= o.X1 && o.X0 - pad <= X1 && Y0 - pad <= o.Y1 && o.Y0 - pad <= Y1; }
        }

        private sealed class Plan
        {
            public readonly List<Box> Way = new List<Box>();
            public readonly List<char> Dirs = new List<char>();
            public readonly List<int> Lengths = new List<int>();
            public readonly List<Box> Dead = new List<Box>();
            public readonly List<char> DeadDirs = new List<char>();
            public readonly List<int[]> Path = new List<int[]>();
            public int SpawnX, SpawnY, BossX, BossY;
            public Box BossBox;
            public int LoreX = -1, LoreY;
        }

        public static JmMap Generate(int seed)
        {
            Summary summary;
            return Generate(seed, out summary);
        }

        public static JmMap Generate(int seed, out Summary summary)
        {
            for (int attempt = 0; attempt < 2000; attempt++)
            {
                var random = new Random(unchecked(seed + attempt * 7919));
                Plan plan = Lay(random);
                if (plan != null) return Paint(plan, random, out summary);
            }
            throw new InvalidOperationException("The Cultist Hideout found no layout for seed " + seed + ".");
        }

        private static int Pick(int[] list, Random r) { return list[r.Next(list.Length)]; }

        private static bool Inside(Box b)
        {
            return b.X0 >= Margin && b.Y0 >= Margin && b.X1 < Width - Margin && b.Y1 < Height - Margin;
        }

        private static Plan Lay(Random r)
        {
            var p = new Plan();
            bool horizontal = r.Next(3) < 2;
            int legs = horizontal ? 6 : 5;
            int x = r.Next(20, Width - 20), y = r.Next(20, Height - 20);
            p.SpawnX = x;
            p.SpawnY = y;
            var points = new List<int[]> { new[] { x, y } };
            for (int i = 0; i < legs; i++)
            {
                bool last = i == legs - 1;
                bool h = (i % 2 == 0) == horizontal;
                int len = last ? Approach : i == 0 ? Pick(h ? SpawnRun : SpawnFall, r) : Pick(h ? Runs : Falls, r);
                char dir = last ? 'N' : h ? (r.Next(2) == 0 ? 'E' : 'W') : (r.Next(2) == 0 ? 'N' : 'S');
                Box b;
                int nx = x, ny = y;
                if (h)
                {
                    int start = i == 0 ? x : x - 3 * Sign(dir);
                    int far = (i == 0 ? x : x + 4 * Sign(dir)) + Sign(dir) * (len - 1) + Sign(dir) * 7;
                    if (i == 0) far = x + Sign(dir) * (len + 6);
                    nx = far - 3 * Sign(dir);
                    b = new Box(Math.Min(start, far), y - 3, Math.Max(start, far), y + 3, true);
                }
                else
                {
                    int s = dir == 'N' ? -1 : 1;
                    int first = i == 0 ? y : y + 4 * s;
                    int end = first + s * (len - 1);
                    ny = last ? end : end + 4 * s;
                    b = new Box(x - 3, Math.Min(first, end), x + 3, Math.Max(first, end), false);
                }
                if (!Inside(b)) return null;
                for (int k = 0; k < p.Way.Count - 1; k++)
                    if (p.Way[k].Hits(b, 3)) return null;
                p.Way.Add(b);
                p.Dirs.Add(dir);
                p.Lengths.Add(len);
                x = nx;
                y = ny;
                points.Add(new[] { x, y });
            }
            p.BossX = x;
            p.BossY = y - 9 - 22;
            p.BossBox = new Box(p.BossX - 21, p.BossY - 21, p.BossX + 21, p.BossY + 30, false);
            if (!Inside(p.BossBox)) return null;
            for (int k = 0; k < p.Way.Count - 1; k++)
                if (p.Way[k].Hits(p.BossBox, 2)) return null;
            points[points.Count - 1] = new[] { x, y };
            p.Path.AddRange(points);
            for (int d = 0; d < 2; d++)
                if (!AddDeadEnd(p, r)) return null;
            if (r.NextDouble() < LoreChance) AddLore(p, r);
            return p;
        }

        private static int Sign(char dir) { return dir == 'E' || dir == 'S' ? 1 : -1; }

        private static bool Clear(Plan p, Box b, int skip, int skip2)
        {
            if (!Inside(b) || p.BossBox.Hits(b, 3)) return false;
            for (int k = 0; k < p.Way.Count; k++)
                if (k != skip && k != skip2 && p.Way[k].Hits(b, 3)) return false;
            foreach (Box o in p.Dead)
                if (o.Hits(b, 3)) return false;
            return true;
        }

        private static bool AddDeadEnd(Plan p, Random r)
        {
            for (int tries = 0; tries < 60; tries++)
            {
                int leg = r.Next(p.Way.Count - 1);
                Box w = p.Way[leg];
                Box b;
                char side;
                if (w.Horizontal && r.Next(4) != 0)
                {
                    if (w.X1 - w.X0 < 7 + 16 + 7) continue;
                    int x0 = r.Next(w.X0 + 8, w.X1 - 8 - 6 + 1);
                    side = r.Next(2) == 0 ? 'N' : 'S';
                    b = side == 'N' ? new Box(x0, w.Y0 - DeadEnd, x0 + 6, w.Y0 - 1, false) : new Box(x0, w.Y1 + 1, x0 + 6, w.Y1 + DeadEnd, false);
                }
                else if (!w.Horizontal)
                {
                    if (w.Y1 - w.Y0 < 16) continue;
                    int y0 = r.Next(w.Y0 + 4, w.Y1 - 4 - 6 + 1);
                    side = r.Next(2) == 0 ? 'E' : 'W';
                    b = side == 'W' ? new Box(w.X0 - DeadEnd, y0, w.X0 - 1, y0 + 6, true) : new Box(w.X1 + 1, y0, w.X1 + DeadEnd, y0 + 6, true);
                }
                else
                {
                    side = p.Dirs[leg];
                    b = side == 'E' ? new Box(w.X1 + 1, w.Y0, w.X1 + DeadEnd, w.Y1, true) : new Box(w.X0 - DeadEnd, w.Y0, w.X0 - 1, w.Y1, true);
                }
                if (!Clear(p, b, leg, w.Horizontal && (b.Y0 == w.Y0) ? leg + 1 : -1)) continue;
                p.Dead.Add(b);
                p.DeadDirs.Add(side);
                return true;
            }
            return false;
        }

        private static void AddLore(Plan p, Random r)
        {
            var prefab = CultistHideoutPrefabs.LoreRoom;
            for (int tries = 0; tries < 40; tries++)
            {
                Box w = p.Way[r.Next(p.Way.Count - 1)];
                if (!w.Horizontal || w.X1 - w.X0 < 30) continue;
                int lane = r.Next(w.X0 + 10, w.X1 - 10);
                int wallRow = w.Y0 - 1;
                var box = new Box(lane - 5, wallRow - (prefab.Height - 1), lane - 5 + prefab.Width - 1, wallRow - 1, false);
                bool ok = Inside(box) && !p.BossBox.Hits(box, 2);
                foreach (Box o in p.Way) if (o != w && o.Hits(box, 2)) ok = false;
                foreach (Box o in p.Dead) if (o.Hits(box, 2) || (o.X1 >= lane - 4 && o.X0 <= lane + 5 && o.Y1 >= w.Y0 - 1 && o.Y0 <= w.Y1 + 1)) ok = false;
                if (!ok) continue;
                p.LoreX = lane;
                p.LoreY = wallRow;
                return;
            }
        }

        private static JmMap Paint(Plan p, Random r, out Summary summary)
        {
            summary = new Summary { SpawnX = p.SpawnX, SpawnY = p.SpawnY, BossX = p.BossX, BossY = p.BossY };
            var ground = new string[Width, Height];
            var objects = new string[Width, Height];
            Action<Box> lay = b =>
            {
                for (int y = b.Y0; y <= b.Y1; y++)
                    for (int x = b.X0; x <= b.X1; x++)
                        ground[x, y] = r.NextDouble() < 0.0163 ? BloodyFloor : Floor;
            };
            foreach (Box b in p.Way) lay(b);
            foreach (Box b in p.Dead) lay(b);
            for (int i = 0; i < p.Way.Count; i++)
            {
                summary.Legs.Add(p.Lengths[i]);
                summary.Turns.Add(p.Dirs[i]);
            }

            Stamp(CultistHideoutPrefabs.BossRoom, p.BossX - CultistHideoutPrefabs.BossRoom.SpotX, p.BossY - CultistHideoutPrefabs.BossRoom.SpotY,
                ground, objects);

            for (int i = 1; i < p.Way.Count - 1; i++)
            {
                Box b = p.Way[i];
                if (b.Horizontal) continue;
                bool north = p.Dirs[i] == 'N';
                for (int y = north ? b.Y1 : b.Y0; y >= b.Y0 && y <= b.Y1; y += north ? -10 : 10)
                    BeamAcross(ground, b, y, true);
            }
            for (int i = 0; i < p.Way.Count; i++)
            {
                Box b = p.Way[i];
                if (!b.Horizontal || b.X1 - b.X0 + 1 < 30) continue;
                var mids = new List<int>();
                if (i == 0) mids.Add((b.X0 + b.X1) / 2);
                else
                {
                    bool west = r.Next(2) == 0;
                    mids.Add(west ? b.X0 + 7 + 10 : b.X1 - 7 - 10);
                    if (b.X1 - b.X0 + 1 >= 80) mids.Add((b.X0 + b.X1) / 2 + (west ? 10 : -10));
                }
                foreach (int m in mids)
                    for (int k = -1; k <= 1; k++)
                    {
                        int x = m + 10 * k;
                        if (x <= b.X0 + 6 && i > 0 || x >= b.X1 - 6 || NearMouth(p, x, b, 3)) continue;
                        BeamAcross(ground, b, x, false);
                    }
            }
            for (int d = 0; d < p.Dead.Count; d++)
            {
                Box b = p.Dead[d];
                char s = p.DeadDirs[d];
                int step = s == 'E' || s == 'S' ? 10 : -10;
                if (b.Horizontal)
                    for (int x = s == 'E' ? b.X0 : b.X1; x > b.X0 - (s == 'W' ? 0 : 1) && x < b.X1 + (s == 'E' ? 0 : 1); x += step)
                        BeamAcross(ground, b, x, false);
                else
                    for (int y = s == 'S' ? b.Y0 : b.Y1; y > b.Y0 - (s == 'N' ? 0 : 1) && y < b.Y1 + (s == 'S' ? 0 : 1); y += step)
                        BeamAcross(ground, b, y, true);
            }
            for (int d = 0; d < p.Dead.Count; d++)
                ClearWayBeams(p, d, ground);

            if (p.LoreX >= 0)
            {
                var lore = CultistHideoutPrefabs.LoreRoom;
                Stamp(lore, p.LoreX - 5, p.LoreY - (lore.Height - 1), ground, objects);
                Box w = p.Way.Find(b => b.Horizontal && b.Y0 - 1 == p.LoreY && b.X0 <= p.LoreX && p.LoreX <= b.X1);
                if (w != null)
                {
                    BeamAcross(ground, w, p.LoreX - 1, false);
                    BeamAcross(ground, w, p.LoreX + 2, false);
                }
                summary.Lore = true;
                summary.LoreX = p.LoreX;
                summary.LoreY = p.LoreY - 8;
            }

            Walls(ground, objects, r);

            char d0 = p.Dirs[0];
            int sx = p.SpawnX + (d0 == 'E' ? 3 : d0 == 'W' ? -3 : 0), sy = p.SpawnY + (d0 == 'S' ? 3 : d0 == 'N' ? -3 : 0);
            objects[sx, sy] = "Portal of Cowardice";
            summary.SpawnX = sx;
            summary.SpawnY = sy;

            PlaceGroups(p, r, ground, objects, summary);

            var map = new JmMap(Width, Height);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int index = map.Index(x, y);
                    map.Ground[index] = ground[x, y];
                    map.Object[index] = objects[x, y];
                    if (ground[x, y] == BeamRow || ground[x, y] == BeamColumn) summary.Beams++;
                }
            map.Region[map.Index(sx, sy)] = "Spawn";

            for (int d = 0; d < p.Dead.Count; d++)
                summary.Forks.Add(DescribeFork(p, d, ground));
            return map;
        }

        private static void Stamp(RoomPrefab prefab, int x0, int y0, string[,] ground, string[,] objects)
        {
            for (int y = 0; y < prefab.Height; y++)
                for (int x = 0; x < prefab.Width; x++)
                {
                    string cell = prefab.Cell(x, y);
                    int bar = cell.IndexOf('|');
                    string g = cell.Substring(0, bar), o = cell.Substring(bar + 1);
                    int mx = x0 + x, my = y0 + y;
                    if (g.Length == 0 && o.Length == 0) continue;
                    if (o.Length > 0 && IsWall(o) && ground[mx, my] != null && g.Length == 0 && y == prefab.Height - 1) continue;
                    ground[mx, my] = g.Length > 0 ? g : ground[mx, my];
                    objects[mx, my] = o.Length > 0 ? o : null;
                }
        }

        public static bool IsWall(string o)
        {
            return o == Wall || o == BloodyWall;
        }

        private static void BeamAcross(string[,] ground, Box b, int at, bool row)
        {
            if (row)
            {
                for (int x = b.X0; x <= b.X1; x++)
                    if (ground[x, at] != null) ground[x, at] = BeamRow;
            }
            else
                for (int y = b.Y0; y <= b.Y1; y++)
                    if (ground[at, y] != null) ground[at, y] = BeamColumn;
        }

        private static bool NearMouth(Plan p, int x, Box w, int pad)
        {
            foreach (Box d in p.Dead)
                if (!d.Horizontal && (d.Y1 == w.Y0 - 1 || d.Y0 == w.Y1 + 1) && x >= d.X0 - pad && x <= d.X1 + pad) return true;
            return p.LoreX >= 0 && w.Y0 - 1 == p.LoreY && x >= p.LoreX - 4 && x <= p.LoreX + 5;
        }

        private static List<int[]> WayBeside(Plan p, int d)
        {
            Box b = p.Dead[d];
            char s = p.DeadDirs[d];
            var tiles = new List<int[]>();
            foreach (Box w in p.Way)
            {
                if (s == 'N' && w.Horizontal && w.Y0 == b.Y1 + 1 || s == 'S' && w.Horizontal && w.Y1 == b.Y0 - 1)
                {
                    if (b.X1 < w.X0 || b.X0 > w.X1) continue;
                    for (int x = b.X0 - 3; x <= b.X1 + 3; x++)
                        for (int y = w.Y0; y <= w.Y1; y++) tiles.Add(new[] { x, y });
                }
                else if ((s == 'E' || s == 'W') && !w.Horizontal && (s == 'E' ? w.X1 == b.X0 - 1 : w.X0 == b.X1 + 1) && b.Y0 >= w.Y0 && b.Y1 <= w.Y1)
                {
                    for (int y = b.Y0 - 3; y <= b.Y1 + 3; y++)
                        for (int x = w.X0; x <= w.X1; x++) tiles.Add(new[] { x, y });
                }
                else if ((s == 'E' || s == 'W') && w.Horizontal && w.Y0 == b.Y0 && (s == 'E' ? w.X1 == b.X0 - 1 : w.X0 == b.X1 + 1))
                {
                    foreach (Box v in p.Way)
                        if (!v.Horizontal && (v.Y1 == w.Y0 - 1 || v.Y0 == w.Y1 + 1) && v.X0 >= w.X0 && v.X1 <= w.X1 &&
                            (s == 'E' ? v.X1 == w.X1 : v.X0 == w.X0))
                        {
                            bool up = v.Y1 == w.Y0 - 1;
                            for (int k = 0; k < 4; k++)
                                for (int x = v.X0; x <= v.X1; x++) tiles.Add(new[] { x, up ? v.Y1 - k : v.Y0 + k });
                        }
                }
            }
            return tiles;
        }

        private static void ClearWayBeams(Plan p, int d, string[,] ground)
        {
            foreach (int[] t in WayBeside(p, d))
                if (t[0] >= 0 && t[1] >= 0 && t[0] < Width && t[1] < Height && (ground[t[0], t[1]] == BeamRow || ground[t[0], t[1]] == BeamColumn))
                    ground[t[0], t[1]] = Floor;
        }

        private static Fork DescribeFork(Plan p, int d, string[,] ground)
        {
            Box b = p.Dead[d];
            char s = p.DeadDirs[d];
            int mx = s == 'E' ? b.X0 : s == 'W' ? b.X1 : (b.X0 + b.X1) / 2;
            int my = s == 'S' ? b.Y0 : s == 'N' ? b.Y1 : (b.Y0 + b.Y1) / 2;
            var f = new Fork { MouthX = mx, MouthY = my, Side = s };
            f.MouthBeam = ground[mx, my] == BeamRow || ground[mx, my] == BeamColumn;
            foreach (int[] t in WayBeside(p, d))
                if (t[0] >= 0 && t[1] >= 0 && t[0] < Width && t[1] < Height && (ground[t[0], t[1]] == BeamRow || ground[t[0], t[1]] == BeamColumn))
                    f.WayOnBeam = true;
            return f;
        }

        private static void Walls(string[,] ground, string[,] objects, Random r)
        {
            var walls = new bool[Width, Height];
            for (int y = 1; y < Height - 1; y++)
                for (int x = 1; x < Width - 1; x++)
                {
                    if (ground[x, y] == null || IsWall(objects[x, y])) continue;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                            if (ground[x + dx, y + dy] == null && objects[x + dx, y + dy] == null) walls[x + dx, y + dy] = true;
                }
            var rowPattern = new Dictionary<long, int>();
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    if (!walls[x, y]) continue;
                    bool ns = y > 0 && y < Height - 1 && (Walkable(ground, objects, x, y - 1) || Walkable(ground, objects, x, y + 1));
                    string brick = Wall;
                    if (ns)
                    {
                        int start = x;
                        while (start > 0 && walls[start - 1, y]) start--;
                        long key = (long)y * Width + start;
                        int phase;
                        if (!rowPattern.TryGetValue(key, out phase))
                            rowPattern[key] = phase = r.Next(7) < 3 ? r.Next(5) : -1;
                        if (phase >= 0 && (x - start) % 5 == phase) brick = BloodyWall;
                    }
                    else if (r.NextDouble() < 0.065) brick = BloodyWall;
                    objects[x, y] = brick;
                    ground[x, y] = null;
                }
        }

        private static bool Walkable(string[,] ground, string[,] objects, int x, int y)
        {
            return ground[x, y] != null && !IsWall(objects[x, y]);
        }

        private static void PlaceGroups(Plan p, Random r, string[,] ground, string[,] objects, Summary s)
        {
            var lanes = new List<double[]>();
            for (int i = 0; i + 1 < p.Path.Count - 1; i++)
            {
                int[] a = p.Path[i], b = p.Path[i + 1];
                int n = Math.Abs(b[0] - a[0]) + Math.Abs(b[1] - a[1]);
                for (int k = 0; k < n; k++)
                    lanes.Add(new double[] { a[0] + Math.Sign(b[0] - a[0]) * k, a[1] + Math.Sign(b[1] - a[1]) * k, b[0] != a[0] ? 1 : 0 });
            }
            int spawnGroups = 0;
            double at = FirstGroup[r.Next(FirstGroup.Length)];
            while (at < lanes.Count - 6)
            {
                double[] spot = lanes[(int)at];
                string[] group = spawnGroups < 2 && at < 40 ? SpawnGroups[r.Next(SpawnGroups.Length)] : Groups[r.Next(Groups.Length)];
                if (spawnGroups < 2 && at < 40) spawnGroups++;
                PutGroup(group, (int)spot[0], (int)spot[1], spot[2] > 0, r, ground, objects, s);
                at += GroupGaps[r.Next(GroupGaps.Length)];
            }
            for (int d = 0; d < p.Dead.Count; d++)
            {
                Box b = p.Dead[d];
                char side = p.DeadDirs[d];
                int mx = (b.X0 + b.X1) / 2, my = (b.Y0 + b.Y1) / 2;
                foreach (int depth in new[] { 10, 22 })
                {
                    int gx = side == 'E' ? b.X0 + depth : side == 'W' ? b.X1 - depth : mx;
                    int gy = side == 'S' ? b.Y0 + depth : side == 'N' ? b.Y1 - depth : my;
                    PutGroup(Groups[r.Next(Groups.Length)], gx, gy, b.Horizontal, r, ground, objects, s);
                }
            }
        }

        private static void PutGroup(string[] colours, int x, int y, bool alongX, Random r, string[,] ground, string[,] objects, Summary s)
        {
            int[][] offsets;
            switch (colours.Length)
            {
                case 1: offsets = new[] { new[] { 0, 0 } }; break;
                case 2: offsets = new[] { new[] { 0, -1 }, new[] { 0, 1 } }; break;
                case 3: offsets = new[] { new[] { 0, -2 }, new[] { 0, 0 }, new[] { 0, 2 } }; break;
                default: offsets = new[] { new[] { -1, 0 }, new[] { 0, -1 }, new[] { 0, 1 }, new[] { 1, 0 } }; break;
            }
            for (int i = 0; i < colours.Length; i++)
            {
                int px = x + (alongX ? offsets[i][0] : offsets[i][1]), py = y + (alongX ? offsets[i][1] : offsets[i][0]);
                if (!Walkable(ground, objects, px, py) || objects[px, py] != null) continue;
                string name = Cultist(colours[i]);
                objects[px, py] = name;
                s.Enemies++;
                int n;
                s.EnemyCounts.TryGetValue(name, out n);
                s.EnemyCounts[name] = n + 1;
            }
            s.GroupSpots.Add(new[] { x, y });
            if (r.NextDouble() < PropChance)
                for (int tries = 0; tries < 12; tries++)
                {
                    int px = x + r.Next(-5, 6), py = y + r.Next(-5, 6);
                    if (!Walkable(ground, objects, px, py) || objects[px, py] != null) continue;
                    objects[px, py] = Props[r.Next(Props.Length)];
                    s.Props++;
                    break;
                }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
