using wServer.networking.cliPackets;

namespace wServer.networking.handlers
{
    internal class GuildInvitePacketHandler : PacketHandlerBase<GuildInvitePacket>
    {
        public override PacketID ID
        {
            get { return PacketID.GuildInvite; }
        }

        protected override void HandlePacket(Client client, GuildInvitePacket packet)
        {
            client.Manager.Logic.AddPendingAction(t => client.Player.InviteToGuild(packet.Name));
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
