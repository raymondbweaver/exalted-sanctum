using wServer.realm;

namespace wServer.logic.transitions
{
    internal class PlayerOnBeatTransition : Transition
    {

        private readonly int beatMs;
        private readonly double dist;

        public PlayerOnBeatTransition(int beatMs, double dist, string targetState)
            : base(targetState)
        {
            this.beatMs = beatMs;
            this.dist = dist;
        }

        protected internal override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = null;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            int left = (state == null ? beatMs : (int) state) - time.thisTickTimes;
            bool beat = left <= 0;
            state = beat ? left + beatMs : left;
            return beat && host.GetNearestEntity(dist, null) != null;
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
