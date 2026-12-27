using System;
using System.Collections.Generic;
using System.Linq;
using db;
using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic
{
    internal static class ModSpawnOnDeath
    {
        private const string Picker = "ExaltationBanner_ATT_LIFE_MANA";
        private static readonly string[] Picks = { "ExaltationBanner_ATT", "ExaltationBanner_LIFE", "ExaltationBanner_MANA" };

        public static void Death(Enemy enemy, IList<Tuple<Player, int>> earned, string picked = null)
        {
            var world = enemy.Owner;
            var fx = world == null ? null : world.Modifiers.Effects;
            if (fx == null || enemy.ObjectDesc == null) return;
            var desc = enemy.ObjectDesc;
            var data = enemy.Manager.GameData;
            if (desc.HasLabel("BOSS") && !desc.HasLabel("SPECIAL")) TextDrops(world, enemy, earned);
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
                if (id == Picker) id = picked ?? Picks[Behavior.Random.Next(Picks.Length)];
                var e = Entity.Resolve(enemy.Manager, id);
                if (e == null) continue;
                if (e is Enemy spawned) spawned.SpecialSpawnOf = desc.ObjectId;
                e.Move(enemy.X, enemy.Y);
                var portal = e as Portal;
                if (portal != null && !Portal.IsExit(portal.ObjectType)) SpawnOnDeath.OpenDropped(portal);
                world.EnterWorld(e);
            }
        }

        private static readonly string[] Stats = { "Life", "Mana", "Attack", "Defense", "Speed", "Dexterity", "Vitality", "Wisdom" };

        private static void TextDrops(World world, Enemy enemy, IList<Tuple<Player, int>> earned)
        {
            var mods = world.Modifiers;
            if (mods.Has("MYSTERYEFFUSION"))
                foreach (var p in earned)
                    Give(world, enemy, p.Item1, (Behavior.Random.Next(2) == 0 ? "Tincture of " : "Effusion of ") + Stats[Behavior.Random.Next(Stats.Length)]);
            if (mods.Has("AGENTOFORYX"))
                foreach (var tag in enemy.ObjectDesc.SpecialSpawns.Where(t => t.Key.StartsWith("AgentOfOryx_", StringComparison.Ordinal)))
                    foreach (var p in earned) Give(world, enemy, p.Item1, tag.Value);
            if (mods.Has("MYSTERYSKIN"))
                foreach (var p in earned.OrderByDescending(e => e.Item2).Take(5)) Give(world, enemy, p.Item1, "Mystery Skin Token x1");
        }

        private static void Give(World world, Enemy enemy, Player player, string id)
        {
            var data = enemy.Manager.GameData;
            ushort type;
            Item item;
            if (data.IdToObjectType.TryGetValue(id, out type) && data.Items.TryGetValue(type, out item)) Loot.DropAt(world, enemy.X, enemy.Y, player, item);
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
