using System;
using System.Collections.Generic;
using db;
using wServer.networking.svrPackets;

namespace wServer.realm.entities
{
    public class Merchant : SellableObject
    {
        private const int BUY_NO_GOLD = 3;
        private const int BUY_NO_FAME = 6;
        private const int BUY_NO_KEY = 9;

        public Merchant(RealmManager manager, ushort objType)
            : base(manager, objType)
        {
            if (objType == 0x01ca)
            {
                Price = 0;
                Currency = CurrencyType.Fame;
                RankReq = 0;
                mRemaining = 7;
                mTime = 15;
                mType = 2354;
            }
        }

        public int mType { get; set; }
        protected override bool ForSale { get { return mType != 0; } }
        public int mRemaining { get; set; }
        public int mTime { get; set; }

        protected override void ExportStats(IDictionary<StatsType, object> stats)
        {
            base.ExportStats(stats);
            if (!ForSale) return;
            stats[StatsType.MerchantMerchandiseType] = StatBox.Int(mType);
            stats[StatsType.MerchantRemainingCount] = StatBox.Int(mRemaining);
            stats[StatsType.MerchantRemainingMinute] = StatBox.Int(mTime);
        }

        public override void Buy(Player player)
        {
            if (!ForSale) return;
            if (ObjectType == 0x01ca)
                BuyWare(player);
            base.Buy(player);
        }

        private void BuyWare(Player player)
        {
            XmlData dta = player.Manager.GameData;
            Item item;
            if (!player.NameChosen || !dta.Items.TryGetValue((ushort) mType, out item))
            {
                Refuse(player, -1, "The shop refused the sale.");
                return;
            }
            if (!player.HasStars(RankReq))
            {
                Refuse(player, -1, "Not enough stars");
                return;
            }
            int slot = -1;
            for (int i = 0; i < player.Inventory.Length; i++)
                if (player.Inventory[i] == null && (player.SlotTypes[i] == 10 || player.SlotTypes[i] == item.SlotType))
                {
                    slot = i;
                    break;
                }
            if (slot < 0)
            {
                Refuse(player, -1, "Not enough space in inventory");
                return;
            }
            var currency = Currency;
            Spend(player, (left, error) =>
            {
                if (left < 0)
                {
                    if (error != null) Refuse(player, -1, "The shop is busy, try again.");
                    else if (currency == CurrencyType.Gold) Refuse(player, BUY_NO_GOLD, "Not enough Gold");
                    else if (currency == CurrencyType.Keys) Refuse(player, BUY_NO_KEY, "Not enough Keys");
                    else Refuse(player, BUY_NO_FAME, "Not enough Fame");
                    return;
                }
                Account acc = player.Client.Account;
                if (currency == CurrencyType.Fame) player.CurrentFame = acc.Stats.Fame = left;
                else if (currency == CurrencyType.Gold) player.Credits = acc.Credits = left;
                else player.Keys = acc.Keys = left;
                var data = acc.Rank > 5 ? new ItemData { Soulbound = true } : null;
                if (player.Owner != null && player.Inventory[slot] == null)
                {
                    player.Inventory[slot] = item;
                    player.Inventory.Data[slot] = data;
                }
                else player.GiveOrGift(item, data);
                player.OwnDye(item);
                player.UpdateCount++;
                player.Client.SendPacket(new NotificationPacket
                {
                    Color = new ARGB(0xFF00FF00),
                    ObjectId = player.Id,
                    Text = item.ObjectId + " Purchased"
                });
                player.Client.SendPacket(new BuyResultPacket
                {
                    Result = 0,
                    Message = "Purchase Successful"
                });
                UpdateCount++;
            });
        }

        private void Spend(Player player, Action<int, Exception> done)
        {
            Account acc = player.Client.Account;
            int price = Price;
            var currency = Currency;
            if (currency != CurrencyType.Fame && currency != CurrencyType.Gold && currency != CurrencyType.Keys) { done(-1, null); return; }
            player.DatabaseStep(db =>
            {
                if (currency != CurrencyType.Keys) return db.TrySpend(acc, currency == CurrencyType.Fame, price);
                db.ReadStats(acc);
                return acc.Keys < price ? -1 : db.UpdateKeys(acc, -price);
            }, (left, error) => done(error != null ? -1 : left, error));
        }

        private static void Refuse(Player player, int result, string message)
        {
            player.Client.SendPacket(new BuyResultPacket
            {
                Result = result,
                Message = message
            });
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
