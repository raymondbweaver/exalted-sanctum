using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.loot
{
    public class GuaranteedLoot : ILootDef
    {
        private readonly int players;
        private readonly double threshold;
        private readonly double chance;
        private readonly ILootDef[] loots;
        private readonly ConditionalWeakTable<Enemy, HashSet<Player>> winners = new ConditionalWeakTable<Enemy, HashSet<Player>>();

        public GuaranteedLoot(int players, double threshold, double chance, params ILootDef[] loots)
        {
            this.players = players;
            this.threshold = threshold;
            this.chance = chance;
            this.loots = loots;
        }

        public void Populate(RealmManager manager, Enemy enemy, Tuple<Player, int> playerDat, Random rand, IList<LootDef> lootDefs)
        {
            if (playerDat == null || enemy == null) return;
            var won = winners.GetValue(enemy, e => Draw(e, rand));
            if (!won.Contains(playerDat.Item1)) return;
            foreach (var loot in loots)
                loot.Populate(manager, enemy, null, rand, lootDefs);
        }

        private HashSet<Player> Draw(Enemy enemy, Random rand)
        {
            var eligible = enemy.DamageCounter.GetPlayerData()
                .Where(d => LootShare.Of(enemy, d.Item2) >= threshold).Select(d => d.Item1).ToList();
            var won = new HashSet<Player>();
            foreach (var p in eligible)
            {
                double odds = p.RitualLoot * p.ExaltationLoot * p.EnchantLoot;
                if (rand.NextDouble() < chance * odds) won.Add(p);
            }
            var rest = eligible.Where(p => !won.Contains(p)).OrderBy(p => rand.Next()).ToList();
            for (int i = 0; won.Count < players && i < rest.Count; i++)
                won.Add(rest[i]);
            return won;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
