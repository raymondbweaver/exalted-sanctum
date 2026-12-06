using wServer.networking.cliPackets;

namespace wServer.networking.handlers
{
    internal class ActivePetUpdateRequestPacketHandler : PacketHandlerBase<ActivePetUpdateRequestPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.ActivePetUpdateRequest; }
        }

        protected override void HandlePacket(Client client, ActivePetUpdateRequestPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t =>
            {
                var player = client.Player;
                if (player == null || player.Owner == null) return;
                player.WhenIdle(() => { if (player.Owner != null) player.PetCommand(packet.CommandType, packet.InstanceId); });
            });
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
