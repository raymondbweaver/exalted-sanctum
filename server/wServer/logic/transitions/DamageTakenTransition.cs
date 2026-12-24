using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.transitions
{
    internal class DamageTakenTransition : Transition
    {

        private readonly double share;

        public DamageTakenTransition(double share, string targetState)
            : base(targetState)
        {
            this.share = share;
        }

        private sealed class Seen
        {
            public int Hp;
            public long At;
        }

        protected internal override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = null;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            var enemy = host as Enemy;
            if (enemy == null) return false;
            var seen = state as Seen;
            if (seen == null)
                seen = new Seen { Hp = enemy.HpAtSwitch > 0 ? enemy.HpAtSwitch : enemy.HP };
            else if (time.tickTimes - seen.At > 1000)
                seen = new Seen { Hp = enemy.HP };
            seen.At = time.tickTimes;
            state = seen;
            return seen.Hp - enemy.HP >= share * enemy.MaxHP;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
