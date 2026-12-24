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
            if (offer == null)
            {
                player.Client.SendPacket(new MarketTradeResultPacket
                {
                    Success = false,
                    ResultMessage = "Trade no longer exists"
                });
                return;
            }
            if (!offer.Mine)
            {
                if (offer.Status != 0)
                {
                    player.Client.SendPacket(new MarketTradeResultPacket
                    {
                        Success = false,
                        ResultMessage = "Must be trade owner to collect items"
                    });
                    return;
                }
                List<int> matchedSlots = new List<int>();
                var paidData = new ItemData[offer.RequestItems.Length];
                for (int i = 0; i < offer.RequestItems.Length; i++)
                {
                    Item requestItem = player.Manager.GameData.Items[offer.RequestItems[i]];
                    bool success = false;
                    for (int p = 4; p < player.Inventory.Length; p++)
                    {
                        if (matchedSlots.Contains(p) || player.Inventory[p] == null || player.Inventory[p] != requestItem)
                            continue;
                        Item myItem = player.Inventory[p];
                        ItemData myData = player.Inventory.Data[p];
                        if (myItem.Soulbound || (myData != null && myData.Soulbound))
                            continue;
                        success = true;
                        matchedSlots.Add(p);
                        paidData[i] = myData;
                        break;
                    }
                    if (!success)
                    {
                        player.Client.SendPacket(new MarketTradeResultPacket
                        {
                            Success = false,
                            ResultMessage = "Invalid items for trade"
                        });
                        return;
                    }
                }
                int availableSlots = 0;
                for (int i = 4; i < player.Inventory.Length; i++)
                    if (player.Inventory[i] == null || matchedSlots.Contains(i))
                        availableSlots++;
                if (availableSlots < offer.OfferItems.Length)
                {
                    player.Client.SendPacket(new MarketTradeResultPacket
                    {
                        Success = false,
                        ResultMessage = "Not enough space for trade"
                    });
                    return;
                }
                else
                {
                    var before = Backup(player);
                    var saved = player.SavedNow();
                    string paidJson = ItemDataList.GetJson(paidData);
                    foreach (var i in matchedSlots)
                    {
                        player.Inventory[i] = null;
                        player.Inventory.Data[i] = null;
                    }
                    Queue<ushort> retrievingItems = new Queue<ushort>(offer.OfferItems);
                    Queue<ItemData> retrievingData = new Queue<ItemData>(offer.OfferData);
                    for (int i = 4; i < player.Inventory.Length; i++)
                    {
                        if (player.Inventory[i] != null)
                            continue;
                        player.Inventory[i] = player.Manager.GameData.Items[retrievingItems.Dequeue()];
                        player.Inventory.Data[i] = retrievingData.Dequeue();
                        if (retrievingItems.Count == 0)
                            break;
                    }
                    Commit(player, before, saved, (db, acc, snapshot) => db.BuyOffer(tradeId, acc, snapshot, paidJson), "Trade no longer exists", () =>
                    {
                        player.Client.SendPacket(new MarketTradeResultPacket
                        {
                            Success = true,
                            ResultMessage = "Successfully completed trade"
                        });
                        foreach (var i in player.Client.Manager.Clients.Values)
                            if (i != null && i.Account != null && i.Player != null && i.Account.AccountId == offer.AccId)
                            {
                                i.Player.SendNotice(NoticeType.Global, "A user has just purchased one of your open trades");
                                i.Player.SendInfo("Marketplace: A user have just purchased one of your open trades");
                            }
                    });
                }
            }
            else if (offer.Status != 0)
            {
                int available = 0;
                for (int i = 4; i < player.Inventory.Length; i++)
                    if (player.Inventory[i] == null)
                        available++;
                if (available < (offer.Status == 1 ? offer.OfferItems.Length : offer.RequestItems.Length))
                    player.Client.SendPacket(new MarketTradeResultPacket
                    {
                        Success = false,
                        ResultMessage = "Not enough space to collect items"
                    });
                else
                {
                    var before = Backup(player);
                    var saved = player.SavedNow();
                    Queue<ushort> retrievingItems = new Queue<ushort>(offer.Status == 1 ? offer.OfferItems : offer.RequestItems);
                    Queue<ItemData> retrievingData = new Queue<ItemData>(offer.Status == 1 ? offer.OfferData : offer.RequestData);
                    for (int i = 4; i < player.Inventory.Length; i++)
                    {
                        if (player.Inventory[i] != null)
                            continue;
                        player.Inventory[i] = player.Manager.GameData.Items[retrievingItems.Dequeue()];
                        player.Inventory.Data[i] = retrievingData.Dequeue();
                        if (retrievingItems.Count == 0)
                            break;
                    }
                    int status = offer.Status;
                    Commit(player, before, saved, (db, acc, snapshot) => db.CollectOffer(tradeId, status, acc, snapshot), "Trade no longer exists", () =>
                        player.Client.SendPacket(new MarketTradeResultPacket
                        {
                            Success = true,
                            ResultMessage = "Successfully collected items"
                        }));
                }
            }
            else
            {
                int accId = player.AccountId;
                player.DatabaseStep(db => db.CancelOffer(tradeId, accId), (closed, e) =>
                {
                    if (e != null) MarketCreatePacketHandler.log.Error("Market cancel failed for " + player.Client.Describe(), e);
                    player.Client.SendPacket(new MarketTradeResultPacket
                    {
                        Success = closed,
                        ResultMessage = closed ? "Successfully closed trade" : "Trade could not be closed"
                    });
                });
            }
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
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
