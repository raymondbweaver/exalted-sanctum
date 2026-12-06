using wServer.networking.cliPackets;

namespace wServer.networking.handlers
{
    internal class WardrobeTabsPacketHandler : PacketHandlerBase<WardrobeTabsRequestPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.WardrobeTabsRequest; }
        }

        protected override void HandlePacket(Client client, WardrobeTabsRequestPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t =>
            {
                var player = client.Player;
                if (player == null || player.Owner == null) return;
                player.WhenIdle(() => player.WardrobeTabs(packet));
            });
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
