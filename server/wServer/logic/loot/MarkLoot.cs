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
            var tomb = enemy.Owner as wServer.realm.worlds.TombAncients;
            if (tomb != null && enemy.ObjectDesc.ObjectId == "Tomb Attacker")
            {
                tomb.OwesMark(playerDat.Item1, Mark);
                return;
            }
            if (!manager.GameData.IdToObjectType.TryGetValue(Mark, out type) || !manager.GameData.Items.ContainsKey(type)) return;
            lootDefs.Add(new LootDef(manager.GameData.Items[type], 1));
        }
    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
