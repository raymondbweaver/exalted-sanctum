using System;
using System.Linq;
using db;
using ExaltedSanctum.Protocol;
using wServer.networking.svrPackets;

namespace wServer.realm.entities
{
    public partial class Player
    {
        private bool giftingSkin;

        private void ShopGiftSkin(string id, string recipient)
        {
            var offer = Manager.GameData.Shop.Find(id);
            SkinDesc desc;
            recipient = (recipient ?? "").Trim();
            if (giftingSkin || offer == null || offer.Kind != ShopKind.Skin || recipient.Length < ShopRules.GiftNameMin
                || !Manager.GameData.Skins.TryGetValue((ushort)offer.Skin, out desc)) { ShopAnswer(ShopRules.Gift, false, id, ShopRules.WrongFormat, null, null); return; }
            int price = SkinRules.PriceOf(Manager.GameData.SkinPrices.Gold(desc.ObjectType), desc.UnlockSpecial, desc.NoSkinSelect);
            if (offer.Expired(DateTime.UtcNow) || desc.SetSkin || !SkinRules.ForSale(price) || SkinRules.Free(desc.ObjectType, desc.UnlockLevel))
            {
                ShopAnswer(ShopRules.Gift, false, id, ShopRules.SoldOut, null, null);
                return;
            }
            Account acc = Client.Account;
            if (string.Equals(acc.Name, recipient, StringComparison.OrdinalIgnoreCase)) { ShopAnswer(ShopRules.Gift, false, id, ShopRules.GiftNoPlayer, null, null); return; }
            int skin = desc.ObjectType;
            string giver = Name, skinName = desc.ObjectId;
            var manager = Manager;
            giftingSkin = true;
            DatabaseStep(db => db.GiftSkin(acc, recipient, skin, price), (r, error) =>
            {
                giftingSkin = false;
                if (error != null) { if (Owner != null) ShopAnswer(ShopRules.Gift, false, id, ShopRules.Failed, null, null); return; }
                if (r.Refusal != null) { if (Owner != null) ShopAnswer(ShopRules.Gift, false, id, r.Refusal, null, null); return; }
                acc.Credits = r.Left;
                if (Owner != null)
                {
                    Credits = r.Left;
                    UpdateCount++;
                    ShopAnswer(ShopRules.Gift, true, id, string.Format(ShopRules.SkinGiftedText, skinName), null, null);
                }
                var target = manager.Worlds.Values.SelectMany(w => w.Players.Values).FirstOrDefault(p => p.AccountId == r.Recipient);
                if (target == null) return;
                target.Client.QueueDatabaseOperation(d => d.ReadOwnedSkins(target.Client.Account));
                target.Client.SendPacket(new ShopResultPacket { Kind = ShopRules.Received, Success = true, Offer = id, Message = giver, Items = new[] { skin } });
            });
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
