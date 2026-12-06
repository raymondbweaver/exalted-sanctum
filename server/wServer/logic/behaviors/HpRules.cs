using System;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.behaviors
{
    internal class HpBelow : ConditionalBehavior
    {
        private readonly double share;

        public HpBelow(double share)
        {
            this.share = share;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var c = host as Character;
            var e = host as Enemy;
            Result = c != null && e != null && e.MaxHP > 0 && c.HP < e.MaxHP * share;
        }
    }

    internal class HpRaise : Behavior
    {
        private readonly double share;

        public HpRaise(double share)
        {
            this.share = share;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var c = host as Character;
            var e = host as Enemy;
            if (c == null || e == null) return;
            int floor = (int) Math.Round(e.MaxHP * share);
            if (c.HP < floor)
            {
                c.HP = floor;
                host.UpdateCount++;
            }
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
