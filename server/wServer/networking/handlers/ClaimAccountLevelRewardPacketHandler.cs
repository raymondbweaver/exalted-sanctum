using wServer.networking.cliPackets;

namespace wServer.networking.handlers
{
    internal class ClaimAccountLevelRewardPacketHandler : PacketHandlerBase<ClaimAccountLevelRewardPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.ClaimAccountLevelReward; }
        }

        protected override void HandlePacket(Client client, ClaimAccountLevelRewardPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t =>
            {
                var player = client.Player;
                if (player == null || player.Owner == null) return;
                player.ClaimAccountLevel(packet.Level, packet.Indexes);
            });
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
