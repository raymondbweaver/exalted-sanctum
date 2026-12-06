using wServer.networking.cliPackets;

namespace wServer.networking.handlers
{
    internal class ReskinPacketHandler : PacketHandlerBase<ReskinPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.Reskin; }
        }

        protected override void HandlePacket(Client client, ReskinPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t =>
            {
                var player = client.Player;
                if (player == null || player.Owner == null) return;
                player.WhenIdle(() => player.Reskin(packet.SkinType));
            });
        }
    }

    internal class BuySkinPacketHandler : PacketHandlerBase<BuySkinPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.BuySkin; }
        }

        protected override void HandlePacket(Client client, BuySkinPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t =>
            {
                var player = client.Player;
                if (player == null || player.Owner == null) return;
                player.WhenIdle(() => player.BuySkin(packet.SkinType));
            });
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
