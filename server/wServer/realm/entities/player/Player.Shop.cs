using System;
using System.Collections.Generic;
using System.Linq;
using db;
using ExaltedSanctum.Protocol;
using wServer.networking.cliPackets;
using wServer.networking.svrPackets;

namespace wServer.realm.entities
{
    public partial class Player
    {
        internal void ShopRequest(ShopRequestPacket p)
        {
            switch (p.Kind)
            {
                case ShopRules.Open: SendShopState(); break;
                case ShopRules.Buy: ShopBuy(p.Offer, p.Quantity, p.ToGiftChest); break;
                case ShopRules.Gift: ShopGiftSkin(p.Offer, p.Recipient); break;
                case ShopRules.Voucher: ShopAnswer(ShopRules.Voucher, false, p.Offer, ShopRules.NoVoucher, null, null); break;
                default: ShopAnswer(p.Kind, false, "", ShopRules.WrongFormat, null, null); break;
            }
        }

        private void SendShopState()
        {
            int accId = AccountId;
            DatabaseStep(db => db.ReadShopCounts(accId), (counts, error) =>
            {
                if (Owner == null) return;
                ShopAnswer(ShopRules.Open, error == null, "", "", null, counts);
            });
        }

        private void ShopAnswer(byte kind, bool ok, string offer, string message, IEnumerable<ushort> items, Database.ShopCounts counts)
        {
            Client.SendPacket(new ShopResultPacket
            {
                Kind = kind, Success = ok, Offer = offer ?? "", Message = message ?? "",
                Items = items == null ? new int[0] : items.Select(t => (int)t).ToArray(),
                Bought = counts == null ? null : counts.Bought,
                SinceLegendary = counts == null ? null : counts.SinceLegendary
            });
        }

        private void ShopBuy(string id, int quantity, bool toGift)
        {
            var data = Manager.GameData;
            var offer = data.Shop.Find(id);
            if (offer == null || quantity < 1 || quantity > ShopRules.MaxQuantity) { ShopAnswer(ShopRules.Buy, false, id, ShopRules.WrongFormat, null, null); return; }
            if (offer.Expired(DateTime.UtcNow)) { ShopAnswer(ShopRules.Buy, false, id, ShopRules.SoldOut, null, null); return; }
            if (offer.Kind == ShopKind.Skin)
            {
                if (quantity != 1) { ShopAnswer(ShopRules.Buy, false, id, ShopRules.WrongFormat, null, null); return; }
                ShopBuySkin(offer);
                return;
            }
            var types = new Dictionary<string, ushort>(StringComparer.Ordinal);
            foreach (var name in offer.Items.Concat(offer.Rewards.SelectMany(r => r.Items)).Select(i => i.Name))
            {
                ushort t;
                if (!data.IdToObjectType.TryGetValue(name, out t) || !data.Items.ContainsKey(t)) { ShopAnswer(ShopRules.Buy, false, id, ShopRules.WrongFormat, null, null); return; }
                types[name] = t;
            }
            if (!toGift)
            {
                int free = 0;
                for (int i = 4; i < Inventory.Length; i++) if (Inventory[i] == null) free++;
                if (free < offer.MostItems * quantity) { ShopAnswer(ShopRules.Buy, false, id, ShopRules.InventoryFull, null, null); return; }
            }
            Account acc = Client.Account;
            int accId = AccountId;
            DatabaseStep(db => db.BuyShopOffer(acc, offer, quantity, toGift, n => types[n], () => logic.Behavior.Random.NextDouble()) , (r, error) =>
            {
                if (error != null) { if (Owner != null) ShopAnswer(ShopRules.Buy, false, id, ShopRules.Failed, null, null); return; }
                if (r.Refusal != null) { if (Owner != null) ShopAnswer(ShopRules.Buy, false, id, r.Refusal, null, r.Counts); return; }
                if (Owner == null)
                {
                    if (!toGift) foreach (var t in r.Items) { ushort type = t; Client.QueueDatabaseOperation(d => d.AddGift(acc.Storage, type, null)); }
                    return;
                }
                if (offer.Fame > 0) CurrentFame = acc.Stats.Fame = r.Left;
                else Credits = acc.Credits = r.Left;
                UpdateCount++;
                if (!toGift) foreach (var t in r.Items) GiveOrGift(data.Items[t], null);
                ShopAnswer(ShopRules.Buy, true, id, toGift ? ShopRules.SentToGiftChest : ShopRules.SentToInventory, r.Items, r.Counts);
            });
        }

        private void ShopBuySkin(ShopOffer offer)
        {
            SkinDesc desc;
            if (!Manager.GameData.Skins.TryGetValue((ushort)offer.Skin, out desc)) { ShopAnswer(ShopRules.Buy, false, offer.Id, ShopRules.WrongFormat, null, null); return; }
            int price;
            string refusal = SkinOnSale(desc, out price) ?? SkinLevelRefusal(desc);
            if (refusal != null) { ShopAnswer(ShopRules.Buy, false, offer.Id, refusal, null, null); return; }
            int skin = desc.ObjectType, accId = AccountId;
            Account acc = Client.Account;
            ShopSpend(false, price, db => { db.AddOwnedSkin(accId, skin); db.ReadOwnedSkins(acc); return true; }, (left, done, error) =>
            {
                if (Owner == null) return;
                if (error != null) { ShopAnswer(ShopRules.Buy, false, offer.Id, ShopRules.Failed, null, null); return; }
                if (left < 0) { ShopAnswer(ShopRules.Buy, false, offer.Id, ShopRules.NoGold, null, null); return; }
                ShopAnswer(ShopRules.Buy, true, offer.Id, string.Format(ShopRules.SkinBoughtText, desc.ObjectId), null, null);
            });
        }

        internal void ShopSpend<T>(bool fame, int price, Func<Database, T> work, Action<int, T, Exception> done)
        {
            Account acc = Client.Account;
            DatabaseStep(db =>
            {
                int left = db.TrySpend(acc, fame, price);
                return Tuple.Create(left, left >= 0 ? work(db) : default(T));
            }, (r, error) =>
            {
                int left = error != null || r == null ? -1 : r.Item1;
                if (error == null && left >= 0 && Owner != null)
                {
                    if (fame) CurrentFame = acc.Stats.Fame = left;
                    else Credits = acc.Credits = left;
                    UpdateCount++;
                }
                done(left, r == null ? default(T) : r.Item2, error);
            });
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
