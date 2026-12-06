using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.loot
{
    public class OneTierLoot : ILootDef
    {
        private readonly byte tier;
        private readonly ItemType type;
        private readonly double probability;

        public OneTierLoot(byte tier, ItemType type, double probability = 1)
        {
            this.tier = tier;
            this.type = type;
            this.probability = probability;
        }

        public int TierFor(int slotType)
        {
            int[] slots = type == ItemType.Weapon ? TierLoot.WeaponT : type == ItemType.Ability ? TierLoot.AbilityT :
                type == ItemType.Armor ? TierLoot.ArmorT : type == ItemType.Ring ? TierLoot.RingT : TierLoot.PotionT;
            return Array.IndexOf(slots, slotType) != -1 ? tier : 0;
        }

        public void Populate(RealmManager manager, Enemy enemy, Tuple<Player, int> playerDat, Random rand, IList<LootDef> lootDefs)
        {
            if (playerDat != null) return;
            int[] slots = type == ItemType.Weapon ? TierLoot.WeaponT : type == ItemType.Ability ? TierLoot.AbilityT :
                type == ItemType.Armor ? TierLoot.ArmorT : type == ItemType.Ring ? TierLoot.RingT : TierLoot.PotionT;
            var candidates = manager.GameData.Items.Values.Where(i => i.Tier == tier && Array.IndexOf(slots, i.SlotType) != -1 && TierLoot.Drops(i)).ToArray();
            if (candidates.Length > 0)
                lootDefs.Add(new LootDef(candidates[rand.Next(candidates.Length)], probability));
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
