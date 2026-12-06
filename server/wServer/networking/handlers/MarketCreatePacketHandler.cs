using db;
using log4net;
using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking.cliPackets;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.networking.handlers
{
    internal class MarketCreatePacketHandler : PacketHandlerBase<MarketCreatePacket>
    {
        internal static readonly ILog log = LogManager.GetLogger(typeof(MarketCreatePacketHandler));

        public override PacketID ID
        {
            get { return PacketID.MarketCreate; }
        }

        protected override void HandlePacket(Client client, MarketCreatePacket packet)
        {
            client.Manager.Logic.AddPendingAction(t => client.Player?.WhenIdle(() => Handle(client.Player, t, packet.IncludedSlots, packet.RequestItems, packet.RequestDatas)));
        }

        internal static bool AtMarketplace(Player player)
        {
            return player.Owner.StaticObjects.Values.Any(o => o.ObjectDesc != null && o.ObjectDesc.Class == "MarketplaceGround" && o.Dist(player) <= 1.5);
        }

        internal static void Refuse(Player player, string message)
        {
            player.Client.SendPacket(new MarketTradeResultPacket { Success = false, ResultMessage = message });
        }

        private void Handle(Player player, RealmTime time, int[] slots, int[] items, ItemData[] datas)
        {
            if (player == null || player.Owner == null || player.trade != null) return;

            if (!AtMarketplace(player)) { Refuse(player, "Stand at the marketplace in the Cloth Bazaar to trade"); return; }
            if (slots.Length == 0 || items.Length == 0) { Refuse(player, "No items were put up for trade"); return; }
            if (slots.Length > 8 || items.Length > 8) { Refuse(player, "Please only use 8 or less items!"); return; }
            if (datas.Length != 0 && datas.Length != items.Length) { Refuse(player, "Invalid items for trade"); return; }

            if (slots.Distinct().Count() != slots.Length) { Refuse(player, "Invalid items for trade"); return; }
            foreach (var i in slots)
            {
                if (i < 4 || i >= player.Inventory.Length || player.Inventory[i] == null) { Refuse(player, "Invalid items for trade"); return; }
                var data = player.Inventory.Data[i];
                if (player.Inventory[i].Soulbound || (data != null && data.Soulbound)) { Refuse(player, "Soulbound items cannot be traded"); return; }
                if (player.Inventory[i].ObjectType == 0xa22 || player.Inventory[i].ObjectType == 0xa23) { Refuse(player, "Please don't use Health or Magic Pots!"); return; }
            }
            foreach (var i in items)
            {
                Item wanted;
                if (i < 0 || i > ushort.MaxValue || !player.Manager.GameData.Items.TryGetValue((ushort)i, out wanted)) { Refuse(player, "Invalid items for trade"); return; }
                if (wanted.Soulbound) { Refuse(player, "Soulbound items cannot be traded"); return; }
                if (i == 0xa22 || i == 0xa23) { Refuse(player, "Please don't use Health or Magic Pots!"); return; }
            }

            List<ushort> requestItemList = items.Select(i => (ushort)i).ToList();
            List<ushort> offerItems = new List<ushort>();
            List<ItemData> offerDatas = new List<ItemData>();
            var removed = new List<Item>();
            var acc = player.Client.Account;
            var before = player.SavedNow();
            foreach (var i in slots)
            {
                removed.Add(player.Inventory[i]);
                offerItems.Add(player.Inventory[i].ObjectType);
                offerDatas.Add(player.Inventory.Data[i]);
                player.Inventory[i] = null;
                player.Inventory.Data[i] = null;
            }

            Offer offer = new Offer();
            offer.Status = 0;
            offer.OfferItems = offerItems.ToArray();
            offer.OfferData = offerDatas.ToArray();
            offer.RequestItems = requestItemList.ToArray();
            offer.RequestData = datas.Length == items.Length ? datas : new ItemData[items.Length];

            player.SaveToCharacter();
            var snapshot = player.Client.Character.Snapshot();
            player.UpdateCount++;
            player.DatabaseStep(db => { db.CreateOffer(acc, snapshot, offer); return true; }, (saved, e) =>
            {
                if (e != null)
                {
                    log.Error("Market listing failed for " + player.Client.Describe(), e);
                    if (player.Owner == null) { player.SaveAgain(acc, before); return; }
                    for (int n = 0; n < slots.Length; n++)
                    {
                        if (player.Inventory[slots[n]] == null)
                        {
                            player.Inventory[slots[n]] = removed[n];
                            player.Inventory.Data[slots[n]] = offerDatas[n];
                        }
                        else player.GiveOrGift(removed[n], offerDatas[n]);
                    }
                    player.SaveToCharacter();
                    player.UpdateCount++;
                    Refuse(player, "The trade could not be saved, try again");
                    return;
                }
                Listed(player);
            });
        }

        private static void Listed(Player player)
        {
            player.Client.SendPacket(new MarketTradeResultPacket
            {
                Success = true,
                ResultMessage = "Successfully added trade"
            });
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
