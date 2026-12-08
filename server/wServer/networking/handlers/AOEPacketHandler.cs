using wServer.networking.cliPackets;

namespace wServer.networking.handlers
{
    internal class AOEAckPacketHandler : PacketHandlerBase<AOEAckPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.AOEAck; }
        }

        private static readonly wServer.realm.LogicTicker.LogicWork work = (t, c, p, n, m) =>
        {
            var player = ((Client)c).Player;
            if (player == null || player.Owner == null) return;
            player.AoeAcked((AOEAckPacket)p);
        };

        protected override void HandlePacket(Client client, AOEAckPacket packet)
        {
            client.Manager.Logic.AddPendingAction(work, client, packet);
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
