using wServer.realm;

namespace wServer.logic.behaviors
{
    internal class Timed : CycleBehavior
    {

        private readonly Behavior behavior;
        private readonly int period;

        public Timed(int period, Behavior behavior)
        {
            this.behavior = behavior;
            this.period = period;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            behavior.OnStateEntry(host, time);
            state = Cooldown.OnEntry(period, time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var period = (int) state;

            behavior.Tick(host, time);
            Status = CycleStatus.InProgress;

            period -= time.thisTickTimes;
            if (period <= 0)
            {
                period = this.period;
                Status = CycleStatus.Completed;
                if (behavior is Prioritize)
                    host.StateStorage[behavior] = -1;
            }

            state = period;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
