using System;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.behaviors
{
    internal class PhaseFloor : Behavior
    {
        private readonly double share;

        public PhaseFloor(double share)
        {
            this.share = share;
        }

        private void Hold(Entity host)
        {
            var e = host as Enemy;
            if (e == null || e.MaxHP <= 0) return;
            e.HpFloor = Math.Max(1, (int)Math.Ceiling(share * e.MaxHP) - 1);
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            Hold(host);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            Hold(host);
        }

        protected override void OnStateExit(Entity host, RealmTime time, ref object state)
        {
            var e = host as Enemy;
            if (e != null) e.HpFloor = 0;
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
