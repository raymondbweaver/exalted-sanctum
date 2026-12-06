using wServer.networking.cliPackets;

namespace wServer.networking.handlers
{
    internal class QuestRedeemPacketHandler : PacketHandlerBase<QuestRedeemPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.QuestRedeem; }
        }

        protected override void HandlePacket(Client client, QuestRedeemPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t =>
            {
                var player = client.Player;
                if (player == null || player.Owner == null) return;
                player.RedeemDailyQuest(packet.QuestId ?? "", packet.Item, packet.Slots ?? new ObjectSlot[0]);
            });
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
