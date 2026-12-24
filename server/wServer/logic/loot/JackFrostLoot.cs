using System;
using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.loot
{
    public class JackFrostLoot : ILootDef
    {
        private readonly ILootDef[] children;

        public JackFrostLoot(params ILootDef[] children) { this.children = children; }

        public void Populate(RealmManager manager, Enemy enemy, Tuple<Player, int> playerDat, Random rand, IList<LootDef> lootDefs)
        {
            var rows = new List<LootDef>();
            foreach (ILootDef i in children) i.Populate(manager, enemy, playerDat, rand, rows);
            int tier = JackFrost.TierOf(enemy);
            foreach (LootDef r in rows) lootDefs.Add(new LootDef(r.Item, r.Probabilty * tier));
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
