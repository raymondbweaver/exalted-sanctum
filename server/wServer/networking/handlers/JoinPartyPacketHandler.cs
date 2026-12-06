using wServer.networking.cliPackets;
using wServer.realm.entities;

namespace wServer.networking.handlers
{
    internal class JoinPartyPacketHandler : PacketHandlerBase<JoinPartyPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.JoinParty; }
        }

        protected override void HandlePacket(Client client, JoinPartyPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t => Handle(client.Player, packet));
        }

        private void Handle(Player player, JoinPartyPacket packet)
        {
            Party party = Party.GetParty(packet.PartyID);
            if (party == null)
            {
                player.SendError("Party no longer exists!");
                return;
            }
            if (!party.Invitations.Contains(player.AccountId))
            {
                player.SendInfo("You must be invited to join a party!");
                return;
            }
            if (player.Party != null)
                player.Party.Leave(player);
            string why = party.CheckJoin(player);
            if (why != null)
            {
                player.SendError(why);
                return;
            }
            party.AddMember(player);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
