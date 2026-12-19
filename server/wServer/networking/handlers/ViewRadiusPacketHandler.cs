using wServer.networking.cliPackets;

namespace wServer.networking.handlers
{
    internal class ViewRadiusPacketHandler : PacketHandlerBase<ViewRadiusPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.ViewRadius; }
        }

        protected override void HandlePacket(Client client, ViewRadiusPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t =>
            {
                var player = client.Player;
                if (player == null) return;
                player.SetViewRadius(packet.Radius);
            });
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
