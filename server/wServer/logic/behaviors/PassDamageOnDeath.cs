using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.behaviors
{
    public class PassDamageOnDeath : Behavior
    {
        private readonly float dist;
        private readonly string target;

        public PassDamageOnDeath(string target, float dist = 50)
        {
            this.target = target;
            this.dist = dist;
        }

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                Enemy en = e.Host.GetNearestEntity(dist, e.Host.Manager.GameData.IdToObjectType[target]) as Enemy;
                if (en != null)
                    en.DamageCounter.Absorb(((Enemy)e.Host).DamageCounter);
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    public class SuicideAfterAbsorbing : Behavior
    {
        private readonly int count;

        public SuicideAfterAbsorbing(int count)
        {
            this.count = count;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var enemy = host as Enemy;
            if (enemy != null && enemy.DamageCounter.Absorbed >= count)
                enemy.Death(time);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
