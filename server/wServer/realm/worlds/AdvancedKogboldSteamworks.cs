using db;
using System.Collections.Generic;
using wServer.logic.loot;
using wServer.networking;

namespace wServer.realm.worlds
{
    public class AdvancedKogboldSteamworks : KogboldSteamworks
    {
        private const string Mark = "Mark of the Control Core", AdvancedMark = "Mark of the Advanced Control Core";
        private const double LootBoost = 1.3, CogBoost = 5, MultitoolChance = 0.0005;

        public AdvancedKogboldSteamworks() : base("Advanced Kogbold Steamworks") { }

        public override World GetInstance(Client Client)
        {
            return Manager.AddWorld(new AdvancedKogboldSteamworks());
        }

        internal override bool Advanced { get { return true; } }

        internal override void ChangeLoot(IList<LootDef> rows)
        {
            bool core = false;
            for (int i = 0; i < rows.Count; i++)
            {
                var item = rows[i].Item;
                double p = rows[i].Probabilty * LootBoost;
                if (item.ObjectId.StartsWith("Precision Cog", System.StringComparison.Ordinal)) p *= CogBoost;
                if (item.ObjectId == Mark)
                {
                    core = true;
                    item = Find(AdvancedMark) ?? item;
                }
                rows[i] = new LootDef(item, p);
            }
            var tool = core ? Find("Kogbold Multitool") : null;
            if (tool != null) rows.Add(new LootDef(tool, MultitoolChance * LootBoost));
        }

        private Item Find(string id)
        {
            ushort type;
            Item item;
            return Manager.GameData.IdToObjectType.TryGetValue(id, out type) && Manager.GameData.Items.TryGetValue(type, out item) ? item : null;
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
