using wServer.networking.cliPackets;

namespace wServer.networking.handlers
{
    internal class KeyRefinePacketHandler : PacketHandlerBase<KeyRefinePacket>
    {
        public override PacketID ID
        {
            get { return PacketID.KeyRefine; }
        }

        protected override void HandlePacket(Client client, KeyRefinePacket packet)
        {
            client.Manager.Logic.AddPendingAction(t =>
            {
                var player = client.Player;
                if (player == null || player.Owner == null) return;
                player.WhenIdle(() => { if (player.Owner != null) player.RefineKey(packet.ObjectId, packet.SlotId, packet.ItemType, packet.Action, packet.Locked); });
            });
        }
    }
}
// Last modified by raymond at 5:17 PM EST December 12th, 2026
