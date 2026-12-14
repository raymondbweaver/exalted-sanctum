using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic
{
    internal static class ModSpawnOnDeath
    {
        public static void Death(Enemy enemy)
        {
            var world = enemy.Owner;
            var fx = world == null ? null : world.Modifiers.Effects;
            if (fx == null || fx.Spawns.Count == 0 || enemy.ObjectDesc == null) return;
            var desc = enemy.ObjectDesc;
            foreach (var s in fx.Spawns)
            {
                string id;
                if (!desc.SpecialSpawns.TryGetValue(s.Category, out id)) continue;
                if (s.ReqLabel != null && !desc.HasLabel(s.ReqLabel)) continue;
                if (s.ExcludeLabel != null && desc.HasLabel(s.ExcludeLabel)) continue;
                if (s.Prob < 1 && Behavior.Random.NextDouble() >= s.Prob) continue;
                var e = Entity.Resolve(enemy.Manager, id);
                if (e == null) continue;
                if (e is Enemy spawned) spawned.SpecialSpawnOf = desc.ObjectId;
                e.Move(enemy.X, enemy.Y);
                world.EnterWorld(e);
            }
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
