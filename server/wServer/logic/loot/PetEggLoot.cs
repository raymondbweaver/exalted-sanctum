using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.loot
{
    public class PetEggLoot : ILootDef
    {
        public readonly string Rarity;
        public readonly double Probability;
        private readonly double threshold;
        private static ushort[][] eggs;

        public static readonly string[] Rarities = { "Common", "Uncommon", "Rare", "Legendary" };

        public PetEggLoot(string rarity, double probability, double threshold)
        {
            Rarity = rarity;
            Probability = probability;
            this.threshold = threshold;
        }

        public static ushort[] EggsOf(XmlData data, string rarity)
        {
            if (eggs == null)
            {
                var hatchers = data.Items.Where(kv => kv.Value.ActivateEffects.Any(a => a.Effect == ActivateEffects.CreatePet))
                    .Select(kv => new KeyValuePair<ushort, XElement>(kv.Key, data.ObjectTypeToElement[kv.Key])).ToList();
                eggs = Rarities.Select(r => hatchers
                    .Where(kv => kv.Value.Element("PetFamily") != null && (string)kv.Value.Element("Rarity") == r
                        && kv.Value.Elements("Activate").Any(a => a.Value.Trim() == "CreatePet") && data.Items.ContainsKey(kv.Key))
                    .Select(kv => kv.Key).OrderBy(t => t).ToArray()).ToArray();
            }
            int i = Array.IndexOf(Rarities, rarity);
            return i < 0 ? new ushort[0] : eggs[i];
        }

        public void Populate(RealmManager manager, Enemy enemy, Tuple<Player, int> playerDat, Random rand, IList<LootDef> lootDefs)
        {
            if (playerDat == null || enemy == null || LootShare.Of(enemy, playerDat.Item2) < threshold) return;
            var pool = EggsOf(manager.GameData, Rarity);
            if (pool.Length == 0) return;
            lootDefs.Add(new LootDef(manager.GameData.Items[pool[rand.Next(pool.Length)]], Probability));
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
