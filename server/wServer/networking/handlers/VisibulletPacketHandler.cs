using wServer.networking.cliPackets;

namespace wServer.networking.handlers
{
    class VisibulletPacketHandler : PacketHandlerBase<VisibulletPacket>
    {
        public override PacketID ID { get { return PacketID.Visibullet; } }

        protected override void HandlePacket(Client client, VisibulletPacket packet)
        {
            client.Disconnect("Visibullet, which the game's client never sends");
        }
    }
}
// Last modified by raymond at 9:47 PM EST December 6th, 2026
