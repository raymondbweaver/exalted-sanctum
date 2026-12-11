using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using db;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.loot
{
    public class QuestChestLoot : ILootDef
    {
        private readonly List<Tuple<Item[], double>> rows = new List<Tuple<Item[], double>>();
        private readonly List<string> tiers = new List<string>();

        public QuestChestLoot(XmlData dat, XElement chest)
        {
            foreach (var e in chest.Elements())
            {
                double chance = double.Parse((string)e.Attribute("chance"), System.Globalization.CultureInfo.InvariantCulture);
                Item[] pool;
                string tierName = null;
                if (e.Name == "Tier")
                {
                    var slots = SlotTypes((string)e.Attribute("kind"));
                    int tier = (int)e.Attribute("tier");
                    tierName = "T" + tier + " " + (string)e.Attribute("kind");
                    pool = dat.Items.Values.Where(i => Array.IndexOf(slots, i.SlotType) >= 0 && i.Tier == tier && TierLoot.Drops(i)).ToArray();
                }
                else
                {
                    var names = e.Name == "OneOf" ? e.Value.Split('|') : new[] { (string)e.Attribute("id") };
                    pool = names.Select(n => { ushort t; return dat.IdToObjectType.TryGetValue(n.Trim(), out t) && dat.Items.ContainsKey(t) ? dat.Items[t] : null; })
                        .Where(i => i != null).ToArray();
                }
                if (pool.Length > 0) { rows.Add(Tuple.Create(pool, chance)); tiers.Add(tierName); }
            }
        }

        public int Rows { get { return rows.Count; } }

        private static int[] SlotTypes(string kind)
        {
            switch (kind)
            {
                case "Weapon": return TierLoot.WeaponT;
                case "Ability": return TierLoot.AbilityT;
                case "Armor": return TierLoot.ArmorT;
                case "Ring": return TierLoot.RingT;
                default: return new int[0];
            }
        }

        public void Populate(RealmManager manager, Enemy enemy, Tuple<Player, int> playerDat, Random rand, IList<LootDef> lootDefs)
        {
            if (playerDat == null) return;
            foreach (var row in rows)
                lootDefs.Add(new LootDef(row.Item1[rand.Next(row.Item1.Length)], row.Item2));
        }
    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
