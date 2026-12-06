using System;
using System.Collections.Generic;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.loot
{
    public class MarkLoot : ILootDef
    {
        public readonly string Mark;
        private readonly double threshold;

        public MarkLoot(string mark, double threshold)
        {
            Mark = mark;
            this.threshold = threshold;
        }

        public void Populate(RealmManager manager, Enemy enemy, Tuple<Player, int> playerDat, Random rand, IList<LootDef> lootDefs)
        {
            if (playerDat == null || enemy == null || LootShare.Of(enemy, playerDat.Item2) < threshold) return;
            ushort type;
            if (!manager.GameData.IdToObjectType.TryGetValue(Mark, out type) || !manager.GameData.Items.ContainsKey(type)) return;
            lootDefs.Add(new LootDef(manager.GameData.Items[type], 1));
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
