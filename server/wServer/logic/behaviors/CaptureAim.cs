using System;
using wServer.realm;

namespace wServer.logic.behaviors
{
    internal static class CaptureAim
    {
        private const int StepMs = 200;

        public const int LeadMs = 400;

        public static double Ahead(Position from, Entity target, int leadMs)
        {
            double x = target.X, y = target.Y;
            Lead(target, leadMs, ref x, ref y);
            return Math.Atan2(y - from.Y, x - from.X);
        }

        public static void Lead(Entity target, double leadMs, ref double x, ref double y)
        {
            Position? was = leadMs > 0 ? target.TryGetHistory(StepMs) : null;
            if (was == null) return;
            x += (target.X - was.Value.X) * leadMs / StepMs;
            y += (target.Y - was.Value.Y) * leadMs / StepMs;
        }

        public static double Behind(Entity host, Entity target, int agoMs)
        {
            Position at = (agoMs > 0 ? target.TryGetHistory(agoMs) : null) ?? new Position { X = target.X, Y = target.Y };
            return Math.Atan2(at.Y - host.Y, at.X - host.X);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
