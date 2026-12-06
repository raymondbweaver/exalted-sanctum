using System.Diagnostics;
using System.Globalization;

namespace ExaltedSanctum.Game
{
    public static class LoadTimes
    {
        private static readonly Stopwatch clock = Stopwatch.StartNew();
        private static double begun = -1, last;
        private static string what = "";

        public static double Now { get { return clock.Elapsed.TotalMilliseconds; } }

        public static void Phase(string name, double since)
        {
            UnityEngine.Debug.Log(string.Format(CultureInfo.InvariantCulture, "[load] {0}: {1:0} ms", name, Now - since));
        }

        public static void Begin(string name)
        {
            lock (clock) { what = name; begun = last = Now; }
            UnityEngine.Debug.Log("[load] switch begins: " + name);
        }

        public static void Mark(string step)
        {
            double t, d; string w;
            lock (clock)
            {
                if (begun < 0) return;
                double now = Now; t = now - begun; d = now - last; last = now; w = what;
            }
            UnityEngine.Debug.Log(string.Format(CultureInfo.InvariantCulture, "[load] {0}: {1} at {2:0} ms (+{3:0})", w, step, t, d));
        }

        public static void End(string step)
        {
            Mark(step);
            lock (clock) begun = -1;
        }

        public static bool Running { get { lock (clock) return begun >= 0; } }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
