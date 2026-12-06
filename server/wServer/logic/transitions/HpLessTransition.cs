using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.transitions
{
    internal class HpLessTransition : Transition
    {

        private readonly double threshold;

        public HpLessTransition(double threshold, string targetState)
            : base(targetState)
        {
            this.threshold = threshold;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            var enemy = host as Enemy;
            return enemy != null && enemy.MaxHP > 0 && (double) enemy.HP/enemy.MaxHP < threshold;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
