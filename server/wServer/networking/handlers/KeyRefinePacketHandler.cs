using wServer.networking.cliPackets;

namespace wServer.networking.handlers
{
    internal class KeyRefinePacketHandler : PacketHandlerBase<KeyRefinePacket>
    {
        public override PacketID ID
        {
            get { return PacketID.KeyRefine; }
        }

        protected override void HandlePacket(Client client, KeyRefinePacket packet)
        {
            client.Manager.Logic.AddPendingAction(t =>
            {
                byte action = packet.Action > 0 && packet.Action <= byte.MaxValue ? (byte) packet.Action : (byte) 0;
                var player = client.Player;
                if (player == null || player.Owner == null) return;
                player.WhenIdle(() => { if (player.Owner != null) player.RefineKey(packet.ObjectId, packet.SlotId, packet.ItemType, action, packet.Locked); });
            });
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
