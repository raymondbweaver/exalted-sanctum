using wServer.networking.cliPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.networking.handlers
{
    internal partial class UsePortalPacketHandler
    {
        private static bool DraconisTeleport(Player player, UsePortalPacket packet)
        {
            var lair = player.Owner as LairOfDraconis;
            if (lair == null) return false;
            Entity entity = player.Owner.GetEntity(packet.ObjectId);
            float x, y;
            if (entity == null || !lair.Teleport(entity, out x, out y)) return false;
            if (!InReach(player, entity, "the Teleporter")) return true;
            player.ServerTeleport(x, y);
            lair.Arrived(player, entity);
            return true;
        }
    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
