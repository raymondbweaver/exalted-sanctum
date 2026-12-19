using wServer.realm;

namespace wServer.logic.behaviors
{
    internal class ChangeSize : Behavior
    {

        private readonly int rate;
        private readonly int target;
        private readonly int periodMs;

        public ChangeSize(int rate, int target, int periodMs = 150)
        {
            this.rate = rate;
            this.target = target;
            this.periodMs = periodMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = Cooldown.OnEntry(0, time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var cool = (int) state;

            if (Cooldown.Elapse(ref cool, time))
            {
                if (host.Size != target)
                {
                    host.Size += rate;
                    if ((rate > 0 && host.Size > target) ||
                        (rate < 0 && host.Size < target))
                        host.Size = target;
                    host.UpdateCount++;
                }
                cool = Cooldown.Rearm(cool, periodMs, time);
            }

            state = cool;
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
