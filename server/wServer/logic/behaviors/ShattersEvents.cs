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

    internal class ShattersSentinelDown : Behavior
    {
        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) => (e.Host.Owner as Shatters)?.SentinelDefeated();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class ShattersAllPlayersNear : Transition
    {
        private readonly double dist;

        public ShattersAllPlayersNear(double dist, string targetState)
            : base(targetState)
        {
            this.dist = dist;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null) return false;
            bool any = false;
            foreach (var p in host.Owner.Players.Values)
            {
                if (!p.IsValid()) continue;
                if (host.Dist(p) > dist) return false;
                any = true;
            }
            return any;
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

    internal class ShattersObelisksSpent : Transition
    {
        private readonly double dist;

        public ShattersObelisksSpent(double dist, string targetState)
            : base(targetState)
        {
            this.dist = dist;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null) return false;
            foreach (var e in host.Owner.EnemiesCollision.HitTest(host.X, host.Y, dist))
            {
                var o = e as realm.entities.Enemy;
                if (o != null && o.ObjectDesc != null && o.ObjectDesc.ObjectId.StartsWith("shtrs Bridge Obelisk") &&
                    host.Dist(o) <= dist && o.MaxHP > 0 && (double) o.HP / o.MaxHP >= 0.05) return false;
            }
            return true;
        }
    }
}
// Last modified by raymond at 1:04 AM EST December 12th, 2026
