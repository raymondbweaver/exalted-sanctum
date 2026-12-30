using System;
using db;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using ExaltedSanctum.Protocol;

namespace wServer.realm.entities
{
    public partial class Player
    {
        public List<string> GetMaxed()
        {
            List<string> maxed = new List<string>();
            foreach (XElement i in Manager.GameData.ObjectTypeToElement[ObjectType].Elements("LevelIncrease"))
            {
                int limit =
                    int.Parse(Manager.GameData.ObjectTypeToElement[ObjectType].Element(i.Value).Attribute("max").Value);
                int idx = StatsManager.StatsNameToIndex(i.Value);
                if (Stats[idx] >= limit)
                    maxed.Add(i.Value);
            }
            return maxed;
        }

        public int PowerLevel
        {
            get
            {
                double items = 0;
                for (int i = 0; i < 4; i++)
                    if (Inventory[i] != null) items += ItemPower(i);
                double stats = Stats[2] + Stats[3] + Stats[4] + Stats[5] + Stats[6] + Stats[7] + (Stats[0] + Stats[1]) / 5.0;
                return (int) (items + Math.Round(stats * 0.16));
            }
        }

        private sealed class SlotPower { public Item Item; public int[] Codes; public int Rarity, Power; }
        private readonly SlotPower[] slotPowers = new SlotPower[4];
        private int ItemPower(int slot)
        {
            var item = Inventory[slot];
            var data = Inventory.Data[slot];
            var codes = data == null ? null : data.Enchantments;
            int rarity = codes == null ? 0 : data.Rarity;
            var was = slotPowers[slot];
            if (was != null && was.Item == item && was.Codes == codes && was.Rarity == rarity) return was.Power;
            int power = EnchantRules.PowerLevel(Enchanting, item.PowerLevel, codes == null ? null : codes.Take(Math.Min(EnchantRules.MaxSlots, rarity)));
            slotPowers[slot] = new SlotPower { Item = item, Codes = codes, Rarity = rarity, Power = power };
            return power;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
