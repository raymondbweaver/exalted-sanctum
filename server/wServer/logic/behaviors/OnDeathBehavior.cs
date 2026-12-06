using wServer.realm;

namespace wServer.logic.behaviors
{
    public class OnDeathBehavior : Behavior
    {
        private readonly Behavior behavior;

        public OnDeathBehavior(Behavior behavior)
        {
            this.behavior = behavior;
        }

        protected internal override void Resolve(State parent)
        {
            parent.Death += (s, e) =>
            {
                behavior.OnStateEntry(e.Host, e.Time);
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
