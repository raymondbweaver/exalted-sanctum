using wServer.networking.cliPackets;

namespace wServer.networking.handlers
{
    internal class EnchantRequestPacketHandler : PacketHandlerBase<EnchantRequestPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.EnchantRequest; }
        }

        protected override void HandlePacket(Client client, EnchantRequestPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t =>
            {
                var player = client.Player;
                if (player == null || player.Owner == null) return;
                player.Enchant(packet.Mode, packet.Slot, packet.ObjectType, packet.LockMask, packet.ArtifactSlot, packet.ArtifactType, packet.ArtifactFrom);
            });
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
