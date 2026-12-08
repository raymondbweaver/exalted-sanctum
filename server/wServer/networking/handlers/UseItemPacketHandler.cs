using wServer.networking.cliPackets;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.networking.handlers
{
    internal class UseItemPacketHandler : PacketHandlerBase<UseItemPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.UseItem; }
        }

        protected override void HandlePacket(Client client, UseItemPacket packet)
        {
            int arrivedMs = LogicTicker.ServerMs;
            client.Manager.Logic.AddArrivalAction(t =>
            {
                var player = client.Player;
                if (player == null) return;
                bool ability = packet.Slot.ObjectId == player.Id && packet.Slot.SlotId == 1;
                if (ability || Player.IsQuickSlot(packet.Slot.SlotId)) Handle(player, t, packet, arrivedMs);
                else player.WhenIdle(() => Handle(player, t, packet, arrivedMs));
            });
        }

        private void Handle(Player player, RealmTime time, UseItemPacket packet, int arrivedMs)
        {
            if (player.Owner == null) return;
            if (Player.IsQuickSlot(packet.Slot.SlotId))
            {
                if (packet.Slot.ObjectId == player.Id)
                    player.UseQuickSlot(time, packet.Slot.SlotId - Player.QuickSlotBase, packet.Position);
                return;
            }
            if (packet.UseType == UseItemPacket.UseEnd)
            {
                if (packet.Slot.ObjectId == player.Id && packet.Slot.SlotId == 1)
                    player.ShurikenRelease(time, packet.Position);
                return;
            }

            player.UseItem(time, packet.Slot.ObjectId, packet.Slot.SlotId, packet.Position, arrivedMs);
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
