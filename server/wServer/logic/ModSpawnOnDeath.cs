using System;
using System.Collections.Generic;
using db;
using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic
{
    internal static class ModSpawnOnDeath
    {
        public static void Death(Enemy enemy, IList<Tuple<Player, int>> earned)
        {
            var world = enemy.Owner;
            var fx = world == null ? null : world.Modifiers.Effects;
            if (fx == null || fx.Spawns.Count == 0 || enemy.ObjectDesc == null) return;
            var desc = enemy.ObjectDesc;
            var data = enemy.Manager.GameData;
            for (int i = 0; i < fx.Spawns.Count; i++)
            {
                var s = fx.Spawns[i];
                string id;
                if (!desc.SpecialSpawns.TryGetValue(s.Category, out id)) continue;
                if (s.ReqLabel != null && !desc.HasLabel(s.ReqLabel)) continue;
                if (s.ExcludeLabel != null && desc.HasLabel(s.ExcludeLabel)) continue;
                if (s.PerPlayer)
                {
                    ushort type;
                    Item item;
                    if (!data.IdToObjectType.TryGetValue(id, out type) || !data.Items.TryGetValue(type, out item)) continue;
                    foreach (var p in earned)
                        if (s.Prob >= 1 || Behavior.Random.NextDouble() < s.Prob)
                            Loot.DropAt(world, enemy.X, enemy.Y, p.Item1, item);
                    continue;
                }
                if (s.Prob < 1 && Behavior.Random.NextDouble() >= s.Prob) continue;
                var e = Entity.Resolve(enemy.Manager, id);
                if (e == null) continue;
                if (e is Enemy spawned) spawned.SpecialSpawnOf = desc.ObjectId;
                e.Move(enemy.X, enemy.Y);
                var portal = e as Portal;
                if (portal != null && !Portal.IsExit(portal.ObjectType)) SpawnOnDeath.OpenDropped(portal);
                world.EnterWorld(e);
            }
        }
    }
}
// Last modified by raymond at 6:35 PM EST December 17th, 2026
