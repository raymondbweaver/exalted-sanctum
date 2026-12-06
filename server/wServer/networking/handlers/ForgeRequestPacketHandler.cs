using wServer.networking.cliPackets;

namespace wServer.networking.handlers
{
    internal class ForgeRequestPacketHandler : PacketHandlerBase<ForgeRequestPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.ForgeRequest; }
        }

        protected override void HandlePacket(Client client, ForgeRequestPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t =>
            {
                var player = client.Player;
                if (player == null || player.Owner == null) return;
                player.Forge(packet.Mode, packet.Target, packet.Offers ?? new ObjectSlot[0]);
            });
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
