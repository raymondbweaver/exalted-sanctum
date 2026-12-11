using System;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.behaviors
{
    internal static class ShotStart
    {
        public static bool Deferred(Entity host, ProjectileDesc desc)
        {
            return desc != null && desc.AfterMove && host is Enemy;
        }

        public static bool Deferred(Entity host, ProjectileDesc desc, int count, double gap)
        {
            return desc != null && host is Enemy && desc.StartsAfterMove(count, gap);
        }

        public static void Fire(Entity host, ProjectileDesc desc, int count, double gap, Action<Position> fire)
        {
            var enemy = host as Enemy;
            if (Deferred(host, desc, count, gap))
                enemy.AfterMove(() => fire(new Position { X = host.X, Y = host.Y }));
            else
                fire(host.ShotOrigin);
        }

        public static void Fire(Entity host, ProjectileDesc desc, Action<Position> fire)
        {
            var enemy = host as Enemy;
            if (Deferred(host, desc))
                enemy.AfterMove(() => fire(new Position { X = host.X, Y = host.Y }));
            else
                fire(host.ShotOrigin);
        }

        public static void Fire(Entity host, ProjectileDesc desc, double x, double y, Action<Position> fire)
        {
            if (Math.Abs((float)x - host.X) < 1e-4f && Math.Abs((float)y - host.Y) < 1e-4f) Fire(host, desc, fire);
            else fire(new Position { X = (float)x, Y = (float)y });
        }

        public static void FireOffset(Entity host, ProjectileDesc desc, double dx, double dy, Action<Position> fire)
        {
            Fire(host, desc, p => fire(new Position { X = p.X + (float)dx, Y = p.Y + (float)dy }));
        }
    }
}
// Last modified by raymond at 11:23 AM EST December 11th, 2026
