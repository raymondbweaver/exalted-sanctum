using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using db;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    internal sealed class SpecPenLayout
    {
        internal static readonly int[] InnerX = { 374, 412 }, InnerY = { 196, 234, 272 };
        internal const int InnerSize = 33, Slots = 6;
        internal const int X0 = 340, Y0 = 155, X1 = 485, Y1 = 341;
        private const int TopX0 = 371, TopX1 = 410, TopY0 = 158, TopY1 = 195, TopShift = 38;
        internal static readonly int[] TopArena = { 416, 164, 440, 188 }, SideArena = { 452, 200, 476, 224 };
        internal const float ArriveX = 357.5f, ArriveY = 250.5f;

        public int Seed;
        public bool BossSide;
        public int[] Inner = Enumerable.Range(0, Slots).ToArray();
        public int Tries = 1;

        internal static SpecPenLayout FirstRun() => new SpecPenLayout();

        internal static SpecPenLayout SecondRun()
        {
            var l = new SpecPenLayout { BossSide = true };
            l.Inner[2] = 4;
            l.Inner[3] = 0;
            var rest = new Queue<int>(new[] { 1, 2, 3, 5 });
            foreach (int s in new[] { 0, 1, 4, 5 }) l.Inner[s] = rest.Dequeue();
            return l;
        }

        internal static SpecPenLayout Roll(int seed, bool? side = null)
        {
#pragma warning disable S2245
            var r = new Random(seed);
#pragma warning restore S2245
            var l = new SpecPenLayout { Seed = seed, BossSide = r.Next(2) == 1 };
            if (side.HasValue) l.BossSide = side.Value;
            for (int i = Slots - 1; i > 0; i--)
            {
                int j = r.Next(i + 1);
                int t = l.Inner[i]; l.Inner[i] = l.Inner[j]; l.Inner[j] = t;
            }
            return l;
        }

        internal bool Allowed => Inner != null && Inner.Length == Slots && Inner.OrderBy(i => i).SequenceEqual(Enumerable.Range(0, Slots));

        public override string ToString() => "seed=" + Seed + " boss=" + (BossSide ? "side" : "top") + " rooms=" + string.Join(",", Inner) + " tries=" + Tries;

        internal float BossX => BossSide ? 464.5f : 428.5f;
        internal float BossY => BossSide ? 212.5f : 176.5f;
        internal float ReturnX => BossSide ? 464.0f : 428.0f;
        internal float DoorX => BossSide ? 443.5f : 428.5f;
        internal float DoorY => BossSide ? 212.5f : 197.5f;

        private static int SlotOf(float x, float y)
        {
            for (int s = 0; s < Slots; s++)
            {
                int ix = InnerX[s % 2], iy = InnerY[s / 2];
                if (x >= ix && x < ix + InnerSize && y >= iy && y < iy + InnerSize) return s;
            }
            return -1;
        }

        private static bool In(float x, float y, int x0, int y0, int x1, int y1) => x >= x0 && x < x1 && y >= y0 && y < y1;

        private static bool InSide(float x, float y) =>
            In(x, y, SpectralPenitentiaryRooms.SideX, SpectralPenitentiaryRooms.SideY,
               SpectralPenitentiaryRooms.SideX + SpectralPenitentiaryRooms.SideW, SpectralPenitentiaryRooms.SideY + SpectralPenitentiaryRooms.SideH);

        internal IEnumerable<KeyValuePair<float, float>> Places(string name, float x, float y)
        {
            bool sw = name == SpectralPenitentiary.DoorSwitch;
            int s = sw ? -1 : SlotOf(x, y);
            if (s >= 0)
            {
                int t = Array.IndexOf(Inner, s);
                yield return new KeyValuePair<float, float>(x + InnerX[t % 2] - InnerX[s % 2], y + InnerY[t / 2] - InnerY[s / 2]);
                yield break;
            }
            if (BossSide && InSide(x, y)) yield break;
            if (BossSide && In(x, y, TopX0 + TopShift, TopY0, TopX1 + TopShift, TopY1)) yield break;
            yield return new KeyValuePair<float, float>(x, y);
            if (BossSide && In(x, y, TopX0, TopY0, TopX1, TopY1)) yield return new KeyValuePair<float, float>(x + TopShift, y);
        }

        internal SpectralPenitentiary.Spot[] Spots(SpectralPenitentiary.Spot[] captured)
        {
            var list = new List<SpectralPenitentiary.Spot>();
            foreach (var s in captured)
                foreach (var p in Places(s.Name, s.X, s.Y)) list.Add(new SpectralPenitentiary.Spot(s.Name, p.Key, p.Value));
            if (BossSide) list.Add(new SpectralPenitentiary.Spot("SpecPen Hard Minimap Dot", 462.5f, 212.5f));
            return list.ToArray();
        }

        internal sealed class Grid
        {
            public readonly WmapTile[] Tiles = new WmapTile[(X1 - X0) * (Y1 - Y0)];
            public WmapTile Empty;
            public WmapTile this[int x, int y] { get { return Tiles[(x - X0) + (y - Y0) * (X1 - X0)]; } set { Tiles[(x - X0) + (y - Y0) * (X1 - X0)] = value; } }

            public static Grid Of(Wmap map)
            {
                var g = new Grid { Empty = map[0, 0] };
                for (int y = Y0; y < Y1; y++)
                    for (int x = X0; x < X1; x++) g[x, y] = map[x, y];
                return g;
            }

            public Grid Copy()
            {
                var g = new Grid { Empty = Empty };
                Array.Copy(Tiles, g.Tiles, Tiles.Length);
                return g;
            }
        }

        internal Grid Apply(Grid captured, XmlData dat)
        {
            var g = captured.Copy();
            for (int t = 0; t < Slots; t++)
            {
                int s = Inner[t];
                if (s == t) continue;
                for (int dy = 0; dy < InnerSize; dy++)
                    for (int dx = 0; dx < InnerSize; dx++)
                        g[InnerX[t % 2] + dx, InnerY[t / 2] + dy] = captured[InnerX[s % 2] + dx, InnerY[s / 2] + dy];
            }
            if (!BossSide) return g;
            for (int y = TopY0; y < TopY1; y++)
                for (int x = TopX0; x < TopX1; x++) g[x + TopShift, y] = captured[x, y];
            var rows = SpectralPenitentiaryRooms.SideRows;
            for (int dy = 0; dy < SpectralPenitentiaryRooms.SideH; dy++)
                for (int dx = 0; dx < SpectralPenitentiaryRooms.SideW; dx++)
                {
                    var t = captured.Empty;
                    char gk = rows[dy][2 * dx], ok = rows[dy][2 * dx + 1];
                    if (gk != ' ') t.TileId = dat.IdToTileType[SpectralPenitentiaryRooms.SideGrounds[SpectralPenitentiaryRooms.Keys.IndexOf(gk)]];
                    t.ObjType = 0;
                    t.ObjectDesc = null;
                    t.ObjId = 0;
                    t.Name = null;
                    if (ok != '.')
                    {
                        t.ObjType = dat.IdToObjectType[SpectralPenitentiaryRooms.SideObjects[SpectralPenitentiaryRooms.Keys.IndexOf(ok)]];
                        t.ObjectDesc = dat.ObjectDescs[t.ObjType];
                    }
                    g[SpectralPenitentiaryRooms.SideX + dx, SpectralPenitentiaryRooms.SideY + dy] = t;
                }
            return g;
        }

        private static bool Opens(string id) => id != null && (id.EndsWith(" Bs", StringComparison.Ordinal) || id == SpectralPenitentiary.GateHor || id == SpectralPenitentiary.GateVer);

        private static bool Blocks(ObjectDesc od) => Passability.IsWall(od.Class) || od.OccupySquare || od.EnemyOccupySquare || od.FullOccupy;

        internal static bool Walkable(Grid g, XmlData dat, int x, int y)
        {
            if (x < X0 || y < Y0 || x >= X1 || y >= Y1) return false;
            var t = g[x, y];
            TileDesc td;
            if (t.TileId == g.Empty.TileId || !dat.Tiles.TryGetValue(t.TileId, out td) || td == null || td.NoWalk) return false;
            if (t.ObjType == 0) return true;
            ObjectDesc od;
            if (!dat.ObjectDescs.TryGetValue(t.ObjType, out od) || od == null) return true;
            return !Blocks(od) || Opens(od.ObjectId);
        }

        internal static bool[] Reach(Grid g, XmlData dat)
        {
            int w = X1 - X0;
            var seen = new bool[g.Tiles.Length];
            var q = new Queue<int>();
            int sx = (int)ArriveX, sy = (int)ArriveY;
            if (!Walkable(g, dat, sx, sy)) return seen;
            seen[(sx - X0) + (sy - Y0) * w] = true;
            q.Enqueue((sx - X0) + (sy - Y0) * w);
            while (q.Count > 0)
            {
                int i = q.Dequeue(), x = i % w + X0, y = i / w + Y0;
                foreach (var d in new[] { 1, -1, w, -w })
                {
                    int nx = x + (d == 1 ? 1 : d == -1 ? -1 : 0), ny = y + (d == w ? 1 : d == -w ? -1 : 0), n = (nx - X0) + (ny - Y0) * w;
                    if (nx < X0 || ny < Y0 || nx >= X1 || ny >= Y1 || seen[n] || !Walkable(g, dat, nx, ny)) continue;
                    seen[n] = true;
                    q.Enqueue(n);
                }
            }
            return seen;
        }

        private static bool Reached(bool[] seen, float fx, float fy)
        {
            int w = X1 - X0;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int x = (int)fx + dx, y = (int)fy + dy;
                    if (x >= X0 && y >= Y0 && x < X1 && y < Y1 && seen[(x - X0) + (y - Y0) * w]) return true;
                }
            return false;
        }

        internal string Check(Grid captured, SpectralPenitentiary.Spot[] spots, XmlData dat)
        {
            var before = Reach(captured, dat);
            var g = Apply(captured, dat);
            var seen = Reach(g, dat);
            if (!Reached(seen, BossX, BossY)) return "the boss at " + BossX + "," + BossY;
            for (int s = 0; s < Slots; s++)
                if (!Reached(seen, InnerX[s % 2] + 16, InnerY[s / 2] + 16) && Reached(before, InnerX[Inner[s] % 2] + 16, InnerY[Inner[s] / 2] + 16))
                    return "inner room " + s;
            foreach (var sp in spots)
            {
                if (!Reached(before, sp.X, sp.Y)) continue;
                foreach (var p in Places(sp.Name, sp.X, sp.Y))
                    if (!Reached(seen, p.Key, p.Value)) return sp.Name + " at " + p.Key + "," + p.Value;
            }
            return null;
        }

        internal static SpecPenLayout Draw(int seed, Grid captured, SpectralPenitentiary.Spot[] spots, XmlData dat, bool? side = null)
        {
            for (int i = 0; i < 20; i++)
            {
                var l = Roll(seed + i * 7919, side);
                l.Seed = seed;
                l.Tries = i + 1;
                if (l.Check(captured, spots, dat) == null) return l;
            }
            var first = FirstRun();
            first.Seed = seed;
            first.Tries = 21;
            return first;
        }

        internal static int Arenas(Grid g, XmlData dat)
        {
            int n = 0;
            foreach (var a in new[] { TopArena, SideArena })
            {
                bool open = Walkable(g, dat, (a[0] + a[2]) / 2, (a[1] + a[3]) / 2);
                for (int y = a[1]; y <= a[3] && open; y++)
                    for (int x = a[0]; x <= a[2] && open; x++)
                    {
                        ObjectDesc od;
                        var t = g[x, y];
                        if (t.ObjType != 0 && dat.ObjectDescs.TryGetValue(t.ObjType, out od) && od != null && Blocks(od)) open = false;
                    }
                if (open) n++;
            }
            return n;
        }

        internal static bool ArrivalKept(Grid captured, Grid g)
        {
            for (int y = 239; y <= 261; y++)
                for (int x = 346; x <= 368; x++)
                    if (captured[x, y].TileId != g[x, y].TileId || captured[x, y].ObjType != g[x, y].ObjType) return false;
            return true;
        }

        internal string Render(Grid captured, XmlData dat)
        {
            var g = Apply(captured, dat);
            var b = new StringBuilder();
            for (int y = Y0; y < Y1; y++)
            {
                var row = new StringBuilder();
                for (int x = X0; x < X1; x++)
                {
                    var t = g[x, y];
                    TileDesc td;
                    bool ground = t.TileId != g.Empty.TileId && dat.Tiles.TryGetValue(t.TileId, out td) && td != null;
                    ObjectDesc od = null;
                    if (t.ObjType != 0) dat.ObjectDescs.TryGetValue(t.ObjType, out od);
                    char c = !ground ? ' ' : od == null ? '.' : Opens(od.ObjectId) ? 'b' : Blocks(od) ? '#' : '.';
                    if (x == (int)BossX && y == (int)BossY) c = 'Z';
                    if (x == (int)ArriveX && y == (int)ArriveY) c = 'A';
                    int s = SlotOf(x, y);
                    if (s >= 0 && x == InnerX[s % 2] + 16 && y == InnerY[s / 2] + 16) c = (char)('0' + Inner[s]);
                    row.Append(c);
                }
                b.Append(y).Append(' ').Append(row.ToString().TrimEnd()).Append('\n');
            }
            return b.ToString();
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
