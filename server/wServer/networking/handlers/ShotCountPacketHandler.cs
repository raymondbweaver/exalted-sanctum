using System.Threading;
using wServer.networking.cliPackets;

namespace wServer.networking.handlers
{
    internal class ShotCountPacketHandler : PacketHandlerBase<ShotCountPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.ShotCount; }
        }

        protected override void HandlePacket(Client client, ShotCountPacket packet)
        {
            if (packet.Count > 0) Interlocked.Add(ref client.EnemyShotsAcked, packet.Count);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
