using wServer.realm;

namespace wServer.logic.behaviors
{
    internal class Decay : Behavior
    {

        private readonly int time;

        public Decay(int time = 10000)
        {
            this.time = time;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = Cooldown.OnEntry(this.time, time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var cool = (int) state;

            if (Cooldown.Elapse(ref cool, time))
                host.Owner.LeaveWorld(host);

            state = cool;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
