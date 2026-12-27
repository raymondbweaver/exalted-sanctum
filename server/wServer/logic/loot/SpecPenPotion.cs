using System;
using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.loot
{
    internal class SpecPenPotion : ILootDef
    {
        private readonly ItemLoot plain;
        private readonly string potion;
        private readonly double probability;

        public SpecPenPotion(string potion, double probability)
        {
            this.potion = potion;
            this.probability = probability;
            plain = new ItemLoot(potion, probability);
        }

        public void Populate(RealmManager manager, Enemy enemy, Tuple<Player, int> playerDat, Random rand, IList<LootDef> lootDefs)
        {
            var row = SpecPenHard.Is(enemy) ? new ItemLoot("Greater " + potion, probability) : plain;
            row.Populate(manager, enemy, playerDat, rand, lootDefs);
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
