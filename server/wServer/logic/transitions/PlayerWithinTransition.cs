using wServer.realm;

namespace wServer.logic.transitions
{
    internal class PlayerWithinTransition : Transition
    {

        private readonly double dist;
        private readonly bool inGrace;

        public PlayerWithinTransition(double dist, string targetState, bool inGrace = false)
            : base(targetState)
        {
            this.dist = dist;
            this.inGrace = inGrace;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            if (!inGrace) return host.GetNearestEntity(dist, null) != null;
            if (!host.IsValid()) return false;
            foreach (var p in host.Owner.PlayersCollision.HitTest(host.X, host.Y, dist))
                if (p.IsValid() && p is realm.entities.Player && !((realm.entities.Player) p).Paused &&
                    (p.X - host.X) * (p.X - host.X) + (p.Y - host.Y) * (p.Y - host.Y) < dist * dist) return true;
            return false;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
