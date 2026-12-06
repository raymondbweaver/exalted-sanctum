using wServer.networking.cliPackets;

namespace wServer.networking.handlers
{
    internal class ReskinPetPacketHandler : PacketHandlerBase<ReskinPetPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.ReskinPet; }
        }

        protected override void HandlePacket(Client client, ReskinPetPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t =>
            {
                var player = client.Player;
                if (player == null || player.Owner == null) return;
                player.WhenIdle(() => { if (player.Owner != null) player.ReskinPet(packet.PetId, packet.SkinType, packet.PaymentTransType); });
            });
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
