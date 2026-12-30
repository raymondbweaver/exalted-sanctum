using System.Linq;
using db;
using wServer.networking.svrPackets;
using wServer.realm.worlds;

namespace wServer.realm.entities
{
    public partial class Player
    {
        public const float SwitcherRange = 2f;

        public int SeasonId { get { return client.Account == null ? 0 : client.Account.CharacterSeason; } }

        public bool Seasonal { get { return SeasonId != 0; } }

        public StorageOwner Storage { get { return new StorageOwner(AccountId, SeasonId); } }

        private bool converting;

        public string ConvertToRegular()
        {
            if (!Seasonal) return "It is regular character, can't convert";
            if (!(Owner is Nexus) || !NearSwitcher()) return "Stand at the Character Changer to convert your character";
            if (converting || connecting_Paused != 0) return "Your character is already being converted";
            if (tradeTarget != null) return "You cannot convert your character while trading";
            converting = true;
            for (int i = 0; i < Inventory.Length; i++)
            {
                ushort to;
                if (Inventory[i] == null || !Manager.GameData.SeasonEndSwaps.TryGetValue(Inventory[i].ObjectType, out to)) continue;
                Item made;
                Inventory[i] = Manager.GameData.Items.TryGetValue(to, out made) ? made : null;
            }
            UpdateCount++;
            client.Save();
            int accId = AccountId, charId = client.Character.CharacterId;
            var swaps = Manager.GameData.SeasonEndSwaps;
            DatabaseStep(db => db.ConvertCharacter(accId, charId, swaps), (done, error) =>
            {
                converting = false;
                if (error != null || !done) { SendNotice(NoticeType.Error, "Your character could not be converted, try again."); return; }
                log.InfoFormat("Converted: {0} is a regular character now", client.Describe());
                SendInfo("Your character is no longer Seasonal. It got changed into Regular character.");
                client.Reconnect(new ReconnectPacket { Host = "", Port = Program.Port, GameId = World.NEXUS_ID, Name = "Nexus", Key = Empty<byte>.Array });
            });
            return null;
        }

        private bool NearSwitcher()
        {
            var map = Owner.Map;
            int r = (int)System.Math.Ceiling(SwitcherRange);
            for (int x = (int)X - r; x <= (int)X + r; x++)
                for (int y = (int)Y - r; y <= (int)Y + r; y++)
                {
                    if (x < 0 || y < 0 || x >= map.Width || y >= map.Height) continue;
                    ObjectDesc desc;
                    ushort type = map[x, y].ObjType;
                    if (type == 0 || !Manager.GameData.ObjectDescs.TryGetValue(type, out desc) || desc.Class != "SeasonalitySwitcher") continue;
                    float dx = x + 0.5f - X, dy = y + 0.5f - Y;
                    if (dx * dx + dy * dy <= SwitcherRange * SwitcherRange) return true;
                }
            return Owner.StaticObjects.Values.Any(o => o.ObjectDesc != null && o.ObjectDesc.Class == "SeasonalitySwitcher" && this.Dist(o) <= SwitcherRange);
        }

        private void TellSeasonEnded()
        {
            var ended = client.SeasonEnded;
            if (ended == null) return;
            client.SeasonEnded = null;
            SendInfo("The season has ended. " + (ended.Characters > 0 ? "Your Seasonal Characters are regular characters now. " : "") +
                     (ended.Spoils > 0 ? "Your Seasonal Vault's items are in the Seasonal Spoils. " : "") + (ended.Gifts > 0 ? "Your Seasonal Gifts and potions are in the Gift Chest." : ""));
        }

        private const int RackExpansion = 12;

        private bool ExpandPotionRack(Item item, ItemData data, int slot)
        {
            const string Full = "You reached maximum size of seasonal potion container";
            if (!Seasonal) { SendError("Only Seasonal Character"); return false; }
            var vault = Owner as Vault;
            if (vault != null && vault.HasPotionRack)
            {
                if (!vault.ExpandPotionRack(RackExpansion)) { SendError(Full); return false; }
                SendInfo("Your Seasonal Potion Rack has " + RackExpansion + " more slots.");
                return true;
            }
            var storage = Storage;
            int first = Manager.GameData.PotionRackSizes[0];
            DatabaseStep(db =>
            {
                int size;
                var types = db.ReadPotions(storage, out size);
                size = (size > 0 ? size : first) + RackExpansion;
                if (size > Database.PotionSlots) return false;
                db.SavePotions(storage, types.Take(size).ToArray());
                return true;
            }, (grown, error) =>
            {
                if (error == null && grown) { SendInfo("Your Seasonal Potion Rack has " + RackExpansion + " more slots."); return; }
                GiveOrGift(item, data, slot);
                SendError(error != null ? "The rack could not be expanded, try again." : Full);
            });
            return true;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
