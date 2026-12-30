using wServer.networking.cliPackets;

namespace wServer.networking.handlers
{
    internal class ClaimPassPacketHandler : PacketHandlerBase<ClaimPassPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.ClaimBattlePass; }
        }

        protected override void HandlePacket(Client client, ClaimPassPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t =>
            {
                var player = client.Player;
                if (player == null || player.Owner == null) return;
                player.ClaimBattlePass(packet.Pass, packet.Milestone);
            });
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
