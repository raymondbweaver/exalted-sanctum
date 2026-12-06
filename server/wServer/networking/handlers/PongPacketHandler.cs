#region

using wServer.networking.cliPackets;

#endregion

namespace wServer.networking.handlers
{
    internal class PongHandler : PacketHandlerBase<PongPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.Pong; }
        }

        protected override void HandlePacket(Client client, PongPacket packet)
        {
            client.Player.Pong(packet.Time, packet);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
