using wServer.networking.cliPackets;

namespace wServer.networking.handlers
{
    internal class PetUpgradeRequestPacketHandler : PacketHandlerBase<PetUpgradeRequestPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.PetUpgradeRequest; }
        }

        protected override void HandlePacket(Client client, PetUpgradeRequestPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t =>
            {
                var player = client.Player;
                if (player == null || player.Owner == null) return;
                player.WhenIdle(() => { if (player.Owner != null) player.PetUpgrade(packet); });
            });
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
