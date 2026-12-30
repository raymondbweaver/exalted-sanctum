using System;
using System.Collections.Generic;
using System.Globalization;
using ExaltedSanctum.Protocol;

namespace wServer.realm.worlds
{
    public static class ToxicSewersMapGenerator
    {
        public const int Width = 512, Height = 512, Margin = 2;
        public const int MinRoute = 13, MaxRoute = 17;
        public const int MinSide = 10, MaxSide = 16;
        public const int MaxBranch = 3;
        public const double TreasureChance = 0.25;
        public const double GoldenRatChance = 0.35;
        public const string UnderWall = "Space", Wall = "DS Wall";
        public const string GateLeft = "DS Wall Gate Left", GateMiddle = "DS Wall Gate Middle", GateRight = "DS Wall Gate Right";
        public const string Boss = "DS Gulpord the Slime God", Treasure = "DS Master Rat", GoldenRat = "DS Golden Rat";

        public sealed class Placed
        {
            public string Name;
            public float X, Y;
        }

        public sealed class Summary
        {
            public int Pieces, RoutePieces, Doorways, Passages;
            public int SpawnX, SpawnY, BossX, BossY;
            public bool HasTreasure;
            public int TreasureX, TreasureY;
            public bool HasGoldenRat;
            public float GoldenRatX, GoldenRatY;
            public List<int[]> RouteSpots { get; } = new List<int[]>();
            public List<int[]> PieceSpots { get; } = new List<int[]>();
            public List<Placed> Objects { get; } = new List<Placed>();
            public Dictionary<string, int> Kinds { get; } = new Dictionary<string, int>();
            public List<string> PieceNames { get; } = new List<string>();
        }

        private sealed class Door
        {
            public char Side;
            public int First, Width, Depth;
            public bool Gate;
        }

        private sealed class Piece
        {
            public SewerPrefab Prefab;
            public int X, Y;
            public bool MirrorX, MirrorY;
            public Door[] Doors;
            public bool[] Used;
            public Piece Parent;
            public int Depth;
            public int W { get { return Prefab.Width; } }
            public int H { get { return Prefab.Height; } }

            public string Cell(int mx, int my)
            {
                int x = mx - X, y = my - Y;
                if (x < 0 || y < 0 || x >= W || y >= H) return "|";
                if (MirrorX) x = W - 1 - x;
                if (MirrorY) y = H - 1 - y;
                return Turn(Prefab.Cell(x, y), MirrorX, MirrorY);
            }
        }

        private sealed class Link
        {
            public Piece A, B;
            public int DoorA, DoorB;
        }

        private sealed class Layout
        {
            public readonly List<Piece> Pieces = new List<Piece>();
            public readonly List<Link> Links = new List<Link>();
            public readonly int[,] Owner = new int[Width, Height];
            public Piece Spawn, Boss, Treasure;
            public readonly List<Piece> Route = new List<Piece>();
        }

        private static string Turn(string cell, bool mx, bool my)
        {
            if (!mx && !my) return cell;
            if (mx)
            {
                if (cell.StartsWith("DS Sludge Tile E|")) cell = "DS Sludge Tile W|" + cell.Substring(17);
                else if (cell.StartsWith("DS Sludge Tile W|")) cell = "DS Sludge Tile E|" + cell.Substring(17);
            }
            if (my)
            {
                if (cell.StartsWith("DS Sludge Tile N|")) cell = "DS Sludge Tile S|" + cell.Substring(17);
                else if (cell.StartsWith("DS Sludge Tile S|")) cell = "DS Sludge Tile N|" + cell.Substring(17);
            }
            if (mx != my)
            {
                if (cell.EndsWith("|" + GateLeft)) cell = cell.Substring(0, cell.Length - GateLeft.Length) + GateRight;
                else if (cell.EndsWith("|" + GateRight)) cell = cell.Substring(0, cell.Length - GateRight.Length) + GateLeft;
            }
            return cell;
        }

        private static Door[] DoorsOf(SewerPrefab p, bool mx, bool my)
        {
            var doors = new Door[p.Doors.Length];
            for (int i = 0; i < doors.Length; i++)
            {
                string s = p.Doors[i];
                string[] f = s.Substring(1).TrimEnd('g').Split(':');
                var d = new Door { Side = s[0], First = int.Parse(f[0]), Width = int.Parse(f[1]), Depth = int.Parse(f[2]), Gate = s.EndsWith("g") };
                bool across = d.Side == 'N' || d.Side == 'S';
                if (mx)
                {
                    if (across) d.First = p.Width - d.First - d.Width;
                    else { d.Depth = p.Width - 1 - d.Depth; d.Side = d.Side == 'W' ? 'E' : 'W'; }
                }
                if (my)
                {
                    if (!across) d.First = p.Height - d.First - d.Width;
                    else { d.Depth = p.Height - 1 - d.Depth; d.Side = d.Side == 'N' ? 'S' : 'N'; }
                }
                doors[i] = d;
            }
            return doors;
        }

        private static char Opposite(char side)
        {
            return side == 'N' ? 'S' : side == 'S' ? 'N' : side == 'W' ? 'E' : 'W';
        }

        private static int[] Outward(char side)
        {
            return side == 'N' ? new[] { 0, -1 } : side == 'S' ? new[] { 0, 1 } : side == 'W' ? new[] { -1, 0 } : new[] { 1, 0 };
        }

        private static int[] DoorTile(Door d, int i)
        {
            return d.Side == 'N' || d.Side == 'S' ? new[] { d.First + i, d.Depth } : new[] { d.Depth, d.First + i };
        }

        private static Piece Place(SewerPrefab prefab, int x, int y, bool mx, bool my)
        {
            var piece = new Piece { Prefab = prefab, X = x, Y = y, MirrorX = mx, MirrorY = my, Doors = DoorsOf(prefab, mx, my) };
            foreach (var d in piece.Doors)
            {
                if (d.Side == 'N' || d.Side == 'S') { d.First += x; d.Depth += y; }
                else { d.First += y; d.Depth += x; }
            }
            piece.Used = new bool[piece.Doors.Length];
            return piece;
        }

        private static bool Fits(Layout layout, Piece piece, Door shared)
        {
            if (piece.X < Margin || piece.Y < Margin || piece.X + piece.W > Width - Margin || piece.Y + piece.H > Height - Margin)
                return false;
            for (int y = piece.Y; y < piece.Y + piece.H; y++)
                for (int x = piece.X; x < piece.X + piece.W; x++)
                {
                    if (layout.Owner[x, y] == 0 || piece.Cell(x, y) == "|") continue;
                    if (shared != null)
                    {
                        bool across = shared.Side == 'N' || shared.Side == 'S';
                        int along = across ? x : y, row = across ? y : x;
                        if (row == shared.Depth && along >= shared.First - 1 && along <= shared.First + shared.Width) continue;
                    }
                    return false;
                }
            return true;
        }

        private static void Claim(Layout layout, Piece piece)
        {
            layout.Pieces.Add(piece);
            int id = layout.Pieces.Count;
            for (int y = piece.Y; y < piece.Y + piece.H; y++)
                for (int x = piece.X; x < piece.X + piece.W; x++)
                    if (piece.Cell(x, y) != "|" && layout.Owner[x, y] == 0) layout.Owner[x, y] = id;
        }

        private static int UsableDoors(SewerPrefab p)
        {
            return p.Doors.Length;
        }

        private static Piece Attach(Layout layout, Piece from, int fromDoor, List<SewerPrefab> bag, SewerPrefab[] all, Func<SewerPrefab, bool> ok,
            Random random)
        {
            var free = new List<int>();
            for (int i = 0; i < from.Doors.Length; i++)
                if (!from.Used[i] && (fromDoor < 0 || i == fromDoor)) free.Add(i);
            if (free.Count == 0) return null;
            for (int tries = 0; tries < 40; tries++)
            {
                int fi = free[random.Next(free.Count)];
                Door fd = from.Doors[fi];
                if (bag.Count == 0) bag.AddRange(all);
                var prefab = bag[random.Next(bag.Count)];
                if (!ok(prefab)) { bag.Remove(prefab); continue; }
                bool mx = random.Next(2) == 0, my = random.Next(2) == 0;
                Door[] local = DoorsOf(prefab, mx, my);
                var order = new List<int>();
                for (int i = 0; i < local.Length; i++)
                    if (local[i].Side == Opposite(fd.Side) && local[i].Width == fd.Width) order.Add(i);
                if (order.Count == 0) continue;
                int ci = order[random.Next(order.Count)];
                Door cd = local[ci];
                int x, y;
                if (fd.Side == 'N' || fd.Side == 'S') { x = fd.First - cd.First; y = fd.Depth - cd.Depth; }
                else { y = fd.First - cd.First; x = fd.Depth - cd.Depth; }
                Piece piece = Place(prefab, x, y, mx, my);
                if (!Fits(layout, piece, fd)) continue;
                Claim(layout, piece);
                from.Used[fi] = true;
                piece.Used[ci] = true;
                piece.Parent = from;
                piece.Depth = from.Depth;
                layout.Links.Add(new Link { A = from, DoorA = fi, B = piece, DoorB = ci });
                bag.Remove(prefab);
                return piece;
            }
            return null;
        }

        private static SewerPrefab[] OfKind(string kind)
        {
            return Array.FindAll(ToxicSewersPrefabs.All, p => p.Kind == kind);
        }

        private static readonly SewerPrefab[] Spawns = OfKind("Spawn"), Bosses = OfKind("Boss"), Treasures = OfKind("Treasure");
        private static readonly SewerPrefab[] Rooms = Array.FindAll(ToxicSewersPrefabs.All, p => p.Kind == "Room" || p.Kind == "Passage");

        internal static readonly int[] Failures = new int[3];

        private static Layout Build(Random random)
        {
            var layout = new Layout();
            var spawnPrefab = Spawns[random.Next(Spawns.Length)];
            bool smx = random.Next(2) == 0, smy = random.Next(2) == 0;
            Piece spawn = Place(spawnPrefab, Width / 2 - spawnPrefab.Width / 2, Height / 2 - spawnPrefab.Height / 2, smx, smy);
            Claim(layout, spawn);
            layout.Spawn = spawn;
            layout.Route.Add(spawn);

            var bag = new List<SewerPrefab>(Rooms);
            int route = random.Next(MinRoute, MaxRoute + 1);
            Piece at = spawn;
            for (int i = 0; i < route; i++)
            {
                Piece next = Attach(layout, at, -1, bag, Rooms, p => UsableDoors(p) >= 2, random);
                if (next == null) { Failures[0]++; return null; }
                layout.Route.Add(next);
                at = next;
            }
            Piece boss = null;
            for (int tries = 0; tries < 6 && boss == null; tries++)
                boss = Attach(layout, at, -1, new List<SewerPrefab>(Bosses), Bosses, p => true, random);
            if (boss == null) { Failures[1]++; return null; }
            layout.Boss = boss;
            layout.Route.Add(boss);

            int side = random.Next(MinSide, MaxSide + 1);
            var growFrom = new List<Piece>(layout.Route.GetRange(1, layout.Route.Count - 2));
            for (int tries = 0; tries < 600 && side > 0; tries++)
            {
                Piece from = growFrom[random.Next(growFrom.Count)];
                if (from.Depth >= MaxBranch) continue;
                Piece piece = Attach(layout, from, -1, bag, Rooms, p => p.Kind != "Passage", random);
                if (piece == null) continue;
                piece.Depth = from.Depth + 1;
                growFrom.Add(piece);
                side--;
            }
            if (side > 0) { Failures[2]++; return null; }

            if (random.NextDouble() < TreasureChance)
            {
                var hosts = growFrom.FindAll(p => Array.Exists(p.Doors, d => d.Width == 11));
                for (int tries = 0; tries < 60 && layout.Treasure == null; tries++)
                {
                    Piece from = hosts[random.Next(hosts.Count)];
                    layout.Treasure = Attach(layout, from, -1, new List<SewerPrefab>(Treasures), Treasures, p => true, random);
                }
            }
            return layout;
        }

        public static JmMap Generate(int seed, out Summary summary)
        {
            for (int attempt = 0; attempt < 400; attempt++)
            {
                var random = new Random(unchecked(seed + attempt * 7919));
                Layout layout = Build(random);
                if (layout != null) return Paint(layout, random, out summary);
            }
            throw new InvalidOperationException("The Toxic Sewers found no layout for seed " + seed + " (stuck on the way " + Failures[0] +
                ", no room for Gulpord " + Failures[1] + ", too few branches " + Failures[2] + ").");
        }

        private static void Set(string[,] ground, string[,] objects, int x, int y, string cell)
        {
            int bar = cell.IndexOf('|');
            string g = cell.Substring(0, bar), o = cell.Substring(bar + 1);
            ground[x, y] = g.Length > 0 ? g : null;
            objects[x, y] = o.Length > 0 ? o : null;
        }

        private static JmMap Paint(Layout layout, Random random, out Summary summary)
        {
            var ground = new string[Width, Height];
            var objects = new string[Width, Height];
            summary = new Summary { Pieces = layout.Pieces.Count, Doorways = layout.Links.Count, RoutePieces = layout.Route.Count };
            foreach (Piece piece in layout.Pieces)
                for (int y = piece.Y; y < piece.Y + piece.H; y++)
                    for (int x = piece.X; x < piece.X + piece.W; x++)
                    {
                        string cell = piece.Cell(x, y);
                        if (cell == "|") continue;
                        if (ground[x, y] != null || objects[x, y] != null) continue;
                        Set(ground, objects, x, y, cell);
                    }

            OpenDoorways(layout, ground, objects);
            WallUpDoorways(layout, ground, objects);
            ListObjects(layout, ground, objects, summary);
            foreach (Piece piece in layout.Route) summary.RouteSpots.Add(FloorSpot(piece, ground, objects));

            Func<Piece, int[]> spotOf = p => new[]
            {
                p.X + (p.MirrorX ? p.W - 1 - p.Prefab.SpotX : p.Prefab.SpotX), p.Y + (p.MirrorY ? p.H - 1 - p.Prefab.SpotY : p.Prefab.SpotY)
            };
            int[] s = spotOf(layout.Spawn), b = spotOf(layout.Boss);
            summary.SpawnX = s[0];
            summary.SpawnY = s[1];
            summary.BossX = b[0];
            summary.BossY = b[1];
            if (layout.Treasure != null)
            {
                int[] t = spotOf(layout.Treasure);
                summary.HasTreasure = true;
                summary.TreasureX = t[0];
                summary.TreasureY = t[1];
            }
            PlaceGoldenRat(layout, ground, objects, random, summary);

            var map = new JmMap(Width, Height);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int index = map.Index(x, y);
                    map.Ground[index] = ground[x, y];
                    map.Object[index] = objects[x, y];
                }
            int spawnIndex = map.Index(s[0], s[1]);
            map.Object[spawnIndex] = "Portal of Cowardice";
            map.Region[spawnIndex] = "Spawn";
            return map;
        }

        private static void OpenDoorways(Layout layout, string[,] ground, string[,] objects)
        {
            foreach (Link link in layout.Links)
            {
                Door da = link.A.Doors[link.DoorA], db = link.B.Doors[link.DoorB];
                for (int i = 0; i < db.Width; i++)
                {
                    int[] t = DoorTile(db, i);
                    string cell;
                    if (!db.Gate) cell = link.B.Cell(t[0], t[1]);
                    else if (!da.Gate) cell = link.A.Cell(t[0], t[1]);
                    else
                    {
                        int[] o = Outward(db.Side);
                        cell = link.B.Cell(t[0] - o[0], t[1] - o[1]);
                        string obj = cell.Substring(cell.IndexOf('|') + 1);
                        if (!obj.StartsWith("DS Floor Grate")) cell = cell.Substring(0, cell.IndexOf('|') + 1);
                    }
                    Set(ground, objects, t[0], t[1], cell);
                }
            }
        }

        private static void WallUpDoorways(Layout layout, string[,] ground, string[,] objects)
        {
            foreach (Piece piece in layout.Pieces)
                for (int di = 0; di < piece.Doors.Length; di++)
                {
                    Door d = piece.Doors[di];
                    if (piece.Used[di] || d.Gate) continue;
                    int[] o = Outward(d.Side);
                    var sludge = new bool[d.Width];
                    for (int i = 0; i < d.Width; i++)
                    {
                        int[] t = DoorTile(d, i);
                        string inside = piece.Cell(t[0] - o[0], t[1] - o[1]);
                        sludge[i] = d.Width > 3 && inside.StartsWith("DS Sludge");
                    }
                    for (int i = 0; i < d.Width; i++)
                    {
                        int[] t = DoorTile(d, i);
                        string obj = Wall;
                        if (sludge[i])
                        {
                            bool first = i == 0 || !sludge[i - 1], last = i == d.Width - 1 || !sludge[i + 1];
                            bool rightFirst = d.Side == 'N' || d.Side == 'E';
                            obj = first && !last ? (rightFirst ? GateRight : GateLeft)
                                : last && !first ? (rightFirst ? GateLeft : GateRight) : GateMiddle;
                        }
                        ground[t[0], t[1]] = UnderWall;
                        objects[t[0], t[1]] = obj;
                    }
                }
        }

        private static void ListObjects(Layout layout, string[,] ground, string[,] objects, Summary summary)
        {
            foreach (Piece piece in layout.Pieces)
            {
                int[] spot = FloorSpot(piece, ground, objects);
                summary.PieceSpots.Add(spot);
                summary.PieceNames.Add(piece.Prefab.Name + (piece.MirrorX ? "x" : "") + (piece.MirrorY ? "y" : ""));
                if (piece.Prefab.Kind == "Passage") summary.Passages++;
                if (piece == layout.Spawn || piece == layout.Boss) continue;
                foreach (string o in piece.Prefab.Objects)
                {
                    int at = o.LastIndexOf('@');
                    string name = o.Substring(0, at);
                    string[] xy = o.Substring(at + 1).Split(',');
                    float lx = float.Parse(xy[0], CultureInfo.InvariantCulture), ly = float.Parse(xy[1], CultureInfo.InvariantCulture);
                    if (piece.MirrorX) lx = Mirror(lx, piece.W);
                    if (piece.MirrorY) ly = Mirror(ly, piece.H);
                    summary.Objects.Add(new Placed { Name = name, X = piece.X + lx, Y = piece.Y + ly });
                    int n;
                    summary.Kinds.TryGetValue(name, out n);
                    summary.Kinds[name] = n + 1;
                }
            }
            foreach (string o in layout.Boss.Prefab.Objects)
            {
                int at = o.LastIndexOf('@');
                if (o.StartsWith("DS Natural Slime God@")) continue;
                string[] xy = o.Substring(at + 1).Split(',');
                float lx = float.Parse(xy[0], CultureInfo.InvariantCulture), ly = float.Parse(xy[1], CultureInfo.InvariantCulture);
                if (layout.Boss.MirrorX) lx = Mirror(lx, layout.Boss.W);
                if (layout.Boss.MirrorY) ly = Mirror(ly, layout.Boss.H);
                summary.Objects.Add(new Placed { Name = o.Substring(0, at), X = layout.Boss.X + lx, Y = layout.Boss.Y + ly });
            }
        }

        private static void PlaceGoldenRat(Layout layout, string[,] ground, string[,] objects, Random random, Summary summary)
        {
            if (random.NextDouble() < GoldenRatChance)
            {
                var rooms = layout.Pieces.FindAll(p => p.Prefab.Kind == "Room");
                if (rooms.Count > 0)
                {
                    int[] g = FloorSpot(rooms[random.Next(rooms.Count)], ground, objects);
                    summary.HasGoldenRat = true;
                    summary.GoldenRatX = g[0] + 0.5f;
                    summary.GoldenRatY = g[1] + 0.5f;
                }
            }
        }

        private static float Mirror(float v, int size)
        {
            int tile = (int)Math.Floor(v);
            float frac = v - tile;
            return size - 1 - tile + (frac == 0 ? 0.5f : 1 - frac);
        }

        private static int[] FloorSpot(Piece piece, string[,] ground, string[,] objects)
        {
            int cx = piece.X + piece.W / 2, cy = piece.Y + piece.H / 2;
            int[] best = null;
            int bestD = int.MaxValue;
            for (int y = piece.Y; y < piece.Y + piece.H; y++)
                for (int x = piece.X; x < piece.X + piece.W; x++)
                {
                    if (piece.Cell(x, y) == "|" || ground[x, y] == null || ground[x, y] == UnderWall || objects[x, y] != null) continue;
                    int d = (x - cx) * (x - cx) + (y - cy) * (y - cy) + (ground[x, y] == "DS Floor Tile" ? 0 : 400);
                    if (d < bestD) { bestD = d; best = new[] { x, y }; }
                }
            return best ?? new[] { cx, cy };
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
