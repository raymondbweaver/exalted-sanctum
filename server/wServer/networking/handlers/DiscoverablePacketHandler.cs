using wServer.networking.cliPackets;

namespace wServer.networking.handlers
{
    internal class DiscoverablePacketHandler : PacketHandlerBase<DiscoverablePacket>
    {
        public override PacketID ID
        {
            get { return PacketID.Discoverable; }
        }

        protected override void HandlePacket(Client client, DiscoverablePacket packet)
        {
            client.Manager.Logic.AddPendingAction(t =>
            {
                var player = client.Player;
                if (player == null) return;
                player.SetDiscoverable(packet.Visible, packet.Icon);
            });
        }
    }
}
// Last modified by raymond at 6:35 PM EST December 17th, 2026
