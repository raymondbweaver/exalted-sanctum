using System;
using wServer.realm;
using wServer.realm.worlds;

namespace wServer.logic.behaviors
{

    internal class HttTransition : Transition
    {
        private readonly Func<HighTechTerror, Entity, bool> when;

        public HttTransition(Func<HighTechTerror, Entity, bool> when, string targetState)
            : base(targetState)
        {
            this.when = when;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            return host.Owner is HighTechTerror w && when(w, host);
        }
    }

    internal class HttFlag : ConditionalBehavior
    {
        private readonly Func<HighTechTerror, Entity, bool> when;

        public HttFlag(Func<HighTechTerror, Entity, bool> when)
        {
            this.when = when;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            Result = host.Owner is HighTechTerror w && when(w, host);
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
