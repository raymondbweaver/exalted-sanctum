using wServer.networking.cliPackets;
using wServer.networking.svrPackets;

namespace wServer.networking.handlers
{
    internal class ConvertSeasonalPacketHandler : PacketHandlerBase<ConvertSeasonalPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.ConvertSeasonal; }
        }

        protected override void HandlePacket(Client client, ConvertSeasonalPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t => client.Player?.WhenIdle(() =>
            {
                var player = client.Player;
                if (player == null || player.Owner == null) return;
                string refusal = player.ConvertToRegular();
                if (refusal != null) player.SendNotice(NoticeType.Error, refusal);
            }));
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
