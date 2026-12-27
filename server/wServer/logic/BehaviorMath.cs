using System;
using System.Collections.Generic;

namespace wServer.logic
{
    public static class BehaviorMath
    {
        public static int ScaledMaxHp(int baseHp, double share, int players)
        {
            return (int)Math.Floor(baseHp * (1 + share * (Math.Max(1, players) - 1)) + 0.5);
        }

        public static int EncounterMaxHp(int baseHp, int steps, bool helper)
        {
            steps = Math.Max(0, steps);
            int first = Math.Min(steps, 11);
            long halves = 330L * first + 250L * (steps - first);
            return (int)((long)baseHp * (2000 + (helper ? halves : 2 * halves)) / 2000);
        }

        public static int InvincibleMaxHp(bool dpsDummy, int dummyHp)
        {
            return dpsDummy ? dummyHp : 100;
        }

        public static float Vary(float value, float variance, double roll)
        {
            return value + variance * (float)(roll * 2 - 1);
        }

        public static int ChargeMs(float dist, float tilesPerSec, int cooldownMs)
        {
            float toTargetMs = dist / tilesPerSec * 1000;
            return toTargetMs < cooldownMs ? (int)toTargetMs : cooldownMs;
        }

        public static HashSet<int> KnifeGaps(int half, HashSet<int> previous, Random rand)
        {
            for (int attempt = 0; attempt < 50; attempt++)
            {
                var open = new HashSet<int>();
                bool ok = true;
                for (int n = 0; n < 2 && ok; n++)
                {
                    int width = 2 + rand.Next(2);
                    var starts = KnifeStarts(half, width, open, previous);
                    if (starts.Count == 0) starts = KnifeStarts(half, width = 5 - width, open, previous);
                    if (starts.Count == 0) { ok = false; break; }
                    int start = starts[rand.Next(starts.Count)];
                    for (int x = start; x < start + width; x++) open.Add(x);
                }
                if (ok) return open;
            }
            return previous == null ? new HashSet<int>() : KnifeGaps(half, null, rand);
        }

        private static List<int> KnifeStarts(int half, int width, HashSet<int> open, HashSet<int> previous)
        {
            var starts = new List<int>();
            for (int start = -half; start + width <= half + 1; start++)
            {
                bool clear = true;
                for (int x = start - 1; x <= start + width && clear; x++)
                    clear = !open.Contains(x) && (previous == null || !previous.Contains(x));
                if (clear) starts.Add(start);
            }
            return starts;
        }

        public static void OrbitStep(float hx, float hy, float cx, float cy, float radius, float tilesPerSec, int ms, bool reverse,
            double jitterX, double jitterY, out float dx, out float dy)
        {
            double angle = Math.Abs(hx - cx) < 1e-6f && Math.Abs(hy - cy) < 1e-6f ? Math.Atan2(jitterY, jitterX) : Math.Atan2(hy - cy, hx - cx);
            angle += (reverse ? -1 : 1) * tilesPerSec / radius * (ms / 1000f);
            double tx = cx + Math.Cos(angle) * radius - hx, ty = cy + Math.Sin(angle) * radius - hy;
            double len = Math.Sqrt(tx * tx + ty * ty);
            float step = tilesPerSec * (ms / 1000f);
            dx = len > 0 ? (float)(tx / len * step) : 0;
            dy = len > 0 ? (float)(ty / len * step) : 0;
        }

        public static void OrbitTangent(float hx, float hy, float cx, float cy, float step, bool reverse, out float dx, out float dy)
        {
            double rx = hx - cx, ry = hy - cy, len = Math.Sqrt(rx * rx + ry * ry);
            if (len <= 0) { dx = dy = 0; return; }
            double s = (reverse ? -1 : 1) * step / len;
            dx = (float)(-ry * s);
            dy = (float)(rx * s);
        }

        public enum SwirlAct { Circle, Acquire }

        public const int SwirlWait = 5000;

        public static SwirlAct SwirlTick(ref int remaining, ref bool acquired, int ms, int period, bool targeted, Func<bool> inRange, Func<bool> near)
        {
            remaining -= ms;
            if (!acquired && remaining <= 0 && targeted)
            {
                remaining = 0;
                return SwirlAct.Acquire;
            }
            if (remaining <= 0 || (remaining - period > 200 && near()))
            {
                if (targeted)
                {
                    acquired = false;
                    remaining = inRange() ? 0 : SwirlWait;
                }
                else
                    remaining = SwirlWait;
            }
            return SwirlAct.Circle;
        }

        public static void SwirlAcquired(ref int remaining, ref bool acquired, int period)
        {
            remaining = period;
            acquired = true;
        }

        public static bool Outranks(double distSqA, int idA, double distSqB, int idB)
        {
            return distSqA < distSqB || distSqA.CompareTo(distSqB) == 0 && idA < idB;
        }

        public static bool TimerDue(ref int remain, int ms)
        {
            remain -= ms;
            return remain <= 0;
        }

        public static bool Repick(long now, long pickedAt, int holdMs)
        {
            return now - pickedAt >= holdMs;
        }

        public static bool ChaseStep(float hx, float hy, float tx, float ty, float range, out float dx, out float dy)
        {
            dx = tx - hx;
            dy = ty - hy;
            float d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d <= range || d < 1e-4f) { dx = dy = 0; return false; }
            dx /= d;
            dy /= d;
            return true;
        }

        public static bool SequenceAdvances(ref int dwell, ref bool finished, int ms, bool childFinished, int floorMs)
        {
            dwell += ms;
            if (childFinished) finished = true;
            if (!finished || dwell < floorMs) return false;
            dwell = 0;
            finished = false;
            return true;
        }

        public static float SweepHit(float x0, float y0, float dx, float dy, float step, float ex, float ey, float radius)
        {
            float wx = ex - x0, wy = ey - y0;
            float along = wx * dx + wy * dy;
            float off2 = wx * wx + wy * wy - along * along, r2 = radius * radius;
            if (off2 >= r2) return -1;
            float endx = ex - (x0 + dx * step), endy = ey - (y0 + dy * step);
            if (endx * endx + endy * endy >= r2 && (along <= 0 || along > step)) return -1;
            return Math.Max(0f, along - (float)Math.Sqrt(r2 - Math.Max(0f, off2)));
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
