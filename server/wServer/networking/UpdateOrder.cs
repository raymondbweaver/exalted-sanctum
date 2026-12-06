using System.Threading;

namespace wServer.networking
{
    internal static class UpdateOrder
    {
        public static int OutOfOrder, Twice, AddedAndRemoved;

        public static void Count(ref int field) { Interlocked.Increment(ref field); }

        public static string Report()
        {
            int o = Interlocked.Exchange(ref OutOfOrder, 0), t = Interlocked.Exchange(ref Twice, 0), a = Interlocked.Exchange(ref AddedAndRemoved, 0);
            if (o == 0 && t == 0 && a == 0) return null;
            return string.Format("[perf] updates (#1280): {0} NewTicks written after a later one, {1} statuses in the NewTick of the Update that brought the object, {2} objects added and removed in one Update", o, t, a);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
