using wServer.networking.cliPackets;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.networking.handlers
{
    internal partial class UsePortalPacketHandler
    {
        private static bool TeleportInWorld(Player player, UsePortalPacket packet)
        {
            if (CemeteryTeleport(player, packet)) return true;
            if (ThirdDimTeleport(player, packet)) return true;
            if (DraconisTeleport(player, packet)) return true;
            if (ShattersTeleport(player, packet)) return true;
            if (SpecPenTeleport(player, packet)) return true;
            Entity entity = player.Owner.GetEntity(packet.ObjectId);
            var lair = player.Owner as HeroicUndeadLair;
            ushort teleporter;
            if (entity == null || lair == null || lair.Layout == null || !player.Manager.GameData.IdToObjectType.TryGetValue("HUDL Boss Teleporter", out teleporter)
                || entity.ObjectType != teleporter) return false;
            if (!InReach(player, entity, "the Boss Teleporter")) return true;
            player.ServerTeleport(lair.Layout.EntryX + 0.5f, lair.Layout.EntryY + 0.5f);
            return true;
        }

        private static bool HasTeleporters(World world)
        {
            return world is HauntedCemetery || world is ThirdDimension || world is HeroicUndeadLair || world is LairOfDraconis || world is Shatters
                || world is SpectralPenitentiary;
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
