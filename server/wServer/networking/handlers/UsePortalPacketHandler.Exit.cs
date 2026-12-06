using wServer.networking.cliPackets;
using wServer.realm.entities;

namespace wServer.networking.handlers
{
    internal partial class UsePortalPacketHandler
    {
        private static bool ExitAcceptable(Player player, UsePortalPacket packet)
        {
            var portal = player.Owner.GetEntity(packet.ObjectId) as Portal;
            return portal != null && portal.Usable && player.DistSqr(portal) <= UseReach * UseReach;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
