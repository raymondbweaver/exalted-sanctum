using wServer.networking.cliPackets;

namespace wServer.networking.handlers
{
    internal class OtherHitPacketHandler : PacketHandlerBase<OtherHitPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.OtherHit; }
        }

        protected override void HandlePacket(Client client, OtherHitPacket packet)
        {
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
