using wServer.realm;

namespace wServer.logic.transitions
{
    internal class NoPlayerWithinTransition : Transition
    {

        private readonly double dist;
        private readonly bool inGrace;

        public NoPlayerWithinTransition(double dist, string targetState, bool inGrace = false)
            : base(targetState)
        {
            this.dist = dist;
            this.inGrace = inGrace;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            if (!inGrace) return host.GetNearestEntity(dist, null) == null;
            if (!host.IsValid()) return true;
            foreach (var p in host.Owner.PlayersCollision.HitTest(host.X, host.Y, dist))
                if (p.IsValid() && p is realm.entities.Player && !((realm.entities.Player) p).Paused &&
                    (p.X - host.X) * (p.X - host.X) + (p.Y - host.Y) * (p.Y - host.Y) < dist * dist) return false;
            return true;
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
