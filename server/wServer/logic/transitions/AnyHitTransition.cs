using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.transitions
{
    internal class AnyHitTransition : Transition
    {

        public AnyHitTransition(string targetState)
            : base(targetState)
        {
        }

        protected internal override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var enemy = host as Enemy;
            state = enemy != null ? enemy.HitsTaken : 0;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            var enemy = host as Enemy;
            if (enemy == null) return false;
            if (!(state is int)) state = enemy.HitsTaken;
            return enemy.HitsTaken > (int) state;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
