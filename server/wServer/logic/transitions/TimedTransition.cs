using wServer.realm;

namespace wServer.logic.transitions
{
    internal class TimedTransition : Transition
    {

        private readonly bool randomized;
        private readonly int time;

        public TimedTransition(int time, string targetState, bool randomized = false)
            : base(targetState)
        {
            this.time = time;
            this.randomized = randomized;
        }

        protected internal override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = null;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool;
            if (state == null) cool = System.Math.Max(randomized ? Random.Next(this.time) : this.time, LogicTicker.ExaltTickMs);
            else cool = (int) state - time.thisTickTimes;

            bool ret = cool <= host.Manager.Logic.MsPT;
            state = ret ? (object) null : cool;
            return ret;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
