using wServer.networking.cliPackets;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.networking.handlers
{
    internal class TeleportPacketHandler : PacketHandlerBase<TeleportPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.Teleport; }
        }

        protected override void HandlePacket(Client client, TeleportPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t => Handle(client.Player, t, packet.ObjectId));
        }

        private void Handle(Player player, RealmTime time, int objId)
        {
            if (player.Owner == null) return;

            player.Teleport(time, objId);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
