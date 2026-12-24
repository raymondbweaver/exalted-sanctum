using System.Collections.Generic;
using wServer.networking.svrPackets;
using wServer.realm.worlds;

namespace wServer.realm.entities
{
    public class SellableObject : StaticObject
    {

        public SellableObject(RealmManager manager, ushort objType)
            : base(manager, objType, null, true, false, false)
        {
        }

        public int Price { get; set; }
        protected virtual bool ForSale { get { return true; } }
        public CurrencyType Currency { get; set; }
        public int RankReq { get; set; }

        protected override void ExportStats(IDictionary<StatsType, object> stats)
        {
            if (ForSale)
            {
                stats[StatsType.SellablePrice] = StatBox.Int(Price);
                stats[StatsType.SellablePriceCurrency] = StatBox.Int((int) Currency);
                stats[StatsType.SellableRankRequirement] = StatBox.Int(RankReq);
            }
            base.ExportStats(stats);
        }

        public virtual void Buy(Player player)
        {
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
