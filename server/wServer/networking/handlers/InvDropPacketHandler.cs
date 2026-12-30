using db;
using System;
using System.Linq;
using wServer.logic.loot;
using wServer.networking.cliPackets;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.networking.handlers
{
    internal class InvDropPacketHandler : PacketHandlerBase<InvDropPacket>
    {
        private static Random invRand => wServer.logic.Behavior.Random;

        public override PacketID ID
        {
            get { return PacketID.InvDrop; }
        }

        protected override void HandlePacket(Client client, InvDropPacket packet)
        {
            Action<RealmTime> drop = t => client.Player?.WhenIdle(() =>
            {
                if (client.Player == null || client.Player.Owner == null)
                    return;
                if (client.Player.Paused)
                    return;

                Handle(client.Player, packet.Slot.SlotId, packet.Slot.ObjectId);
            });
            client.Manager.Logic.AddArrivalAction(drop);
        }

        private void Handle(Player player, int slot, int objId)
        {
            const ushort NORM_BAG = 0x0500;
            const ushort SOUL_BAG = 0x0503;
            const int BAG_SIZE = 80;

            const ushort LIFETIME = 1000*60;

            Entity obj = player.Owner.GetEntity(objId);
            if (obj == null)
            {
                player.Client.SendPacket(new InvResultPacket { Result = 0 });
                return;
            }

            if (obj != player)
                return;

            Item item;
            ItemData data = null;
            if (Player.IsQuickSlot(slot))
            {
                item = player.TakeQuickForDrop(slot - Player.QuickSlotBase);
                if (item == null)
                {
                    player.ResendSlots(player);
                    player.Client.SendPacket(new InvResultPacket { Result = -1 });
                    return;
                }
            }
            else
            {
                IContainer con = (obj as IContainer);
                if (con == null || slot < 0 || slot >= con.Inventory.Length) return;
                if (con.Inventory[slot] == null)
                {
                    player.Client.SendPacket(new InvResultPacket {Result = 0});
                    return;
                }

                item = con.Inventory[slot];
                if (item.Sealed)
                {
                    player.SendError("This item is sealed and cannot be dropped.");
                    player.ResendSlots(player);
                    player.Client.SendPacket(new InvResultPacket { Result = -1 });
                    return;
                }
                data = con.Inventory.Data[slot];
                con.Inventory[slot] = null;
                con.Inventory.Data[slot] = null;
                player.UpdateCount++;
            }

            bool soulbound = item.Soulbound || (data != null && data.Soulbound);
            bool own = LootBagPolicy.DropIsPrivate(soulbound, item.Tier,
                Array.IndexOf(TierLoot.WeaponT, item.SlotType) >= 0 || Array.IndexOf(TierLoot.ArmorT, item.SlotType) >= 0,
                Array.IndexOf(TierLoot.AbilityT, item.SlotType) >= 0 || Array.IndexOf(TierLoot.RingT, item.SlotType) >= 0, item.BagType);

            Container container = BagUnder(player, soulbound, own);
            int slotIn = container == null ? -1 : Array.IndexOf(container.Inventory.Take(8).ToArray(), null);
            if (container == null)
            {
                container = new Container(player.Manager, own ? SOUL_BAG : NORM_BAG, LIFETIME, true);
                if (own) container.BagOwners = new[] {player.AccountId};
                container.Move(player.X + (float) ((invRand.NextDouble()*2 - 1)*0.5),
                    player.Y + (float) ((invRand.NextDouble()*2 - 1)*0.5));
                container.Size = BAG_SIZE;
                container.Inventory[0] = item;
                container.Inventory.Data[0] = data;
                player.Owner.EnterWorld(container);
            }
            else
            {
                container.Inventory[slotIn] = item;
                container.Inventory.Data[slotIn] = data;
                container.UpdateCount++;
            }
            player.Client.Save();

            player.Client.SendPacket(new InvResultPacket {Result = 0});
        }

        private static Container BagUnder(Player player, bool soulbound, bool own)
        {
            Container best = null, mineBest = null;
            double bestDist = 1, mineDist = 1;
            bool anyPublic = false;
            foreach (var en in player.Owner.EnemiesCollision.HitTest(player.X, player.Y, 1))
            {
                var bag = en as Container;
                if (bag == null || !bag.IsLootBag || bag.Permanent || bag.Owner != player.Owner) continue;
                double d = player.Dist(bag);
                if (d > 1) continue;
                bool mine = bag.BagOwners.Length == 1 && bag.BagOwners[0] == player.AccountId && bag.TakesSoulbound;
                bool seen = bag.BagOwners.Length == 0 || Array.IndexOf(bag.BagOwners, player.AccountId) >= 0;
                bool room = bag.Inventory.Take(8).Any(i => i == null);
                if (!own && !soulbound && seen && bag.RefusesSoulbound)
                {
                    anyPublic = true;
                    if (room && d <= bestDist) { best = bag; bestDist = d; }
                }
                else if (mine && room && (own || bag.TakesNormal) && d <= mineDist) { mineBest = bag; mineDist = d; }
            }
            return own || soulbound ? mineBest : anyPublic ? best : mineBest;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
