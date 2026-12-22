using System;
using System.Collections.Generic;
using System.Linq;
using wServer.logic.loot;
using wServer.realm.entities;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class LootTableCommand : Command
    {
        public LootTableCommand() : base("loottable", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            int rolls = 0;
            if (!string.IsNullOrWhiteSpace(args) && (!int.TryParse(args.Trim(), out rolls) || rolls < 0 || rolls > 100000))
            {
                player.SendError("Usage: /loottable [rolls up to 100000]");
                return false;
            }
            var enemy = player.Owner.Enemies.Values.Where(e => e.Dist(player) <= 15).OrderBy(e => e.Dist(player)).FirstOrDefault();
            if (enemy == null) { player.SendError("No enemy within 15 tiles"); return false; }
            Tuple<logic.State, Loot> def;
            var loot = player.Manager.Behaviors.Definitions.TryGetValue(enemy.ObjectType, out def) ? def.Item2 : null;
            if (loot == null) { player.SendInfo(enemy.ObjectDesc.ObjectId + ": no loot"); return true; }
            var eggs = loot.OfType<PetEggLoot>().ToList();
            player.SendInfo(enemy.ObjectDesc.ObjectId + ": " + loot.Count + " loot entries, pet eggs: " +
                (eggs.Count == 0 ? "none" : string.Join(", ", eggs.Select(g => g.Rarity + " " + (g.Probability * 100).ToString("0.###") + "%"))));
            if (rolls == 0) return true;

            var rand = wServer.logic.Behavior.Random;
            var dat = Tuple.Create(player, Math.Max(enemy.MaxHP, enemy.ObjectDesc.MaxHP));
            var counts = new Dictionary<string, int>();
            var considered = new List<LootDef>();
            for (int i = 0; i < rolls; i++)
            {
                considered.Clear();
                foreach (var d in loot.OfType<PetEggLoot>()) d.Populate(player.Manager, enemy, dat, rand, considered);
                foreach (var c in considered)
                    if (rand.NextDouble() < c.Probabilty)
                    {
                        int n;
                        counts.TryGetValue(c.Item.ObjectId, out n);
                        counts[c.Item.ObjectId] = n + 1;
                    }
            }
            int total = counts.Values.Sum();
            player.SendInfo(rolls + " rolls: " + total + " eggs" + (total == 0 ? "" : ": " +
                string.Join(", ", counts.OrderByDescending(kv => kv.Value).Take(6).Select(kv => kv.Key + " x" + kv.Value)) + (counts.Count > 6 ? ", ..." : "")));
            return true;
        }
    }
}
#endif
// Last modified by raymond at 3:30 PM EST December 21st, 2026
