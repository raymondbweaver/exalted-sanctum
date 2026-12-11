using System;
using wServer.realm;

namespace wServer.logic.behaviors
{
    internal static class ChaseCrowd
    {
        public const float Space = Wander.Crowd;
        private const float Diag = 0.70710678f;
        private const float Reach = 3f;

        public static bool Clear(Entity host, float step, long now, ref float dx, ref float dy)
        {
            var enemies = host.Owner?.EnemiesCollision;
            float x = host.X, y = host.Y;
            bool clear = enemies == null || !Taken(enemies, x + dx*step, y + dy*step, host, now);
            if (!clear)
            {
                float side = (host.Id & 1) == 0 ? 1f : -1f;
                for (int i = 0; i < 4 && !clear; i++)
                {
                    float s = (i & 1) == 0 ? side : -side, rx, ry;
                    if (i < 2) { rx = (dx - s*dy)*Diag; ry = (s*dx + dy)*Diag; }
                    else { rx = -s*dy; ry = s*dx; }
                    if (!Taken(enemies, x + rx*step, y + ry*step, host, now)) { dx = rx; dy = ry; clear = true; }
                }
            }
            host.AimX = clear ? x + dx*step : x;
            host.AimY = clear ? y + dy*step : y;
            host.AimAt = now;
            return clear;
        }

        private static bool Taken(CollisionMap<Entity> map, float x, float y, Entity host, long now)
        {
            const int size = CollisionMap<Entity>.CHUNK_SIZE;
            float far = Space + Reach, sq = Space*Space;
            int xl = Math.Max(0, (int) (x - far)/size), xh = Math.Min(map.ChunksWide - 1, (int) (x + far)/size);
            int yl = Math.Max(0, (int) (y - far)/size), yh = Math.Min(map.ChunksHigh - 1, (int) (y + far)/size);
            for (int cy = yl; cy <= yh; cy++)
                for (int cx = xl; cx <= xh; cx++)
                    for (var node = map.Chunk(cx, cy); node != null; node = node.Next)
                    {
                        var e = node.Parent as Entity;
                        if (e == null || ReferenceEquals(e, host)) continue;
                        float ex = e.X - x, ey = e.Y - y;
                        if (ex*ex + ey*ey < sq) return true;
                        if (now - e.AimAt >= LogicTicker.ExaltTickMs) continue;
                        ex = e.AimX - x; ey = e.AimY - y;
                        if (ex*ex + ey*ey < sq) return true;
                    }
            return false;
        }
    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
