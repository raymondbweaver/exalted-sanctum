using wServer.networking.cliPackets;

namespace wServer.networking.handlers
{
    internal class ChestContentsRequestPacketHandler : PacketHandlerBase<ChestContentsRequestPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.ChestContentsRequest; }
        }

        protected override void HandlePacket(Client client, ChestContentsRequestPacket packet)
        {
            client.Manager.Logic.AddArrivalAction(t =>
            {
                var player = client.Player;
                if (player == null || player.Owner == null) return;
                player.SendChestContents(packet.ObjectType);
            });
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
