using db;
using Char = db.Char;
using System;
using System.Collections.Generic;
using wServer.networking.cliPackets;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.networking.handlers
{
    internal class MarketTradePacketHandler : PacketHandlerBase<MarketTradePacket>
    {
        public override PacketID ID
        {
            get { return PacketID.MarketTrade; }
        }

        protected override void HandlePacket(Client client, MarketTradePacket packet)
        {
            client.Manager.Logic.AddPendingAction(t => client.Player?.WhenIdle(() => Handle(client.Player, t, packet.TradeId)));
        }

        private void Handle(Player player, RealmTime time, int tradeId)
        {
            if (player == null || player.Owner == null || player.trade != null) return;
            if (player.Seasonal) { MarketCreatePacketHandler.Refuse(player, MarketCreatePacketHandler.NoSeasonal); return; }

            var acc = player.Client.Account;
            player.DatabaseStep(db => db.GetOffer(tradeId, acc), (offer, e) =>
            {
                if (player.Owner == null || player.trade != null) return;
                if (e != null) MarketCreatePacketHandler.Refuse(player, "The marketplace is busy, try again");
                else Trade(player, tradeId, offer);
            });
        }

        private void Trade(Player player, int tradeId, Offer offer)
        {
            if (offer == null) Answer(player, false, "Trade no longer exists");
            else if (!offer.Mine) Buy(player, tradeId, offer);
            else if (offer.Status != 0) Collect(player, tradeId, offer);
            else Cancel(player, tradeId);
        }

        private static void Answer(Player player, bool success, string message)
        {
            player.Client.SendPacket(new MarketTradeResultPacket { Success = success, ResultMessage = message });
        }

        private void Buy(Player player, int tradeId, Offer offer)
        {
            if (offer.Status != 0)
            {
                Answer(player, false, "Must be trade owner to collect items");
                return;
            }
            var paidData = new ItemData[offer.RequestItems.Length];
            List<int> paidSlots = PaymentSlots(player, offer, paidData);
            if (paidSlots == null)
            {
                Answer(player, false, "Invalid items for trade");
                return;
            }
            if (FreeSlots(player) + paidSlots.Count < offer.OfferItems.Length)
            {
                Answer(player, false, "Not enough space for trade");
                return;
            }
            var before = Backup(player);
            var saved = player.SavedNow();
            string paidJson = ItemDataList.GetJson(paidData);
            foreach (var i in paidSlots)
            {
                player.Inventory[i] = null;
                player.Inventory.Data[i] = null;
            }
            PutInFreeSlots(player, offer.OfferItems, offer.OfferData);
            Commit(player, before, saved, (db, acc, snapshot) => db.BuyOffer(tradeId, acc, snapshot, paidJson), "Trade no longer exists", () =>
            {
                Answer(player, true, "Successfully completed trade");
                foreach (var i in player.Client.Manager.Clients.Values)
                    if (i != null && i.Account != null && i.Player != null && i.Account.AccountId == offer.AccId)
                    {
                        i.Player.SendNotice(NoticeType.Global, "A user has just purchased one of your open trades");
                        i.Player.SendInfo("Marketplace: A user have just purchased one of your open trades");
                    }
            });
        }

        private static List<int> PaymentSlots(Player player, Offer offer, ItemData[] paidData)
        {
            var slots = new List<int>();
            for (int i = 0; i < offer.RequestItems.Length; i++)
            {
                Item requestItem = player.Manager.GameData.SavedItem(offer.RequestItems[i]);
                int slot = -1;
                for (int p = 4; p < player.Inventory.Length && slot < 0; p++)
                {
                    if (slots.Contains(p) || player.Inventory[p] == null || player.Inventory[p] != requestItem)
                        continue;
                    ItemData data = player.Inventory.Data[p];
                    if (!requestItem.Soulbound && (data == null || !data.Soulbound)) slot = p;
                }
                if (slot < 0) return null;
                slots.Add(slot);
                paidData[i] = player.Inventory.Data[slot];
            }
            return slots;
        }

        private static int FreeSlots(Player player)
        {
            int free = 0;
            for (int i = 4; i < player.Inventory.Length; i++)
                if (player.Inventory[i] == null)
                    free++;
            return free;
        }

        private static void PutInFreeSlots(Player player, ushort[] items, ItemData[] data)
        {
            var retrievingItems = new Queue<ushort>(items);
            var retrievingData = new Queue<ItemData>(data);
            for (int i = 4; i < player.Inventory.Length; i++)
            {
                if (player.Inventory[i] != null)
                    continue;
                player.Inventory[i] = player.Manager.GameData.SavedItem(retrievingItems.Dequeue());
                player.Inventory.Data[i] = retrievingData.Dequeue();
                if (retrievingItems.Count == 0)
                    break;
            }
        }

        private void Collect(Player player, int tradeId, Offer offer)
        {
            int status = offer.Status;
            ushort[] items = status == 1 ? offer.OfferItems : offer.RequestItems;
            if (FreeSlots(player) < items.Length)
            {
                Answer(player, false, "Not enough space to collect items");
                return;
            }
            var before = Backup(player);
            var saved = player.SavedNow();
            PutInFreeSlots(player, items, status == 1 ? offer.OfferData : offer.RequestData);
            Commit(player, before, saved, (db, acc, snapshot) => db.CollectOffer(tradeId, status, acc, snapshot), "Trade no longer exists",
                () => Answer(player, true, "Successfully collected items"));
        }

        private static void Cancel(Player player, int tradeId)
        {
            int accId = player.AccountId;
            player.DatabaseStep(db => db.CancelOffer(tradeId, accId), (closed, e) =>
            {
                if (e != null) MarketCreatePacketHandler.log.Error("Market cancel failed for " + player.Client.Describe(), e);
                Answer(player, closed, closed ? "Successfully closed trade" : "Trade could not be closed");
            });
        }

        private static InventoryBackup Backup(Player player)
        {
            var backup = new InventoryBackup { Items = new Item[player.Inventory.Length], Data = new ItemData[player.Inventory.Length] };
            for (int i = 0; i < backup.Items.Length; i++) { backup.Items[i] = player.Inventory[i]; backup.Data[i] = player.Inventory.Data[i]; }
            return backup;
        }

        private sealed class InventoryBackup
        {
            public Item[] Items;
            public ItemData[] Data;
        }

        private static void Commit(Player player, InventoryBackup before, Char saved, Func<Database, Account, Char, bool> work, string lostMessage, Action done)
        {
            player.SaveToCharacter();
            var acc = player.Client.Account;
            var snapshot = player.Client.Character.Snapshot();
            long version = player.Client.NextVersion();
            player.DatabaseStep(db =>
            {
                player.Client.WriteTrades(db);
                bool written = work(db, acc, snapshot);
                if (written) player.Client.WroteVersion(version);
                return written;
            }, (ok, e) =>
            {
                if (e != null) MarketCreatePacketHandler.log.Error("Market transaction failed for " + player.Client.Describe(), e);
                if (ok)
                {
                    player.UpdateCount++;
                    done();
                    return;
                }
                if (player.Owner == null || player.Client.SavesClosed) { MarketCreatePacketHandler.LogTooLate(player); return; }
                for (int i = 0; i < before.Items.Length; i++) { player.Inventory[i] = before.Items[i]; player.Inventory.Data[i] = before.Data[i]; }
                player.SaveToCharacter();
                player.UpdateCount++;
                MarketCreatePacketHandler.Refuse(player, e != null ? "The trade could not be saved, try again" : lostMessage);
            });
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
