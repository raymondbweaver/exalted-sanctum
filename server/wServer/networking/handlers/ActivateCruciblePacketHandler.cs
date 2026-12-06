using wServer.networking.cliPackets;
using wServer.networking.svrPackets;

namespace wServer.networking.handlers
{
    internal class ActivateCruciblePacketHandler : PacketHandlerBase<ActivateCruciblePacket>
    {
        public override PacketID ID
        {
            get { return PacketID.ActivateCrucible; }
        }

        protected override void HandlePacket(Client client, ActivateCruciblePacket packet)
        {
            client.Manager.Logic.AddPendingAction(t =>
            {
                var player = client.Player;
                if (player == null || player.Owner == null) return;
                string refusal = player.ActivateBloodRitual(packet.CrucibleId ?? "", packet.Activate, packet.Kind);
                if (refusal != null) player.SendNotice(NoticeType.Error, refusal);
            });
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
