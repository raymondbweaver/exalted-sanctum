using db;
using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking.cliPackets;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.networking.handlers
{
    internal class InvSwapPacketHandler : PacketHandlerBase<InvSwapPacket>
    {
        private static readonly Random invRand = new Random();

        public override PacketID ID
        {
            get { return PacketID.InvSwap; }
        }

        protected override void HandlePacket(Client client, InvSwapPacket packet)
        {
            if (client.Player.Owner == null)
                return;
            if (client.Player.Paused)
                return;

            client.Manager.Logic.AddArrivalAction(t => { client.Player?.WhenIdle(() =>
            {
                if (client.Player == null || client.Player.Owner == null) return;
                int me = client.Player.Id;
                if ((Player.IsQuickSlot(packet.Obj1.SlotId) && packet.Obj1.ObjectId == me) || (Player.IsQuickSlot(packet.Obj2.SlotId) && packet.Obj2.ObjectId == me))
                {
                    client.Player.SwapQuickSlot(packet.Obj1, packet.Obj2);
                    return;
                }
                Entity en1 = client.Player.Owner.GetEntity(packet.Obj1.ObjectId);
                Entity en2 = client.Player.Owner.GetEntity(packet.Obj2.ObjectId);
                var pet = client.Player.ActivePet;
                if (pet != null && (packet.Obj1.ObjectId == pet.Id || packet.Obj2.ObjectId == pet.Id))
                {
                    client.Player.SwapPetSlot(packet);
                    return;
                }
                var con1 = en1 as IContainer;
                var con2 = en2 as IContainer;
                if (con1 == null || con2 == null || !HasSlot(con1, packet.Obj1.SlotId) || !HasSlot(con2, packet.Obj2.SlotId))
                {
                    client.Player.ResendSlots(client.Player);
                    if (en1 != null && en1 != client.Player) client.Player.ResendSlots(en1);
                    if (en2 != null && en2 != client.Player) client.Player.ResendSlots(en2);
                    client.SendPacket(new InvResultPacket { Result = -1 });
                    return;
                }

                if (con1 is Vault.GiftStorage || con2 is Vault.GiftStorage)
                {
                    ClaimGift(client, packet, en1, en2);
                    return;
                }

                if ((en1 is Player && en1 != client.Player) || (en2 is Player && en2 != client.Player))
                {
                    client.Disconnect("inventory swap with another player's inventory");
                    return;
                }
                if (!MayOpen(client.Player, en1) || !MayOpen(client.Player, en2))
                {
                    Refused(client, en1, en2);
                    return;
                }

                Item item1 = con1.Inventory[packet.Obj1.SlotId];
                Item item2 = con2.Inventory[packet.Obj2.SlotId];

                ItemData data1 = con1.Inventory.Data[packet.Obj1.SlotId];
                ItemData data2 = con2.Inventory.Data[packet.Obj2.SlotId];

                var refuses = item1 != null && con2 is Container && !((Container)con2).Accepts(item1) ? (Container)con2
                            : item2 != null && con1 is Container && !((Container)con1).Accepts(item2) ? (Container)con1 : null;
                if (refuses != null)
                {
                    client.Player.SendError(refuses.Refusal);
                    en1.UpdateCount++; en2.UpdateCount++;
                    client.Player.ResendSlots(client.Player);
                    client.SendPacket(new InvResultPacket { Result = -1 });
                    return;
                }

                bool Savespots = en1.Owner.Id == World.MARKET_ID;
                bool Savespots2 = en2.Owner.Id == World.MARKET_ID;

                if (item1 != null)
                    if (item1.AdminOnly)
                        if (!client.Account.Admin)
                            return;
                if (item2 != null)
                    if (item2.AdminOnly)
                        if (!client.Account.Admin)
                            return;

                if (en1.Dist(en2) > 1)
                {
                    if (en1 is Player)
                        (en1 as Player).Client.SendPacket(new InvResultPacket
                        {
                            Result = -1
                        });
                    else if (en2 is Player)
                        (en2 as Player).Client.SendPacket(new InvResultPacket
                        {
                            Result = -1
                        });
                    en1.UpdateCount++;
                    en2.UpdateCount++;
                    return;
                }

                if (!IsValid(item1, item2, con1, con2, packet, client))
                {
                    client.Disconnect("invalid inventory swap");
                    return;
                }

                Func<ushort, bool> publicBag = t => t == 0x0501 || wServer.logic.loot.LootBagPolicy.IsPublicBag(t);

                if (!publicBag(en1.ObjectType) && !publicBag(en2.ObjectType) &&
                    Merge(client.Manager.GameData, con1, packet.Obj1.SlotId, con2, packet.Obj2.SlotId))
                {
                    en1.UpdateCount++;
                    en2.UpdateCount++;
                    foreach (var en in new[] { en1, en2 }.Distinct())
                        if (en is Player) (en as Player).Client.SendPacket(new InvResultPacket { Result = 0 });
                    return;
                }

                if ((item1 != null && (item1.Soulbound || (data1 != null && data1.Soulbound)) && (en2 as Container)?.RefusesSoulbound == true) ||
                    (item2 != null && (item2.Soulbound || (data2 != null && data2.Soulbound)) && (en1 as Container)?.RefusesSoulbound == true))
                {
                    Refused(client, en1, en2);
                    return;
                }

                con1.Inventory.Data[packet.Obj1.SlotId] = data2;
                con2.Inventory.Data[packet.Obj2.SlotId] = data1;

                con1.Inventory[packet.Obj1.SlotId] = item2;
                con2.Inventory[packet.Obj2.SlotId] = item1;

                en1.UpdateCount++;
                en2.UpdateCount++;

                if (en1 is Player)
                {
                    if (Savespots)
                        (en1 as Player).Client.Save();
                    (en1 as Player).CalculateBoost();
                    (en1 as Player).Client.SendPacket(new InvResultPacket { Result = 0 });
                }
                if (en2 is Player)
                {
                    if (Savespots2)
                        (en2 as Player).Client.Save();
                    (en2 as Player).CalculateBoost();
                    (en2 as Player).Client.SendPacket(new InvResultPacket { Result = 0 });
                }

                if (!(en2 is Player))
                {
                    var con = en2 as Container;
                }
            }); });
        }

        private static bool HasSlot(IContainer con, int slot) { return slot >= 0 && slot < con.Inventory.Length; }

        private static bool MayOpen(Player player, Entity en)
        {
            if (en == player) return true;
            var bag = en as Container;
            if (bag == null) return false;
            if (bag.BagOwners?.Length > 0 && Array.IndexOf(bag.BagOwners, player.AccountId) < 0) return false;
            return UsePortalPacketHandler.InReach(player, en, "InvSwap with " + en.Name);
        }

        private static bool Merge(XmlData data, IContainer con1, int slot1, IContainer con2, int slot2)
        {
            Item from = con1.Inventory[slot1], to = con2.Inventory[slot2];
            if (from == null || to == null || from.StackKind == null || from.StackKind != to.StackKind || to.Quantity >= to.StackLimit) return false;
            int total = from.Quantity + to.Quantity, into = Math.Min(total, to.StackLimit), left = total - into;
            ushort intoType, leftType = 0;
            if (!data.IdToObjectType.TryGetValue(to.StackName(into), out intoType)) return false;
            if (left > 0 && !data.IdToObjectType.TryGetValue(from.StackName(left), out leftType)) return false;
            con2.Inventory[slot2] = data.Items[intoType];
            if (con2.Inventory.Data[slot2] == null) con2.Inventory.Data[slot2] = con1.Inventory.Data[slot1];
            con1.Inventory[slot1] = left > 0 ? data.Items[leftType] : null;
            if (left == 0) con1.Inventory.Data[slot1] = null;
            return true;
        }

        private static void ClaimGift(Client client, InvSwapPacket packet, Entity en1, Entity en2)
        {
            Player player = client.Player;
            var chest = en1 as Vault.GiftStorage;
            int slot = packet.Obj1.SlotId, to = packet.Obj2.SlotId;
            Item item = chest?.Inventory[slot];
            string error = null;
            bool ok = false;
            if (en2 is Vault.GiftStorage) error = Vault.GiftStorage.NoStoring;
            else if (en2 != player) error = "Gifts can only be taken into your inventory.";
            else if (player.Dist(chest) > Vault.VaultStorage.Range || item == null || item.ObjectType != (ushort)packet.Obj1.ObjectType ||
                     player.Inventory[to] != null || !player.AuditItem(item, to))
                ok = false;
            else
            {
                int id = chest.GiftId(slot), accId = client.Account.AccountId;
                ItemData data = chest.Inventory.Data[slot];
                player.DatabaseStep(db => db.DeleteGift(accId, id), (deleted, ex) =>
                {
                    if (ex != null) log4net.LogManager.GetLogger(typeof(InvSwapPacketHandler)).Error("gift claim " + id, ex);
                    int now = chest.SlotOf(id);
                    if (!deleted)
                    {
                        if (ex == null)
                        {
                            player.SendError(chest.Spoils ? "That gift has expired or was already claimed." : "That gift was already claimed.");
                            if (now >= 0) chest.Remove(now);
                        }
                        Refused(client, en1, en2);
                        return;
                    }
                    if (now >= 0) chest.Remove(now);
                    if (player.Owner != null && player.Inventory[to] == null)
                    {
                        player.Inventory[to] = item;
                        player.Inventory.Data[to] = data;
                    }
                    else player.GiveOrGift(item, data);
                    if (!chest.Spoils) player.GiftClaimed();
                    player.CalculateBoost();
                    player.UpdateCount++;
                    client.Save();
                    client.SendPacket(new InvResultPacket { Result = 0 });
                });
                return;
            }
            if (error != null) player.SendError(error);
            Refused(client, en1, en2);
        }

        private static void Refused(Client client, Entity en1, Entity en2)
        {
            if (client.Player == null) return;
            en1.UpdateCount++;
            en2.UpdateCount++;
            client.Player.ResendSlots(client.Player);
            client.SendPacket(new InvResultPacket { Result = -1 });
        }

        private bool IsValid(Item item1, Item item2, IContainer con1, IContainer con2, InvSwapPacket packet,
            Client client)
        {
            if (con2 is Container)
            {
                if (!(con1 is Player) || con1.AuditItem(item2, packet.Obj1.SlotId)) return true;
                log4net.LogManager.GetLogger(typeof(InvSwapPacketHandler)).WarnFormat("{0}: {1} from a container into equipment slot {2} failed the item audit", client.Describe(), item2.ObjectId, packet.Obj1.SlotId);
                return false;
            }

            bool ret = false;

            if (con1 is Container)
            {
                ret = con2.AuditItem(item1, packet.Obj2.SlotId);

                if (!ret)
                {
                    if (client != null)
                        client.Disconnect("inventory swap failed the item audit");
                    foreach (Player player in client.Player.Owner.Players.Values)
                        if (player.Client.Account.Rank >= 6)
                            player.SendInfo(
                                String.Format(
                                    "Cheat engine detected for player {0},\nInvalid InvSwap. {1} instead of {2}",
                                    client.Player.Name,
                                    client.Manager.GameData.Items[(ushort)packet.Obj1.ObjectType].ObjectId,
                                    item1.ObjectId));
                }
            }
            if (con1 is Player && con2 is Player)
            {
                ret = con1.AuditItem(item1, packet.Obj2.SlotId) && con2.AuditItem(item2, packet.Obj1.SlotId);

                if (!ret)
                {
                    if (client != null)
                        client.Disconnect("inventory swap failed the item audit");
                    foreach (Player player in client.Player.Owner.Players.Values)
                        if (player.Client.Account.Rank >= 6)
                            player.SendInfo(
                                String.Format(
                                    "Cheat engine detected for player {0},\nInvalid InvSwap. {1} instead of {2}",
                                    client.Player.Name, item1.ObjectId,
                                    client.Manager.GameData.Items[(ushort)packet.Obj2.ObjectType].ObjectId));
                }
            }

            return ret;
        }
    }
}
// Last modified by raymond at 2:02 AM EST December 21st, 2026
