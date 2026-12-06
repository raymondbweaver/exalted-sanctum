using wServer.realm;

namespace wServer.logic.transitions
{
    internal class NoPlayerWithinTransition : Transition
    {

        private readonly double dist;

        public NoPlayerWithinTransition(double dist, string targetState)
            : base(targetState)
        {
            this.dist = dist;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            return host.GetNearestEntity(dist, null) == null;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
