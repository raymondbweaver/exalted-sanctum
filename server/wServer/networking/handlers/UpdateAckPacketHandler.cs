using System.Threading;
using wServer.networking.cliPackets;

namespace wServer.networking.handlers
{
    internal class UpdateAckPacketHandler : PacketHandlerBase<UpdateAckPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.UpdateAck; }
        }

        protected override void HandlePacket(Client client, UpdateAckPacket packet)
        {
            Interlocked.Increment(ref client.UpdatesAcked);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
