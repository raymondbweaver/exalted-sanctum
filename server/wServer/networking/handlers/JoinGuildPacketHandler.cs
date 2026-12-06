using wServer.networking.cliPackets;

namespace wServer.networking.handlers
{
    internal class JoinGuildPacketHandler : PacketHandlerBase<JoinGuildPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.JoinGuild; }
        }

        protected override void HandlePacket(Client client, JoinGuildPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t => client.Player.JoinInvitedGuild(packet.GuildName));
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
