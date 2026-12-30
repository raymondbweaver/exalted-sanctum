using db;
using wServer.logic.behaviors;
using wServer.realm;

namespace wServer.logic.plugins
{
    internal static class PluginShots
    {
        private static bool Can(Entity host) { return host.Owner != null && !host.HasConditionEffect(ConditionEffects.Stunned); }

        internal static bool Fan(Entity host, RealmTime time, int id, double centre, int count = 1, double gap = 0, bool turning = false)
        {
            if (!Can(host)) return false;
            Shots.Fan(host, time, id, centre, count, gap, turning);
            return true;
        }

        internal static bool First(Entity host, RealmTime time, int id, double first, int count = 1, double gap = 0, bool turning = false)
        {
            if (!Can(host)) return false;
            Shots.First(host, time, id, first, count, gap, turning);
            return true;
        }

        internal static bool Aimed(Entity host, RealmTime time, int id, int count = 1, double gap = 0, double range = 20, double offset = 0)
        {
            return Can(host) && !double.IsNaN(Shots.Aimed(host, time, id, count, gap, range, offset));
        }

        internal static bool At(Entity host, RealmTime time, int id, double x, double y, double centre, int count = 1, double gap = 0, bool turning = false)
        {
            if (!Can(host)) return false;
            Shots.At(host, time, id, x, y, centre, count, gap, turning);
            return true;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
