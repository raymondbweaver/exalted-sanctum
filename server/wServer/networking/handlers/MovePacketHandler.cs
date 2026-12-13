using wServer.networking.cliPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.networking.svrPackets;

namespace wServer.networking.handlers
{
    internal class MovePacketHandler : PacketHandlerBase<MovePacket>
    {
        public override PacketID ID
        {
            get { return PacketID.Move; }
        }

        private readonly LogicTicker.LogicWork work;
        public MovePacketHandler() { work = (t, c, p, n, m) => Handle(((Client)c).Player, (MovePacket)p, m); }

        protected override void HandlePacket(Client client, MovePacket packet)
        {
            int arrived = LogicTicker.ServerMs;
            client.Player?.MoveArrived(packet.TickId, arrived);
            client.Manager.Logic.AddArrivalAction(work, client, packet, 0, arrived);
        }

        private void Handle(Player player, MovePacket packet, int arrived)
        {
            if (player == null || player.Owner == null) return;

            player.Flush();
            if (packet.Position.X.CompareTo(-1f) == 0 || packet.Position.Y.CompareTo(-1f) == 0) return;

            float newX, newY;
            player.AcceptWalk(packet, out newX, out newY);
            player.NoteMoveForHits(packet, arrived);
            if (newX.CompareTo(player.X) != 0 || newY.CompareTo(player.Y) != 0) player.UpdateCount++;

            player.Move(newX, newY);
            player.MoveApplied(arrived);
            player.Arrived();
        }
    }
}
// Last modified by raymond at 9:22 AM EST December 13th, 2026
