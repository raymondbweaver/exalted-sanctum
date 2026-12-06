using wServer.networking.cliPackets;

namespace wServer.networking.handlers
{
    internal class CustomizeRequestPacketHandler : PacketHandlerBase<CustomizeRequestPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.CustomizeRequest; }
        }

        protected override void HandlePacket(Client client, CustomizeRequestPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t =>
            {
                var player = client.Player;
                if (player == null || player.Owner == null) return;
                player.Customize(packet);
            });
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
