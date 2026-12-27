using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{
    internal static class DamageEnemy
    {
        public static int Strike(Entity host, Enemy hit, RealmTime time, int damage, bool armorPierce)
        {
            if (hit == null || hit.HasConditionEffect(ConditionEffects.Invulnerable)) return 0;
            return hit.DamageByEnemy(host, time, damage, armorPierce);
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
