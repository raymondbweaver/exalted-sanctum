using wServer.networking.cliPackets;

namespace wServer.networking.handlers
{
    internal class ClaimExaltationRewardPacketHandler : PacketHandlerBase<ClaimExaltationRewardPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.ClaimExaltationReward; }
        }

        protected override void HandlePacket(Client client, ClaimExaltationRewardPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t =>
            {
                var player = client.Player;
                if (player == null || player.Owner == null) return;
                player.ClaimExaltationReward();
            });
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
