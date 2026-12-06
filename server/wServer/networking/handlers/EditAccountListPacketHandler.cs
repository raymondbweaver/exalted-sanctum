#region

using wServer.networking.cliPackets;
using wServer.realm.entities;

#endregion

namespace wServer.networking.handlers
{
    internal class EditAccountListHandler : PacketHandlerBase<EditAccountListPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.EditAccountList; }
        }

        protected override void HandlePacket(Client client, EditAccountListPacket packet)
        {
            Player target;
            if (client.Player.Owner == null) return;
            target = client.Player.Owner.GetEntity(packet.ObjectId) is Player
                ? client.Player.Owner.GetEntity(packet.ObjectId) as Player
                : null;
            if (target == null) return;
            client.Manager.Logic.AddPendingAction(t => client.Player?.EditAccountList(packet.AccountListId, packet.Add, target.AccountId));
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
