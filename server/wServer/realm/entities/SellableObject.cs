using System.Collections.Generic;
using wServer.networking.svrPackets;
using wServer.realm.worlds;

namespace wServer.realm.entities
{
    public class SellableObject : StaticObject
    {
        private const int BUY_NO_GOLD = 3;
        private const int BUY_NO_FAME = 6;

        public SellableObject(RealmManager manager, ushort objType)
            : base(manager, objType, null, true, false, false)
        {
            if (objType == 0x0736)
            {
                Currency = CurrencyType.GuildFame;
                Price = 10000;
                RankReq = 0;
            }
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
            if (ObjectType == 0x0736)
            {
                player.Client.SendPacket(new BuyResultPacket
                {
                    Result = 9,
                    Message = "Not enough guild fame"
                });
            }
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
