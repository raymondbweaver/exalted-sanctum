using wServer.networking.cliPackets;

namespace wServer.networking.handlers
{
    internal class FriendOptionsPacketHandler : PacketHandlerBase<FriendOptionsPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.FriendOptions; }
        }

        protected override void HandlePacket(Client client, FriendOptionsPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t =>
            {
                var player = client.Player;
                if (player == null) return;
                player.TradeFriendsOnly = packet.TradeFriendsOnly;
                player.WhisperFriendsOnly = packet.WhisperFriendsOnly;
            });
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
