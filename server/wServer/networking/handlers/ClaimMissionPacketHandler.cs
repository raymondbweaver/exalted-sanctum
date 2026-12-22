using wServer.networking.cliPackets;

namespace wServer.networking.handlers
{
    internal class ClaimMissionPacketHandler : PacketHandlerBase<ClaimMissionPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.ClaimMission; }
        }

        protected override void HandlePacket(Client client, ClaimMissionPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t =>
            {
                var player = client.Player;
                if (player == null || player.Owner == null) return;
                player.ClaimMission(packet.Season, packet.Mission, packet.Request);
            });
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
