using System;
using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;

namespace wServer.realm.worlds
{
    public static class LostHallsMapGenerator
    {
        public const int Width = 256, Height = 256;
        public const int Pitch = LostHallsPrefabs.Pitch, Size = LostHallsPrefabs.Size, Door = LostHallsPrefabs.Door, Lanes = LostHallsPrefabs.Lanes;
        public const int Between = 9, Dead = 6, PotRoomCount = 5, MaxBranch = 4;
        public const int NoCrusadeWithin = 2;
        public const string Sentry = "LH Spectral Sentry";
        public const string HallTile = "LH Hall Tile", UnderWall = "Space", BossWall = "LH Boss Wall", Pillar = "LH Spawn Pillar",
            Titan = "LH Agonized Titan", CultLocked = "LH Cult Portal Locked", CultOpen = "LH Cult Portal", Defender = "LH Marble Defender",
            Colossus = "LH Marble Colossus", Statue = "LH Marble Defender S";
        public static readonly string[] Kinds = { "Crusade", "Oryx", "Golem", "Grotto" };

        public enum Kind { Spawn, Main, Loop, Branch, Pot, Treasure, Defender }

        public sealed class Room
        {
            public int CX, CY, X, Y;
            public Kind Kind;
            public int Step = -1;
            public int Branch = -1;
            public string Group;
            public RoomPrefab Prefab;
            public List<char> Doors { get; } = new List<char>();
            public int MidX { get { return X + Size / 2; } }
            public int MidY { get { return Y + Size / 2; } }
        }

        public sealed class Summary
        {
            public int GridW, GridH, OriginX, OriginY, Hallways, Enemies, Splits;
            public bool Loop;
            public char BossFacing;
            public Room Spawn, DefenderRoom, Treasure;
            public List<Room> Rooms { get; } = new List<Room>();
            public List<Room> Main { get; } = new List<Room>();
            public List<List<Room>> Branches { get; } = new List<List<Room>>();
            public int SpawnX, SpawnY, DefenderX, DefenderY, ColossusX, ColossusY, TitanX, TitanY, CultX, CultY;
            public List<int[]> SpawnPillars { get; } = new List<int[]>();
            public Dictionary<char, List<int[]>> SpawnWalls { get; } = new Dictionary<char, List<int[]>>();
            public List<int[]> BossDoor { get; } = new List<int[]>();
            public List<int[]> BossSeal { get; } = new List<int[]>();
            public List<int[]> Statues { get; } = new List<int[]>();
            public List<int[]> FlamePots { get; } = new List<int[]>();
            public Dictionary<string, int> EnemyCounts { get; } = new Dictionary<string, int>();
            public List<int[]> Edges { get; } = new List<int[]>();
        }

        private static readonly int[] DX = { 0, 1, 0, -1 }, DY = { -1, 0, 1, 0 };
        private const string Sides = "NESW";

        public static JmMap Generate(int seed)
        {
            Summary summary;
            return Generate(seed, out summary);
        }

        public static JmMap Generate(int seed, out Summary summary, double moreSentries = 0)
        {
            for (int attempt = 0; attempt < 2000; attempt++)
            {
                var random = new Random(unchecked(seed + attempt * 7919));
                Summary plan = Layout(random);
                if (plan == null) continue;
                Sentries(plan, new Random(unchecked(seed * 31 + 2007)), moreSentries);
                return Paint(plan, random, out summary);
            }
            throw new InvalidOperationException("The Lost Halls found no layout for seed " + seed + ".");
        }

        private sealed class Grid
        {
            public int W, H;
            public Room[,] Cells;
            public bool[,] Reserved;
            public bool Free(int x, int y) { return x >= 0 && y >= 0 && x < W && y < H && Cells[x, y] == null && !Reserved[x, y]; }
        }

        private static void Join(Summary s, Room a, Room b)
        {
            int d = b.CX > a.CX ? 1 : b.CX < a.CX ? 3 : b.CY > a.CY ? 2 : 0;
            a.Doors.Add(Sides[d]);
            b.Doors.Add(Sides[(d + 2) % 4]);
            s.Edges.Add(new[] { a.CX, a.CY, b.CX, b.CY });
        }

        private static Room Put(Grid g, Summary s, int x, int y, Kind kind)
        {
            var r = new Room { CX = x, CY = y, Kind = kind };
            g.Cells[x, y] = r;
            s.Rooms.Add(r);
            return r;
        }

        private static Summary Layout(Random random)
        {
            var s = new Summary();
            int roll = random.Next(6);
            s.GridW = roll == 1 || roll == 3 ? 8 : 9;
            s.GridH = roll == 2 || roll == 3 ? 8 : 9;
            var g = new Grid { W = s.GridW, H = s.GridH, Cells = new Room[s.GridW, s.GridH], Reserved = new bool[s.GridW, s.GridH] };
            s.Loop = random.Next(3) == 0;

            var cells = new List<int[]>();
            int sx = random.Next(g.W), sy = random.Next(g.H);
            int loopAt = s.Loop ? random.Next(Between + 1) : -1;
            if (!Walk(g, random, sx, sy, cells, loopAt, Between + 1 + LoopExtra(loopAt))) return null;
            var spawn = Put(g, s, sx, sy, Kind.Spawn);
            spawn.Step = 0;
            s.Spawn = spawn;
            s.Main.Add(spawn);
            Room prev = spawn;
            for (int i = 0; i < cells.Count; i++)
            {
                int[] c = cells[i];
                if (c.Length == 4)
                {
                    var a = Put(g, s, c[0], prev.CY, Kind.Loop);
                    var b = Put(g, s, prev.CX, c[1], Kind.Loop);
                    a.Step = b.Step = i + 1;
                    Join(s, prev, a);
                    Join(s, prev, b);
                    s.Main.Add(a);
                    s.Main.Add(b);
                    var next = Put(g, s, c[0], c[1], i + 1 == cells.Count - 1 ? Kind.Defender : Kind.Main);
                    next.Step = i + 2;
                    Join(s, a, next);
                    Join(s, b, next);
                    s.Main.Add(next);
                    prev = next;
                    i++;
                    continue;
                }
                var r = Put(g, s, c[0], c[1], i == cells.Count - 1 ? Kind.Defender : Kind.Main);
                r.Step = i + 1;
                Join(s, prev, r);
                s.Main.Add(r);
                prev = r;
            }
            s.DefenderRoom = prev;
            Room before = s.Main[s.Main.Count - 2];
            int f = s.DefenderRoom.CX > before.CX ? 1 : s.DefenderRoom.CX < before.CX ? 3 : s.DefenderRoom.CY > before.CY ? 2 : 0;
            s.BossFacing = Sides[f];
            int px = DY[f] != 0 ? 1 : 0, py = DX[f] != 0 ? 1 : 0;
            for (int k = 1; k <= 2; k++)
                for (int side = -1; side <= 1; side++)
                {
                    int x = s.DefenderRoom.CX + DX[f] * k + px * side, y = s.DefenderRoom.CY + DY[f] * k + py * side;
                    if (!g.Free(x, y) || !Inner(g, x, y)) return null;
                    g.Reserved[x, y] = true;
                }

            var hosts = new List<Room>();
            foreach (Room r in s.Main)
                if (r.Kind != Kind.Defender) hosts.Add(r);
            var noSplit = new HashSet<Room>();
            for (int k = 0; k < Dead; k++)
            {
                bool treasure = k == 0;
                List<Room> chain = null;
                for (int tries = 0; tries < 40 && chain == null; tries++)
                {
                    Room host = hosts[random.Next(hosts.Count)];
                    if (noSplit.Contains(host)) continue;
                    int length = treasure ? 2 + random.Next(MaxBranch - 1) : 1 + random.Next(MaxBranch);
                    chain = Branch(g, s, random, host, length, treasure, k);
                }
                if (chain == null) return null;
                s.Branches.Add(chain);
                if (treasure)
                {
                    s.Treasure = chain[chain.Count - 1];
                    noSplit.Add(chain[chain.Count - 2]);
                }
            }
            s.Splits = s.Branches.Count;

            int total = 0;
            foreach (string k in Kinds) total += LostHallsPrefabs.GroupWeights[k];
            var fromSpawn = FromSpawn(s);
            foreach (Room r in s.Rooms)
            {
                if (r.Kind != Kind.Main && r.Kind != Kind.Loop && r.Kind != Kind.Branch) continue;
                bool nearSpawn = fromSpawn[r] <= NoCrusadeWithin;
                while (r.Group == null)
                {
                    int n = random.Next(total);
                    foreach (string k in Kinds)
                    {
                        n -= LostHallsPrefabs.GroupWeights[k];
                        if (n < 0) { r.Group = k; break; }
                    }
                    if (nearSpawn && r.Group == "Crusade") r.Group = null;
                }
            }
            return s;
        }

        public const double SentryChance = 0.03;

        private static void Sentries(Summary s, Random random, double more)
        {
            var dist = FromSpawn(s);
            foreach (Room r in s.Rooms)
            {
                int d;
                if (r.Group == null || !dist.TryGetValue(r, out d) || d <= 2) continue;
                if (random.NextDouble() < SentryChance + more) r.Group = "Sentry";
            }
        }

        public static Dictionary<Room, int> FromSpawn(Summary s)
        {
            var dist = new Dictionary<Room, int> { { s.Spawn, 0 } };
            var queue = new Queue<Room>();
            queue.Enqueue(s.Spawn);
            while (queue.Count > 0)
            {
                Room a = queue.Dequeue();
                foreach (Room b in s.Rooms)
                    if (!dist.ContainsKey(b) && Joined(s, a, b))
                    {
                        dist[b] = dist[a] + 1;
                        queue.Enqueue(b);
                    }
            }
            return dist;
        }

        public static int LoopExtra(int loopAt) { return loopAt < 0 ? 0 : loopAt == 0 ? 1 : 2; }

        public static bool Joined(Summary s, Room a, Room b)
        {
            foreach (int[] e in s.Edges)
                if ((e[0] == a.CX && e[1] == a.CY && e[2] == b.CX && e[3] == b.CY) || (e[2] == a.CX && e[3] == a.CY && e[0] == b.CX && e[1] == b.CY))
                    return true;
            return false;
        }

        private static bool Walk(Grid g, Random random, int sx, int sy, List<int[]> cells, int loopAt, int steps)
        {
            var used = new HashSet<int> { sx + sy * 100 };
            int budget = 4000;
            return Step(g, random, sx, sy, cells, used, steps, loopAt, ref budget);
        }

        private static bool Step(Grid g, Random random, int x, int y, List<int[]> cells, HashSet<int> used, int steps, int loopAt, ref int budget)
        {
            if (cells.Count == steps) return true;
            if (--budget < 0) return false;
            var order = new List<int> { 0, 1, 2, 3 };
            Shuffle(order, random);
            bool diagonal = cells.Count == loopAt;
            foreach (int d in order)
            {
                if (diagonal)
                {
                    int ax = d == 0 || d == 1 ? 1 : -1, ay = d == 0 || d == 3 ? -1 : 1;
                    int nx = x + ax, ny = y + ay;
                    if (!InGrid(g, nx, ny) || !InGrid(g, nx, y) || !InGrid(g, x, ny)) continue;
                    if (used.Contains(nx + ny * 100) || used.Contains(nx + y * 100) || used.Contains(x + ny * 100)) continue;
                    used.Add(nx + ny * 100); used.Add(nx + y * 100); used.Add(x + ny * 100);
                    cells.Add(new[] { nx, ny, 0, 0 });
                    cells.Add(new[] { nx, ny });
                    if (Step(g, random, nx, ny, cells, used, steps, loopAt, ref budget)) return true;
                    cells.RemoveAt(cells.Count - 1);
                    cells.RemoveAt(cells.Count - 1);
                    used.Remove(nx + ny * 100); used.Remove(nx + y * 100); used.Remove(x + ny * 100);
                    continue;
                }
                int mx = x + DX[d], my = y + DY[d];
                if (!InGrid(g, mx, my) || used.Contains(mx + my * 100)) continue;
                used.Add(mx + my * 100);
                cells.Add(new[] { mx, my });
                if (cells.Count == steps && !BossFits(g, used, mx, my, d)) { cells.RemoveAt(cells.Count - 1); used.Remove(mx + my * 100); continue; }
                if (Step(g, random, mx, my, cells, used, steps, loopAt, ref budget)) return true;
                cells.RemoveAt(cells.Count - 1);
                used.Remove(mx + my * 100);
            }
            return false;
        }

        private static bool BossFits(Grid g, HashSet<int> used, int x, int y, int d)
        {
            int px = DY[d] != 0 ? 1 : 0, py = DX[d] != 0 ? 1 : 0;
            for (int k = 1; k <= 2; k++)
                for (int side = -1; side <= 1; side++)
                {
                    int bx = x + DX[d] * k + px * side, by = y + DY[d] * k + py * side;
                    if (!Inner(g, bx, by) || used.Contains(bx + by * 100)) return false;
                }
            return true;
        }

        private static bool InGrid(Grid g, int x, int y) { return x >= 0 && y >= 0 && x < g.W && y < g.H; }

        public static bool Inner(int w, int h, int x, int y) { return x >= 1 && y >= 1 && x < w - 1 && y < h - 1; }
        private static bool Inner(Grid g, int x, int y) { return Inner(g.W, g.H, x, y); }

        private static List<Room> Branch(Grid g, Summary s, Random random, Room host, int length, bool treasure, int index)
        {
            var path = new List<int[]>();
            var used = new HashSet<int>();
            double ax = s.Spawn.CX - s.DefenderRoom.CX, ay = s.Spawn.CY - s.DefenderRoom.CY;
            if (!BranchStep(g, random, host.CX, host.CY, length, treasure, path, used, 200, ax, ay)) return null;
            var chain = new List<Room>();
            Room prev = host;
            for (int i = 0; i < path.Count; i++)
            {
                bool last = i == path.Count - 1;
                var r = Put(g, s, path[i][0], path[i][1], last ? (treasure ? Kind.Treasure : Kind.Pot) : Kind.Branch);
                r.Branch = index;
                Join(s, prev, r);
                chain.Add(r);
                prev = r;
            }
            return chain;
        }

        private static bool BranchStep(Grid g, Random random, int x, int y, int left, bool treasure, List<int[]> path, HashSet<int> used, int budget,
            double awayX = 0, double awayY = 0)
        {
            if (left == 0) return true;
            var order = new List<int> { 0, 1, 2, 3 };
            Shuffle(order, random);
            if (path.Count == 0 && (awayX != 0 || awayY != 0))
            {
                double len = Math.Sqrt(awayX * awayX + awayY * awayY);
                var score = new double[4];
                for (int d = 0; d < 4; d++) score[d] = (DX[d] * awayX + DY[d] * awayY) / len + random.NextDouble() * 1.2;
                order.Sort((a, b) => score[b].CompareTo(score[a]));
            }
            foreach (int d in order)
            {
                if (treasure && left == 1 && d != 0) continue;
                int nx = x + DX[d], ny = y + DY[d];
                if (!g.Free(nx, ny) || used.Contains(nx + ny * 100)) continue;
                used.Add(nx + ny * 100);
                path.Add(new[] { nx, ny });
                if (BranchStep(g, random, nx, ny, left - 1, treasure, path, used, budget - 1)) return true;
                path.RemoveAt(path.Count - 1);
                used.Remove(nx + ny * 100);
            }
            return false;
        }

        private static void Shuffle<T>(List<T> list, Random random)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                T t = list[i];
                list[i] = list[j];
                list[j] = t;
            }
        }

        private static JmMap Paint(Summary s, Random random, out Summary summary)
        {
            summary = s;
            var ground = new string[Width, Height];
            var objects = new string[Width, Height];
            int spanX = Pitch * s.GridW - (Pitch - Size), spanY = Pitch * s.GridH - (Pitch - Size);
            s.OriginX = 2 + random.Next(Math.Max(1, Width - spanX - 4));
            s.OriginY = 2 + random.Next(Math.Max(1, Height - spanY - 4));
            foreach (Room r in s.Rooms)
            {
                r.X = s.OriginX + Pitch * r.CX;
                r.Y = s.OriginY + Pitch * r.CY;
            }

            foreach (Room r in s.Rooms)
            {
                if (r.Kind == Kind.Defender) continue;
                RoomPrefab[] pool = r.Kind == Kind.Spawn ? LostHallsPrefabs.Spawns : r.Kind == Kind.Treasure ? LostHallsPrefabs.Treasures
                    : r.Kind == Kind.Pot ? LostHallsPrefabs.PotRooms : LostHallsPrefabs.Rooms;
                r.Prefab = pool[random.Next(pool.Length)];
                Stamp(ground, objects, r.Prefab, r.X, r.Y, 0);
                for (int d = 0; d < 4; d++)
                    DoorSlot(ground, objects, r, Sides[d], r.Kind == Kind.Spawn ? 2 : r.Doors.Contains(Sides[d]) ? 1 : 0, random, s);
            }

            foreach (int[] e in s.Edges)
            {
                int ax = Math.Min(e[0], e[2]), ay = Math.Min(e[1], e[3]);
                int x0 = s.OriginX + Pitch * ax, y0 = s.OriginY + Pitch * ay;
                if (e[0] != e[2])
                    Stamp(ground, objects, LostHallsPrefabs.HallsWE[random.Next(LostHallsPrefabs.HallsWE.Length)], x0 + Size, y0 + Door - 1, 0);
                else
                    Stamp(ground, objects, LostHallsPrefabs.HallsNS[random.Next(LostHallsPrefabs.HallsNS.Length)], x0 + Door - 1, y0 + Size, 0);
                s.Hallways++;
            }

            PaintBoss(ground, objects, s);

            Room sp = s.Spawn;
            s.SpawnX = sp.MidX;
            s.SpawnY = sp.MidY;
            for (int d = 0; d < 4; d++)
            {
                if (!sp.Doors.Contains(Sides[d])) continue;
                int x = sp.MidX + DX[d] * 7, y = sp.MidY + DY[d] * 7;
                objects[x, y] = Pillar;
                s.SpawnPillars.Add(new[] { x, y, Sides[d] });
            }

            Room t = s.Treasure;
            s.TitanX = t.MidX;
            s.TitanY = t.MidY;
            s.CultX = t.MidX;
            s.CultY = t.MidY - 6;
            objects[s.TitanX, s.TitanY] = Titan;
            objects[s.CultX, s.CultY] = CultLocked;

            var flames = new List<int> { 3, 4, 5, 6, 7 };
            Shuffle(flames, random);
            int nextFlame = 0;
            foreach (Room r in s.Rooms)
            {
                if (r.Kind != Kind.Pot) continue;
                for (int y = r.Y; y < r.Y + Size; y++)
                    for (int x = r.X; x < r.X + Size; x++)
                        if (objects[x, y] != null && objects[x, y].StartsWith("LH Pot ") && objects[x, y] != "LH Pot 1" && objects[x, y] != "LH Pot 2")
                            objects[x, y] = "LH Pot " + flames[nextFlame];
                nextFlame++;
            }

            foreach (Room r in s.Rooms)
            {
                if (r.Group == null) continue;
                if (r.Group == "Sentry")
                {
                    int[] mid = FreeFloor(ground, objects, r, r.MidX, r.MidY);
                    if (mid != null) objects[mid[0], mid[1]] = Sentry;
                    continue;
                }
                string[] sets = LostHallsPrefabs.Groups[r.Group];
                foreach (string e in sets[random.Next(sets.Length)].Split(';'))
                {
                    int at = e.IndexOf('@'), comma = e.IndexOf(',', at);
                    string name = e.Substring(0, at);
                    int ex = r.X + int.Parse(e.Substring(at + 1, comma - at - 1)), ey = r.Y + int.Parse(e.Substring(comma + 1));
                    int[] spot = FreeFloor(ground, objects, r, ex, ey);
                    if (spot != null) objects[spot[0], spot[1]] = name;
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
                    if (o == null || !IsEnemy(o)) continue;
                    s.Enemies++;
                    int n;
                    s.EnemyCounts.TryGetValue(o, out n);
                    s.EnemyCounts[o] = n + 1;
                    if (o.StartsWith("LH Pot ") && o != "LH Pot 1" && o != "LH Pot 2") s.FlamePots.Add(new[] { x, y, int.Parse(o.Substring(7)) });
                }
            foreach (Room r in s.Rooms)
                foreach (var eye in EyeStyles.Where(e => r.Prefab != null && e.Item1 == r.Prefab.Name))
                    map.ObjectName[map.Index(r.X + eye.Item2, r.Y + eye.Item3)] = "style:" + eye.Item4;
            int spawn = map.Index(s.SpawnX, s.SpawnY);
            map.Object[spawn] = "Portal of Cowardice";
            map.Region[spawn] = "Spawn";
            return map;
        }

        private static readonly Tuple<string, int, int, string>[] EyeStyles =
        {
            Tuple.Create("Room14", 9, 13, "SetAlt2"), Tuple.Create("Room17", 3, 15, "SetAlt1"), Tuple.Create("Room17", 15, 3, "SetAlt5"),
            Tuple.Create("Room23", 9, 13, "SetAlt1"), Tuple.Create("Room38", 15, 9, "SetAlt2"), Tuple.Create("Room40", 16, 16, "SetAlt1"),
            Tuple.Create("Room42", 3, 9, "SetAlt3"), Tuple.Create("Room42", 15, 9, "SetAlt7")
        };

        public static bool IsEnemy(string o)
        {
            return o.StartsWith("LH ") && !(o.Contains(" Wall") && !o.Contains("Wall Trap")) && o != "LH Remains" && o != "LH Slime Goop" && o != "LH Broken Pillar"
                && o != CultLocked && o != "LH Marble Wall";
        }

        private static void DoorSlot(string[,] ground, string[,] objects, Room r, char side, int how, Random random, Summary s)
        {
            List<int[]> walls = null;
            if (how == 2)
            {
                walls = new List<int[]>();
                s.SpawnWalls[side] = walls;
            }
            for (int k = 0; k < Lanes; k++)
            {
                int x = side == 'W' ? r.X : side == 'E' ? r.X + Size - 1 : r.X + Door + k;
                int y = side == 'N' ? r.Y : side == 'S' ? r.Y + Size - 1 : r.Y + Door + k;
                if (how == 0)
                {
                    ground[x, y] = UnderWall;
                    objects[x, y] = RingWall(random);
                }
                else
                {
                    ground[x, y] = HallTile;
                    objects[x, y] = how == 2 ? BossWall : null;
                    if (walls != null) walls.Add(new[] { x, y });
                }
            }
        }

        private static string RingWall(Random random)
        {
            int total = 0;
            foreach (int w in LostHallsPrefabs.RingWeights) total += w;
            int n = random.Next(total);
            for (int i = 0; i < LostHallsPrefabs.RingWalls.Length; i++)
            {
                n -= LostHallsPrefabs.RingWeights[i];
                if (n < 0) return LostHallsPrefabs.RingWalls[i];
            }
            return LostHallsPrefabs.RingWalls[0];
        }

        private static void PaintBoss(string[,] ground, string[,] objects, Summary s)
        {
            RoomPrefab p = LostHallsPrefabs.BossPiece;
            int turns = "ESWN".IndexOf(s.BossFacing);
            int w = p.Width, h = p.Height;
            int[] c0 = Turn(LostHallsPrefabs.BossCellX, LostHallsPrefabs.BossCellY, w, h, turns);
            int[] c1 = Turn(LostHallsPrefabs.BossCellX + Size - 1, LostHallsPrefabs.BossCellY + Size - 1, w, h, turns);
            int ox = s.DefenderRoom.X - Math.Min(c0[0], c1[0]), oy = s.DefenderRoom.Y - Math.Min(c0[1], c1[1]);
            s.DefenderRoom.Prefab = p;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    string[] cell = p.Cell(x, y).Split('|');
                    if (cell[0].Length == 0 && cell[1].Length == 0) continue;
                    int[] q = Turn(x, y, w, h, turns);
                    int tx = ox + q[0], ty = oy + q[1];
                    ground[tx, ty] = cell[0].Length > 0 ? TurnTile(cell[0], turns) : null;
                    objects[tx, ty] = cell[1].Length > 0 ? cell[1] : null;
                    if (cell[1] == BossWall) s.BossDoor.Add(new[] { tx, ty });
                }
            char back = Sides[("NESW".IndexOf(s.BossFacing) + 2) % 4];
            for (int k = 0; k < Lanes; k++)
            {
                int x = back == 'W' ? s.DefenderRoom.X : back == 'E' ? s.DefenderRoom.X + Size - 1 : s.DefenderRoom.X + Door + k;
                int y = back == 'N' ? s.DefenderRoom.Y : back == 'S' ? s.DefenderRoom.Y + Size - 1 : s.DefenderRoom.Y + Door + k;
                ground[x, y] = HallTile;
                objects[x, y] = null;
            }
            foreach (string spot in LostHallsPrefabs.BossSpots)
            {
                int at = spot.IndexOf('@'), comma = spot.IndexOf(',', at);
                string name = spot.Substring(0, at);
                int[] q = Turn(int.Parse(spot.Substring(at + 1, comma - at - 1)), int.Parse(spot.Substring(comma + 1)), w, h, turns);
                int x = ox + q[0], y = oy + q[1];
                if (name == Statue) s.Statues.Add(new[] { x, y });
                else if (name == Defender) { s.DefenderX = x; s.DefenderY = y; }
                else if (name == Colossus) { s.ColossusX = x; s.ColossusY = y; }
            }
            foreach (int[] c in SealLayers)
            {
                int[] q = Turn(c[0], c[1], w, h, turns);
                s.BossSeal.Add(new[] { ox + q[0], oy + q[1], c[2], c[3] });
            }
        }

        private static int[] Turn(int x, int y, int w, int h, int n)
        {
            for (int i = 0; i < n; i++)
            {
                int nx = h - 1 - y, ny = x;
                x = nx;
                y = ny;
                int t = w;
                w = h;
                h = t;
            }
            return new[] { x, y };
        }

        public static int[][] SealLayers { get; } = BuildSeal();

        private static int[][] BuildSeal()
        {
            int top = LostHallsPrefabs.BossCellY, lane0 = top + Door, lane1 = top + Door + Lanes - 1;
            Func<int, int, bool> fill = (x, y) => (x >= 1 && x <= Size - 2 && y >= top + 1 && y <= top + Size - 2)
                || (x >= Size - 1 && x <= Pitch && y >= lane0 && y <= lane1);
            Func<int, int, bool> open = (x, y) => x > Pitch || (x <= 0 && y >= lane0 && y <= lane1);
            var list = new List<int[]>();
            for (int x = 0; x <= Pitch; x++)
                for (int y = top; y < top + Size; y++)
                {
                    if (!fill(x, y)) continue;
                    int r = 1;
                    for (bool hit = false; !hit; r++)
                        for (int dx = -r; dx <= r && !hit; dx++)
                            for (int dy = -r; dy <= r && !hit; dy++)
                                hit = !fill(x + dx, y + dy) && !open(x + dx, y + dy);
                    int d = r - 1;
                    list.Add(new[] { x, y, d <= 2 ? 1 : d == 3 ? 2 : 3, x >= Size - 1 ? 1 : 0 });
                }
            return list.ToArray();
        }

        private static string TurnTile(string tile, int n)
        {
            int space = tile.LastIndexOf(' ');
            if (n == 0 || space < 0) return tile;
            string suffix = tile.Substring(space + 1);
            const string ring = "U UR R BR B BL L UL";
            var parts = ring.Split(' ');
            int i = Array.IndexOf(parts, suffix);
            if (i < 0) return tile;
            return tile.Substring(0, space + 1) + parts[(i + 2 * n) % 8];
        }

        private static void Stamp(string[,] ground, string[,] objects, RoomPrefab p, int x0, int y0, int turns)
        {
            for (int y = 0; y < p.Height; y++)
                for (int x = 0; x < p.Width; x++)
                {
                    string[] cell = p.Cell(x, y).Split('|');
                    if (cell[0].Length == 0 && cell[1].Length == 0) continue;
                    int tx = x0 + x, ty = y0 + y;
                    if (tx < 0 || ty < 0 || tx >= Width || ty >= Height) continue;
                    ground[tx, ty] = cell[0].Length > 0 ? cell[0] : null;
                    objects[tx, ty] = cell[1].Length > 0 ? cell[1] : null;
                }
        }

        public static bool Walkable(string ground)
        {
            return ground != null && ground != UnderWall && !ground.StartsWith("LH Hole") && !ground.Contains("NoWalk");
        }

        private static int[] FreeFloor(string[,] ground, string[,] objects, Room r, int x, int y)
        {
            for (int d = 0; d < 9; d++)
                for (int dy = -d; dy <= d; dy++)
                    for (int dx = -d; dx <= d; dx++)
                    {
                        int px = x + dx, py = y + dy;
                        if (px <= r.X || py <= r.Y || px >= r.X + Size - 1 || py >= r.Y + Size - 1) continue;
                        if (Walkable(ground[px, py]) && objects[px, py] == null) return new[] { px, py };
                    }
            return null;
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
