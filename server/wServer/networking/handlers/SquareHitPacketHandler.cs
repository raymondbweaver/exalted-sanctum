using wServer.networking.cliPackets;

namespace wServer.networking.handlers
{
    internal class SquareHitPacketHandler : PacketHandlerBase<SquareHitPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.SquareHit; }
        }

        protected override void HandlePacket(Client client, SquareHitPacket packet)
        {
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
