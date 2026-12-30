using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{
    internal static class Foe
    {
        public static T Held<T>(Entity e, object key) where T : class
        {
            return e.StateStorage.TryGetValue(key, out object kept) ? kept as T : null;
        }

        internal static double Share(Entity e)
        {
            var foe = e as Enemy;
            return foe == null || foe.MaxHP <= 0 ? 1 : (double) foe.HP / foe.MaxHP;
        }

        internal static bool Alive(Entity e) { return e != null && e.Owner != null; }

        internal static void Leave(Entity e) { e?.Owner?.LeaveWorld(e); }

        internal static void Resize(Entity e, int size)
        {
            if (e == null || e.Size == size) return;
            e.Size = size;
            e.UpdateCount++;
        }

        internal static void Condition(Entity e, ConditionEffectIndex effect, bool on)
        {
            e.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = on ? -1 : 0 });
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
