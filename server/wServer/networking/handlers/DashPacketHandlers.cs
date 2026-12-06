using wServer.networking.cliPackets;
using wServer.realm.entities;

namespace wServer.networking.handlers
{
    internal class DashStartPacketHandler : PacketHandlerBase<DashStartPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.DashStart; }
        }

        protected override void HandlePacket(Client client, DashStartPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t =>
            {
                if (client.Player?.Owner != null) client.Player.DashStart(t, packet.Start, packet.End);
            });
        }
    }

    internal class DashEndPacketHandler : PacketHandlerBase<DashEndPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.DashEnd; }
        }

        protected override void HandlePacket(Client client, DashEndPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t =>
            {
                if (client.Player?.Owner != null) client.Player.DashEnd(t);
            });
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
