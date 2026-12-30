using System;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.behaviors
{
    internal static class Steps
    {
        internal static bool To(Entity e, double x, double y, double speed, int ms) { return By(e, x, y, speed * ms / 1000.0); }

        internal static bool By(Entity e, double x, double y, double tiles)
        {
            if (e == null) return true;
            double dx = x - e.X, dy = y - e.Y, left = Math.Sqrt(dx * dx + dy * dy);
            if (left < 1e-4) return true;
            if (left <= tiles) e.Move((float) x, (float) y);
            else e.Move((float) (e.X + dx / left * tiles), (float) (e.Y + dy / left * tiles));
            e.UpdateCount++;
            return left <= tiles;
        }

        internal static void Toward(Entity host, RealmTime time, double x, double y, double speed)
        {
            double dx = x - host.X, dy = y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            double step = speed * time.thisTickTimes / 1000.0;
            if (d < 0.01) return;
            if (d <= step) host.ValidateAndMove((float) x, (float) y);
            else host.ValidateAndMove((float) (host.X + dx / d * step), (float) (host.Y + dy / d * step));
            host.UpdateCount++;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
