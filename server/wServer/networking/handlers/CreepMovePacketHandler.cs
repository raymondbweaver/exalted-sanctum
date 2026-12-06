using wServer.networking.cliPackets;

namespace wServer.networking.handlers
{
    internal class CreepMovePacketHandler : PacketHandlerBase<CreepMovePacket>
    {
        public override PacketID ID
        {
            get { return PacketID.CreepMove; }
        }

        protected override void HandlePacket(Client client, CreepMovePacket packet)
        {
            client.Manager.Logic.AddPendingAction(t =>
            {
                if (client.Player?.Owner != null) client.Player.SteerCreep(packet.ObjectId, packet.Position);
            });
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
