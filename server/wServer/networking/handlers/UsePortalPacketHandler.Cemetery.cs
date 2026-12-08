using wServer.networking.cliPackets;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.networking.handlers
{
    internal partial class UsePortalPacketHandler
    {
        private static bool CemeteryTeleport(Player player, UsePortalPacket packet)
        {
            var cemetery = player.Owner as HauntedCemetery;
            if (cemetery == null) return false;
            Entity entity = player.Owner.GetEntity(packet.ObjectId);
            float x, y;
            if (entity == null || !cemetery.Teleport(entity, out x, out y)) return false;
            if (!InReach(player, entity, "the Teleporter")) return true;
            player.ServerTeleport(x, y);
            return true;
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
