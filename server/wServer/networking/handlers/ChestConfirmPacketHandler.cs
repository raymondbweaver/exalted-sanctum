using wServer.networking.cliPackets;

namespace wServer.networking.handlers
{
    internal class ChestConfirmPacketHandler : PacketHandlerBase<ChestConfirmPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.ChestConfirm; }
        }

        protected override void HandlePacket(Client client, ChestConfirmPacket packet)
        {
            client.Manager.Logic.AddArrivalAction(t =>
            {
                var player = client.Player;
                if (player == null) return;
                player.WhenIdle(() =>
                {
                    if (player.Owner == null) return;
                    player.ConfirmChest(packet.Confirm, packet.ObjectId, packet.SlotId, packet.ObjectType, packet.Choice);
                });
            });
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
