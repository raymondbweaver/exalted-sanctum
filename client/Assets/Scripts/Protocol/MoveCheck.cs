using System;

namespace ExaltedSanctum.Protocol
{
    public sealed class MoveCheck
    {
        public const float SpeedSlack = 1.02f;
        public const float DistanceSlack = 0.02f;
        public const int SlackRefillMs = 100;
        public const int ClockSlackMs = 1500;

        public interface IMap
        {
            bool Walkable(int x, int y);
            bool FullOccupy(int x, int y);
            float GroundSpeed(int x, int y);
            float PushPerMs(int x, int y);
        }

        public struct Record
        {
            public int Time;
            public float X, Y;
            public Record(int time, float x, float y) { Time = time; X = x; Y = y; }
        }

        public float X, Y;
        public bool HasTime;
        public int Time;
        public long ResetAt;
        private bool anchored;
        private long skew, skewSince;
        private double slackLeft = DistanceSlack;

        public const float MeasureMin = 0.05f;
        public int Steps;
        public float Closest;

        public void Reset(float x, float y, long serverMs)
        {
            X = x; Y = y; HasTime = false; ResetAt = serverMs; slackLeft = DistanceSlack;
        }

        public const float DashLineSlack = 0.15f;
        private bool dashing;
        private float dashX0, dashY0, dashX1, dashY1;
        private long dashUntil;

        public void AllowDash(float x0, float y0, float x1, float y1, long untilMs)
        {
            dashing = true; dashX0 = x0; dashY0 = y0; dashX1 = x1; dashY1 = y1; dashUntil = untilMs;
        }

        public bool Dashing { get { return dashing; } }

        private bool DashStep(Func<int, int, bool> walkable, Func<int, int, bool> full, float x, float y, long serverMs)
        {
            if (!dashing) return false;
            if (serverMs > dashUntil) { dashing = false; return false; }
            float lx = dashX1 - dashX0, ly = dashY1 - dashY0, len2 = lx * lx + ly * ly;
            if (len2 < 1e-6f) return false;
            float along = ((x - dashX0) * lx + (y - dashY0) * ly) / len2, was = ((X - dashX0) * lx + (Y - dashY0) * ly) / len2;
            if (along < was - 0.01f || along > 1.01f) return false;
            if (Dist(x, y, dashX0 + lx * along, dashY0 + ly * along) > DashLineSlack) return false;
            float nx, ny;
            PlayerMove.Move(walkable, full, X, Y, x, y, out nx, out ny);
            if (Math.Abs(nx - x) > 0.05f || Math.Abs(ny - y) > 0.05f) return false;
            if (Dist(x, y, dashX1, dashY1) <= DashLineSlack) dashing = false;
            return true;
        }

        private static float Dist(float ax, float ay, float bx, float by)
        {
            float dx = ax - bx, dy = ay - by;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        public string Check(IMap map, Record[] records, float tilesPerMs, long serverMs)
        {
            return Check(map, records, records.Length, tilesPerMs, serverMs);
        }

        private IMap lastMap;
        private Func<int, int, bool> lastWalkable, lastFull;

        public string Check(IMap map, Record[] records, int count, float tilesPerMs, long serverMs)
        {
            if (!ReferenceEquals(map, lastMap)) { lastMap = map; lastWalkable = map.Walkable; lastFull = map.FullOccupy; }
            Func<int, int, bool> walkable = lastWalkable, full = lastFull;
            for (int k = 0; k < count; k++)
            {
                var r = records[k];
                float x = r.X, y = r.Y;
                if (float.IsNaN(x) || float.IsNaN(y) || float.IsInfinity(x) || float.IsInfinity(y)) return "not a number";
                long s = serverMs - r.Time;
                if (!anchored) { anchored = true; skew = s; skewSince = serverMs; }
                else if (s < skew - ClockSlackMs - (serverMs - skewSince) / 500) return "client clock ahead by " + (skew - s) + " ms";

                int fx = (int)Math.Floor(X), fy = (int)Math.Floor(Y), tx = (int)Math.Floor(x), ty = (int)Math.Floor(y);
                double ms;
                if (HasTime)
                {
                    if (r.Time < Time) return "record time went back";
                    ms = r.Time - Time;
                }
                else ms = Math.Max(0, serverMs - ResetAt) + ClockSlackMs;
                float ground, push;
                LineGround(map, X, Y, x, y, out ground, out push);
                if (tilesPerMs <= 0) push = 0f;
                double walked = (tilesPerMs * ground + push) * ms * SpeedSlack;
                double slack = Math.Min(DistanceSlack, slackLeft + DistanceSlack * ms / SlackRefillMs);
                double allowed = walked + slack;
                double dx = x - X, dy = y - Y, dist = Math.Sqrt(dx * dx + dy * dy);
                if (dist > allowed && DashStep(walkable, full, x, y, serverMs)) { X = x; Y = y; Time = r.Time; HasTime = true; continue; }
                if (dist > allowed) return string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:0.000} tiles in {1} ms, {2:0.000} allowed (ground {3:0.00})", dist, ms, allowed, ground);
                double limit = (tilesPerMs * ground + push) * ms;
                if (HasTime && dist >= MeasureMin && limit > 0)
                {
                    Steps++;
                    Closest = Math.Max(Closest, (float)(dist / limit));
                }
                if (dist > 0)
                {
                    if (!PlayerMove.Valid(walkable, full, fx, fy, x, y)) return string.Format("{0:0.00},{1:0.00} is not a place to stand", x, y);
                    if (Math.Abs(tx - fx) > 1 || Math.Abs(ty - fy) > 1)
                    {
                        float nx, ny;
                        PlayerMove.Move(walkable, full, X, Y, x, y, out nx, out ny);
                        if ((Math.Abs(nx - x) > 0.05f || Math.Abs(ny - y) > 0.05f) && !Joined(walkable, full, fx, fy, tx, ty, allowed + PathSlack))
                            return string.Format("{0:0.00},{1:0.00} is through a wall", x, y);
                    }
                }
                slackLeft = Math.Min(DistanceSlack, allowed - dist);
                X = x; Y = y; Time = r.Time; HasTime = true;
            }
            return null;
        }

        public string Reaches(IMap map, Record r, float tilesPerMs) { return Reaches(map, r, tilesPerMs, Time); }
        public const int ReachBackMs = 500;

        public string Reaches(IMap map, Record r, float tilesPerMs, int stoodUntil)
        {
            if (float.IsNaN(r.X) || float.IsNaN(r.Y) || float.IsInfinity(r.X) || float.IsInfinity(r.Y)) return "not a number";
            if (!HasTime) return "no walk to measure from";
            long ms = r.Time < Time ? (long)Time - r.Time : r.Time > stoodUntil ? (long)r.Time - Math.Max(Time, stoodUntil) : 0;
            if (r.Time < Time && ms > ReachBackMs) return ms + " ms before the walk's last record";
            if (ms > ClockSlackMs) return ms + " ms from the walk";
            float ground, push;
            LineGround(map, X, Y, r.X, r.Y, out ground, out push);
            if (tilesPerMs <= 0) push = 0f;
            double allowed = (tilesPerMs * ground + push) * ms * SpeedSlack + DistanceSlack;
            double dx = r.X - X, dy = r.Y - Y, dist = Math.Sqrt(dx * dx + dy * dy);
            if (dist > allowed) return string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:0.000} tiles from the walk in {1} ms, {2:0.000} allowed", dist, ms, allowed);
            if (dist > 0 && !PlayerMove.Valid(map.Walkable, map.FullOccupy, (int)Math.Floor(X), (int)Math.Floor(Y), r.X, r.Y)) return "not a place to stand";
            return null;
        }

        public const int LineTilesMax = 64;
        private static void LineGround(IMap map, float x0, float y0, float x1, float y1, out float ground, out float push)
        {
            int cx = (int)Math.Floor(x0), cy = (int)Math.Floor(y0), tx = (int)Math.Floor(x1), ty = (int)Math.Floor(y1);
            ground = Math.Max(map.GroundSpeed(cx, cy), map.GroundSpeed(tx, ty));
            push = Math.Max(map.PushPerMs(cx, cy), map.PushPerMs(tx, ty));
            int n = Math.Abs(tx - cx) + Math.Abs(ty - cy);
            if (n < 2 || n > LineTilesMax) return;
            double dx = x1 - x0, dy = y1 - y0;
            int sx = Math.Sign(dx), sy = Math.Sign(dy);
            double nextX = sx == 0 ? double.MaxValue : (sx > 0 ? cx + 1 - x0 : x0 - cx) / Math.Abs(dx);
            double nextY = sy == 0 ? double.MaxValue : (sy > 0 ? cy + 1 - y0 : y0 - cy) / Math.Abs(dy);
            double stepX = sx == 0 ? 0 : 1 / Math.Abs(dx), stepY = sy == 0 ? 0 : 1 / Math.Abs(dy);
            while (n > 0)
            {
                if (nextX < nextY) { cx += sx; nextX += stepX; n--; }
                else if (nextY < nextX) { cy += sy; nextY += stepY; n--; }
                else { cx += sx; cy += sy; nextX += stepX; nextY += stepY; n -= 2; }
                if (n <= 0) break;
                if (!map.Walkable(cx, cy)) continue;
                ground = Math.Max(ground, map.GroundSpeed(cx, cy));
                push = Math.Max(push, map.PushPerMs(cx, cy));
            }
        }

        public const float PathSlack = 1.5f;

        public static bool Joined(Func<int, int, bool> walkable, Func<int, int, bool> full, int fx, int fy, int tx, int ty, double tiles)
        {
            int budget = (int)(tiles * 10);
            int r = (int)Math.Ceiling(tiles) + 1;
            int x0 = Math.Min(fx, tx) - r, y0 = Math.Min(fy, ty) - r, w = Math.Abs(tx - fx) + 2 * r + 1, h = Math.Abs(ty - fy) + 2 * r + 1;
            var cost = new int[w * h];
            var open = new sbyte[w * h];
            for (int i = 0; i < cost.Length; i++) cost[i] = int.MaxValue;
            Func<int, int, bool> isOpen = (x, y) =>
            {
                if (x < x0 || y < y0 || x >= x0 + w || y >= y0 + h) return false;
                int i = (y - y0) * w + (x - x0);
                if (open[i] == 0) open[i] = (sbyte)((x == fx && y == fy) || (walkable(x, y) && !full(x, y)) ? 1 : -1);
                return open[i] > 0;
            };
            Func<int, int, int> least = (x, y) => { int dx = Math.Abs(x - tx), dy = Math.Abs(y - ty); return 10 * Math.Max(dx, dy) + 4 * Math.Min(dx, dy); };
            var buckets = new System.Collections.Generic.List<int>[budget + 15];
            int start = (fy - y0) * w + (fx - x0);
            cost[start] = 0;
            buckets[0] = new System.Collections.Generic.List<int> { start };
            for (int c = 0; c <= budget; c++)
            {
                if (buckets[c] == null) continue;
                foreach (int i in buckets[c])
                {
                    if (cost[i] != c) continue;
                    int x = x0 + i % w, y = y0 + i / w;
                    if (x == tx && y == ty) return true;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            if (dx == 0 && dy == 0) continue;
                            int nx = x + dx, ny = y + dy;
                            if (!isOpen(nx, ny)) continue;
                            if (dx != 0 && dy != 0 && (!isOpen(x + dx, y) || !isOpen(x, y + dy))) continue;
                            int nc = c + (dx != 0 && dy != 0 ? 14 : 10), n = (ny - y0) * w + (nx - x0);
                            if (nc >= cost[n] || nc + least(nx, ny) > budget) continue;
                            cost[n] = nc;
                            (buckets[nc] ?? (buckets[nc] = new System.Collections.Generic.List<int>())).Add(n);
                        }
                }
            }
            return false;
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
