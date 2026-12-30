using System;
using System.Collections.Generic;

namespace wServer.realm.worlds
{
    public static partial class AbyssMapGenerator
    {
        private const int CoolRoomOdds = 7, CoolCorridorOdds = 11;

        private static void Mark(bool[,] cells, Rect area)
        {
            for (int y = area.Y; y < area.Y + area.H; y++)
                for (int x = area.X; x < area.X + area.W; x++)
                    cells[x, y] = true;
        }

        private static void Streaks(Layout layout, bool[,] plain, bool[,] cool, LavaField field, out double spread, out double coherence)
        {
            var angles = new List<double>();
            var scores = new List<double>();
            var lava = new HashSet<int>();
            foreach (Room room in layout.Rooms)
            {
                if (room.Piece != null) continue;
                Rect r = room.Area;
                lava.Clear();
                for (int y = r.Y; y < r.Y + r.H; y++)
                    for (int x = r.X; x < r.X + r.W; x++)
                        if (plain[x, y] && !cool[x, y] && field.IsLava(x, y)) lava.Add(x << 16 | y);
                if (lava.Count < 12) continue;
                double best = -1;
                int bestDeg = 0;
                for (int deg = 0; deg < 180; deg += 5)
                {
                    double ux = Math.Cos(deg * Math.PI / 180), uy = Math.Sin(deg * Math.PI / 180);
                    int hit = 0, tot = 0;
                    foreach (int c in lava)
                        for (int k = 2; k <= 4; k++)
                        {
                            int qx = (c >> 16) + (int)Math.Round(ux * k), qy = (c & 0xffff) + (int)Math.Round(uy * k);
                            if (qx < r.X || qy < r.Y || qx >= r.X + r.W || qy >= r.Y + r.H || !plain[qx, qy]) continue;
                            tot++;
                            if (lava.Contains(qx << 16 | qy)) hit++;
                        }
                    double score = hit / (double)Math.Max(1, tot);
                    if (score > best) { best = score; bestDeg = deg; }
                }
                angles.Add(bestDeg);
                scores.Add(best);
            }
            spread = 0;
            coherence = 1;
            if (angles.Count == 0) return;
            double cx = 0, sy = 0;
            foreach (double a in angles) { cx += Math.Cos(2 * a * Math.PI / 180); sy += Math.Sin(2 * a * Math.PI / 180); }
            double len = Math.Sqrt(cx * cx + sy * sy) / angles.Count;
            spread = len < 1 ? Math.Sqrt(-2 * Math.Log(Math.Max(len, 1e-9))) * 180 / Math.PI / 2 : 0;
            scores.Sort();
            int n = scores.Count;
            coherence = n % 2 == 1 ? scores[n / 2] : (scores[n / 2 - 1] + scores[n / 2]) / 2;
        }

        private static void Fill(string[,] ground, bool[,] plain, Rect area, bool round)
        {
            int cut = area.W / 4;
            for (int y = area.Y; y < area.Y + area.H; y++)
                for (int x = area.X; x < area.X + area.W; x++)
                {
                    if (round && Math.Min(x - area.X, area.X + area.W - 1 - x) + Math.Min(y - area.Y, area.Y + area.H - 1 - y) < cut) continue;
                    ground[x, y] = Volcanic;
                    plain[x, y] = true;
                }
        }

        private sealed class LavaField
        {
            private const double Reach = 420, Step = 0.25;
            private readonly double nx, ny, tx, ty;
            private readonly double[] bendX = new double[2], bendY = new double[2], bendPhase = new double[2], bendSize = new double[2];
            private readonly double wobbleLength, wobblePhase;
            private readonly bool[] lava;
            public readonly double Angle;

            private static readonly int[][] Thickness = { new[] { 1, 22 }, new[] { 2, 37 }, new[] { 3, 20 }, new[] { 4, 11 }, new[] { 5, 4 }, new[] { 6, 2 }, new[] { 7, 1 }, new[] { 8, 2 }, new[] { 10, 1 } };
            private static readonly int[][] Gap = { new[] { 2, 4 }, new[] { 3, 27 }, new[] { 4, 30 }, new[] { 5, 19 }, new[] { 6, 10 }, new[] { 7, 5 }, new[] { 8, 1 }, new[] { 10, 2 }, new[] { 11, 1 } };

            public LavaField(Random random)
            {
                Angle = random.NextDouble() * 180;
                double a = Angle * Math.PI / 180;
                tx = Math.Cos(a);
                ty = Math.Sin(a);
                nx = -ty;
                ny = tx;
                for (int i = 0; i < 2; i++)
                {
                    double b = random.NextDouble() * Math.PI * 2, length = 30 + random.NextDouble() * 30;
                    bendX[i] = Math.Cos(b) * 2 * Math.PI / length;
                    bendY[i] = Math.Sin(b) * 2 * Math.PI / length;
                    bendPhase[i] = random.NextDouble() * Math.PI * 2;
                    bendSize[i] = length * (0.07 + random.NextDouble() * 0.05);
                }
                wobbleLength = 6 + random.NextDouble() * 6;
                wobblePhase = random.NextDouble() * Math.PI * 2;
                lava = new bool[(int)(Reach * 2 / Step)];
                double s = -Reach + random.NextDouble() * 8;
                while (s < Reach)
                {
                    double thick = Thickness[Pick(random, Thickness)][0] + random.NextDouble() * 0.8;
                    for (double u = s; u < s + thick && u < Reach; u += Step) lava[(int)((u + Reach) / Step)] = true;
                    s += thick + Gap[Pick(random, Gap)][0] + 1 + random.NextDouble();
                }
            }

            public bool IsLava(int x, int y)
            {
                double px = x + 0.5, py = y + 0.5;
                double s = px * nx + py * ny, along = px * tx + py * ty;
                for (int i = 0; i < 2; i++) s += bendSize[i] * Math.Sin(px * bendX[i] + py * bendY[i] + bendPhase[i]);
                s += 0.2 * Math.Sin(along * 2 * Math.PI / wobbleLength + wobblePhase);
                int index = (int)((s + Reach) / Step);
                return index >= 0 && index < lava.Length && lava[index];
            }
        }

        private static void CrossCorridor(string[,] ground, Corridor corridor, Random random)
        {
            Rect a = corridor.Area;
            if (corridor.Vertical)
                Walk(ground, a.X + 1 + random.Next(2), a.Y, a.X + 1 + random.Next(2), a.Y + a.H - 1, new Rect(a.X, a.Y, CorridorWidth - 1, a.H), 6, random, true);
            else
                Walk(ground, a.X, a.Y + 1 + random.Next(2), a.X + a.W - 1, a.Y + 1 + random.Next(2), new Rect(a.X, a.Y, a.W, CorridorWidth - 1), 6, random, true);
        }

        private static void CrossRoom(string[,] ground, Room room, Random random)
        {
            Rect a = room.Area;
            int cx = a.X + a.W / 2, cy = a.Y + a.H / 2;
            Rect bounds = room.Kind == RoomKind.Round ? new Rect(a.X + a.W / 4, a.Y + a.H / 4, a.W / 2, a.H / 2) : new Rect(a.X + 1, a.Y + 1, a.W - 3, a.H - 3);
            var doors = room.Entries.ConvertAll(e => new[] { e[0] + e[2], e[1] + e[3] });
            int wx = bounds.X + random.Next(Math.Max(1, bounds.W)), wy = bounds.Y + random.Next(Math.Max(1, bounds.H));
            if (room.Kind == RoomKind.Spawn || doors.Count < 2)
            {
                if (room.Kind == RoomKind.Spawn) { wx = cx; wy = cy; }
                foreach (int[] door in doors)
                    Walk(ground, door[0], door[1], wx, wy, bounds, 2, random);
                return;
            }
            foreach (int[] door in doors)
                Walk(ground, door[0], door[1], wx, wy, bounds, 2, random, false, 1);
            var lava = new List<int[]>();
            for (int y = a.Y; y < a.Y + a.H; y++)
                for (int x = a.X; x < a.X + a.W; x++)
                    if (ground[x, y] == Lava || ground[x, y] == LavaPath) lava.Add(new[] { x, y });
            int want = (int)Math.Round(0.18 * lava.Count);
            for (int tries = 0; want > 0 && tries < lava.Count * 4; tries++)
            {
                int[] c = lava[random.Next(lava.Count)];
                if (ground[c[0], c[1]] != Lava) continue;
                int length = 1 + random.Next(3);
                bool alongX = random.Next(2) == 0;
                for (int s = 0; s < length && want > 0; s++)
                    for (int k = 0; k < 2 && want > 0; k++)
                    {
                        int nx = c[0] + (alongX ? s : k), ny = c[1] + (alongX ? k : s);
                        if (nx >= a.X && ny >= a.Y && nx < a.X + a.W && ny < a.Y + a.H && ground[nx, ny] == Lava)
                        {
                            ground[nx, ny] = LavaPath;
                            want--;
                        }
                    }
            }
        }

        private static void Walk(string[,] ground, int x, int y, int toX, int toY, Rect bounds, int wander, Random random, bool aroundLava = false, int lanes = 2)
        {
            Pave(ground, x, y, Math.Abs(toX - x) >= Math.Abs(toY - y), lanes);
            for (int steps = 0; x != toX || y != toY; steps++)
            {
                int dx = toX - x, dy = toY - y;
                bool mainX = Math.Abs(dx) >= Math.Abs(dy);
                int dodge = 0;
                if (aroundLava && steps < 200 && Math.Max(Math.Abs(dx), Math.Abs(dy)) > Math.Min(Math.Abs(dx), Math.Abs(dy)) + 1)
                {
                    int ax = mainX ? x + Math.Sign(dx) : x, ay = mainX ? y : y + Math.Sign(dy);
                    if (Hot(ground, ax, ay, mainX))
                        foreach (int side in random.Next(2) == 0 ? new[] { -1, 1 } : new[] { 1, -1 })
                        {
                            int sx = mainX ? x : x + side, sy = mainX ? y + side : y;
                            if (sx < bounds.X || sy < bounds.Y || sx >= bounds.X + bounds.W || sy >= bounds.Y + bounds.H) continue;
                            if (!Hot(ground, mainX ? sx + Math.Sign(dx) : sx, mainX ? sy : sy + Math.Sign(dy), mainX)) { dodge = side; break; }
                        }
                }
                if (dodge != 0 || (steps < 200 && random.Next(wander) == 0 && Math.Max(Math.Abs(dx), Math.Abs(dy)) > Math.Min(Math.Abs(dx), Math.Abs(dy)) + 1))
                {
                    int side = dodge != 0 ? dodge : random.Next(2) == 0 ? -1 : 1;
                    int sx = mainX ? x : x + side, sy = mainX ? y + side : y;
                    if (sx >= bounds.X && sy >= bounds.Y && sx < bounds.X + bounds.W && sy < bounds.Y + bounds.H)
                    {
                        x = sx;
                        y = sy;
                        Pave(ground, x, y, !mainX, lanes);
                        continue;
                    }
                }
                bool stepX = dy == 0 || (dx != 0 && random.Next(Math.Abs(dx) + Math.Abs(dy)) < Math.Abs(dx));
                if (stepX) x += Math.Sign(dx);
                else y += Math.Sign(dy);
                Pave(ground, x, y, stepX, lanes);
            }
        }

        private static bool Hot(string[,] ground, int x, int y, bool alongX)
        {
            for (int k = 0; k < 2; k++)
            {
                int px = alongX ? x : x + k, py = alongX ? y + k : y;
                if (px >= 0 && py >= 0 && px < Width && py < Height && ground[px, py] == Lava) return true;
            }
            return false;
        }

        private static void Pave(string[,] ground, int x, int y, bool alongX, int lanes = 2)
        {
            for (int k = 0; k < lanes; k++)
            {
                int px = alongX ? x : x + k, py = alongX ? y + k : y;
                if (ground[px, py] == Lava) ground[px, py] = LavaPath;
            }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
