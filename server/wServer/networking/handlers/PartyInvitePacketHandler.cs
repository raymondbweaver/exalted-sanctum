using wServer.networking.cliPackets;
using wServer.networking.svrPackets;
using wServer.realm.entities;

namespace wServer.networking.handlers
{
    internal class PartyInvitePacketHandler : PacketHandlerBase<PartyInvitePacket>
    {
        public override PacketID ID
        {
            get { return PacketID.PartyInvite; }
        }

        protected override void HandlePacket(Client client, PartyInvitePacket packet)
        {
            client.Manager.Logic.AddPendingAction(t => Handle(client.Player, packet));
        }

        private void Handle(Player player, PartyInvitePacket packet)
        {
            Player invited;
            if((invited = player.Owner.GetUniqueNamedPlayer(packet.Name)) == null)
            {
                player.SendError("Unable to find player: " + packet.Name);
                return;
            }
            if (invited.Party != null)
            {
                player.SendInfo("The player is already in a party!");
                return;
            }
            if (invited.Client == null)
                return;
            PartyLimits.TryInvite(player, invited);
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
