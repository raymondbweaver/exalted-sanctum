using wServer.networking.cliPackets;

namespace wServer.networking.handlers
{
    internal class GotoAckPacketHandler : PacketHandlerBase<GotoAckPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.GotoAck; }
        }

        protected override void HandlePacket(Client client, GotoAckPacket packet)
        {
            var player = client.Player;
            if (client.TakeGotoAck() && player != null) client.Manager.Logic.AddPendingAction(t => player.WalkGotoAcked());
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
