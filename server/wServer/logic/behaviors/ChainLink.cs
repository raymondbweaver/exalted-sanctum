using System;
using System.Collections.Generic;
using wServer.realm;

namespace wServer.logic.behaviors
{
    internal sealed class ChainLink
    {
        private Entity last;
        private double lastX, lastY;
        internal double Heading;

        internal static void Join(Entity head, Entity piece, string key)
        {
            object o;
            var chain = head.StateStorage.TryGetValue(key + "Chain", out o) ? o as List<Entity> : null;
            if (chain == null)
            {
                chain = new List<Entity> { head };
                head.StateStorage[key + "Chain"] = chain;
            }
            chain.Add(piece);
            piece.StateStorage[key + "Chain"] = chain;
        }

        internal static Entity Ahead(Entity host, string key)
        {
            object o;
            var chain = host.StateStorage.TryGetValue(key + "Chain", out o) ? o as List<Entity> : null;
            if (chain == null || host.Owner == null) return null;
            for (int i = chain.IndexOf(host) - 1; i >= 0; i--)
                if (chain[i].Owner == host.Owner) return chain[i];
            return null;
        }

        internal void Keep(Entity host, Entity ahead, double gap, double catchUp, RealmTime time)
        {
            double aheadMoved = 0;
            if (ahead == last) aheadMoved = Math.Sqrt((ahead.X - lastX) * (ahead.X - lastX) + (ahead.Y - lastY) * (ahead.Y - lastY));
            last = ahead;
            lastX = ahead.X;
            lastY = ahead.Y;
            double dx = ahead.X - host.X, dy = ahead.Y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (d <= gap) return;
            double step = d - gap;
            if (catchUp > 0) step = Math.Min(step, aheadMoved + catchUp * time.thisTickTimes / 1000.0);
            host.ValidateAndMove(host.X + (float)(dx / d * step), host.Y + (float)(dy / d * step));
            host.UpdateCount++;
            Heading = Math.Atan2(dy, dx) * 180 / Math.PI;
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
