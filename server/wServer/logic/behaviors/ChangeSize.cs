using wServer.realm;

namespace wServer.logic.behaviors
{
    internal class ChangeSize : Behavior
    {

        private readonly int rate;
        private readonly int target;

        public ChangeSize(int rate, int target)
        {
            this.rate = rate;
            this.target = target;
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
                cool = Cooldown.Rearm(cool, 150, time);
            }

            state = cool;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
