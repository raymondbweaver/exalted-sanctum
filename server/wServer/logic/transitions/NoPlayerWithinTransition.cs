using wServer.realm;

namespace wServer.logic.transitions
{
    internal class NoPlayerWithinTransition : PlayerWithinTransition
    {

        public NoPlayerWithinTransition(double dist, string targetState, bool inGrace = false)
            : base(dist, targetState, inGrace)
        {
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            return !base.TickCore(host, time, ref state);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
