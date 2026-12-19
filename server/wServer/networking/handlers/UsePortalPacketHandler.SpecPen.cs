using wServer.networking.cliPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.networking.handlers
{
    internal partial class UsePortalPacketHandler
    {
        private static bool SpecPenTeleport(Player player, UsePortalPacket packet)
        {
            var pen = player.Owner as SpectralPenitentiary;
            if (pen == null) return false;
            Entity entity = player.Owner.GetEntity(packet.ObjectId);
            float x, y;
            if (entity == null || !pen.Teleport(entity, out x, out y)) return false;
            if (!InReach(player, entity, "the Teleporter")) return true;
            player.ServerTeleport(x, y);
            return true;
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
