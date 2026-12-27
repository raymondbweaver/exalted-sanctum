using wServer.realm;
using db;

namespace wServer.logic.behaviors
{
    internal class InvulnerableFor : Behavior
    {

        private readonly int ms;

        public InvulnerableFor(int ms)
        {
            this.ms = ms;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            host.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Invulnerable, DurationMS = ms });
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
