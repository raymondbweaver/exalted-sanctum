using wServer.realm;
using wServer.realm.worlds;

namespace wServer.logic.behaviors
{
    internal class ShattersMonument : Behavior
    {
        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) => (e.Host.Owner as Shatters)?.MonumentDestroyed(e.Host);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class ShattersByWorld : Behavior
    {
        private readonly Behavior rebuilt, legacy;

        public ShattersByWorld(Behavior rebuilt, Behavior legacy)
        {
            this.rebuilt = rebuilt;
            this.legacy = legacy;
        }

        private Behavior For(Entity host) { return host.Owner is LegacyShatters ? legacy : rebuilt; }

        protected internal override void Resolve(State parent)
        {
            rebuilt.Resolve(parent);
            legacy.Resolve(parent);
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { For(host).OnStateEntry(host, time); }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { For(host).Tick(host, time); }

        protected override void OnStateExit(Entity host, RealmTime time, ref object state) { For(host).OnStateExit(host, time); }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
