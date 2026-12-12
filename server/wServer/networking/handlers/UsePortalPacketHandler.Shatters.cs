using wServer.networking.cliPackets;
using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.networking.handlers
{
    internal partial class UsePortalPacketHandler
    {
        private static bool ShattersTeleport(Player player, UsePortalPacket packet)
        {
            var shatters = player.Owner as Shatters;
            if (shatters == null) return false;
            var entity = player.Owner.GetEntity(packet.ObjectId);
            float x, y;
            bool shield;
            if (entity == null || !shatters.Teleport(entity, out x, out y, out shield)) return false;
            if (!InReach(player, entity, "the Magi Gate")) return true;
            player.ServerTeleport(x, y);
            if (shield) Shatters.Shield(player);
            return true;
        }
    }
}
// Last modified by raymond at 1:04 AM EST December 12th, 2026
