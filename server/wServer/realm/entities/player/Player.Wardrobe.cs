using System.Linq;
using db;
using ExaltedSanctum.Protocol;
using wServer.networking.svrPackets;
using wServer.realm.worlds;

namespace wServer.realm.entities
{
    public partial class Player
    {
        private bool AtWardrobe { get { return Owner is Vault || Owner is GuildHall; } }

        public void Reskin(int skin)
        {
            if (!AtWardrobe) { SkinRefused(SkinRules.Reskin, skin, "You can only change skins at the Wardrobe."); return; }
            if (skin != 0)
            {
                SkinDesc desc;
                if (!Manager.GameData.Skins.TryGetValue((ushort)skin, out desc)) { SkinRefused(SkinRules.Reskin, skin, "Skin type is not a skin"); return; }
                if (desc.PlayerClassType != ObjectType || desc.SetSkin) { SkinRefused(SkinRules.Reskin, skin, "This skin is not for your class."); return; }
                if (!OwnsSkin(desc)) { SkinRefused(SkinRules.Reskin, skin, "You do not own this skin."); return; }
            }
            if (Skin == skin) { SkinDone(SkinRules.Reskin, skin, ""); return; }
            Skin = skin == 0 ? -1 : skin;
            UpdateCount++;
            SaveToCharacter();
            SkinDone(SkinRules.Reskin, skin, "");
        }

        public void BuySkin(int skin)
        {
            SkinDesc desc;
            if (!Manager.GameData.Skins.TryGetValue((ushort)skin, out desc)) { SkinRefused(SkinRules.Buy, skin, "Skin type is not a skin"); return; }
            int price;
            string refusal = SkinOnSale(desc, out price);
            if (refusal != null) { SkinRefused(SkinRules.Buy, skin, refusal); return; }
            if (!AtWardrobe) { SkinRefused(SkinRules.Buy, skin, "You can only buy skins at the Wardrobe."); return; }
            refusal = SkinLevelRefusal(desc);
            if (refusal != null) { SkinRefused(SkinRules.Buy, skin, refusal); return; }
            Account acc = Client.Account;
            int accId = AccountId;
            ShopSpend(false, price, db => { db.AddOwnedSkin(accId, skin); db.ReadOwnedSkins(acc); return true; }, (left, done, error) =>
            {
                if (Owner == null) return;
                if (error != null) { SkinRefused(SkinRules.Buy, skin, "The skin could not be bought, try again."); return; }
                if (left < 0) { SkinRefused(SkinRules.Buy, skin, "You do not have enough Gold."); return; }
                SkinDone(SkinRules.Buy, skin, desc.ObjectId + " has been added to your Wardrobe!");
            });
        }

        private string SkinOnSale(SkinDesc desc, out int price)
        {
            price = SkinRules.PriceOf(Manager.GameData.SkinPrices.Gold(desc.ObjectType), desc.UnlockSpecial, desc.NoSkinSelect);
            if (OwnsSkin(desc)) return "Skin purchase failed. Player already owns skin.";
            if (desc.SetSkin || !SkinRules.ForSale(price)) return "This skin is not currently purchasable.";
            return null;
        }

        private string SkinLevelRefusal(SkinDesc desc)
        {
            int cls = desc.PlayerClassType;
            var state = Client.Account.Stats.ClassStates.FirstOrDefault(s => s.ObjectType == cls);
            int best = state == null ? 0 : state.BestLevel;
            if (cls == ObjectType && Level > best) best = Level;
            return best < desc.UnlockLevel ? "Player does not meet the skin's class level requirement." : null;
        }

        private bool OwnsSkin(SkinDesc desc)
        {
            if (SkinRules.Free(desc.ObjectType, desc.UnlockLevel)) return true;
            return Client.Account.OwnedSkins.Contains(desc.ObjectType);
        }

        private void SkinRefused(byte kind, int skin, string text)
        {
            Client.SendPacket(new SkinResultPacket { Kind = kind, Success = false, SkinType = skin, Message = text });
        }

        private void SkinDone(byte kind, int skin, string text)
        {
            Client.SendPacket(new SkinResultPacket { Kind = kind, Success = true, SkinType = skin, Message = text });
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
