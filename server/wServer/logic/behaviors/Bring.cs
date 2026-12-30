using wServer.realm;

namespace wServer.logic.behaviors
{
    internal static class Bring
    {
        internal static Entity In(World world, string id, double x, double y) { return world == null ? null : Enter(world, Entity.Resolve(world.Manager, id), x, y); }

        internal static Entity In(World world, ushort type, double x, double y) { return Enter(world, Entity.Resolve(world.Manager, type), x, y); }

        internal static Entity By(Entity host, string id, double x, double y) { return host.Owner == null ? null : In(host.Owner, id, x, y); }

        internal static Entity By(Entity host, ushort type, double x, double y) { return host.Owner == null ? null : In(host.Owner, type, x, y); }

        private static Entity Enter(World world, Entity e, double x, double y)
        {
            if (e == null) return null;
            e.Move((float) x, (float) y);
            world.EnterWorld(e);
            return e;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
