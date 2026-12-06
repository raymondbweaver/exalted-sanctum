using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.loot
{
    public class OneOfLoot : ILootDef
    {
        public readonly string[] Items;
        public readonly double Probability;

        public OneOfLoot(double probability, params string[] items)
        {
            Probability = probability;
            Items = items;
        }

        public void Populate(RealmManager manager, Enemy enemy, Tuple<Player, int> playerDat, Random rand, IList<LootDef> lootDefs)
        {
            if (playerDat != null) return;
            var dat = manager.GameData;
            var pool = Items.Select(i => { ushort t; return dat.IdToObjectType.TryGetValue(i, out t) && dat.Items.ContainsKey(t) ? dat.Items[t] : null; })
                .Where(i => i != null).ToArray();
            if (pool.Length > 0)
                lootDefs.Add(new LootDef(pool[rand.Next(pool.Length)], Probability));
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
