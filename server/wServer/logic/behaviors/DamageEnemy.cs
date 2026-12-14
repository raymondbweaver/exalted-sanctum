using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{
    internal class DamageEnemy : Behavior
    {

        private readonly ushort target;
        private readonly double range;
        private readonly int damage;
        private readonly bool armorPierce;

        public DamageEnemy(string target, double range, int damage, bool armorPierce = false)
        {
            this.target = BehaviorDb.InitGameData.IdToObjectType[target];
            this.range = range;
            this.damage = damage;
            this.armorPierce = armorPierce;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var hit = host.Owner != null ? host.GetNearestEntity(range, target) as Enemy : null;
            if (hit != host) Strike(host, hit, time, damage, armorPierce);
        }

        public static int Strike(Entity host, Enemy hit, RealmTime time, int damage, bool armorPierce)
        {
            if (hit == null || hit.HasConditionEffect(ConditionEffects.Invulnerable)) return 0;
            return hit.DamageByEnemy(host, time, damage, armorPierce);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
