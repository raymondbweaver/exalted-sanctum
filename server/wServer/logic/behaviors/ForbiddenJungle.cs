using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.behaviors
{
    internal class SpawnAtSpawnOnDeath : Behavior
    {
        private readonly string name;

        public SpawnAtSpawnOnDeath(string name)
        {
            this.name = name;
        }

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var host = e.Host as Enemy;
                if (host == null || host.Owner == null) return;
                Entity entity = Entity.Resolve(host.Manager, name);
                entity.Move(host.SpawnPoint.X, host.SpawnPoint.Y);
                host.Owner.EnterWorld(entity);
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class StyleCycle : Behavior
    {

        private readonly int periodMs;
        private readonly string[] styles;

        public StyleCycle(int periodMs, params string[] styles)
        {
            this.periodMs = periodMs;
            this.styles = styles;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            host.SetPresentationStyle(styles[0], time);
            state = new[] { 0, periodMs };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as int[];
            if (s == null) return;
            s[1] -= time.thisTickTimes;
            if (s[1] > 0) return;
            s[0] = (s[0] + 1) % styles.Length;
            s[1] += periodMs;
            host.SetPresentationStyle(styles[s[0]], time);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
