using System.Diagnostics;
using db;

namespace wServer.networking
{
    internal sealed class EntryTiming
    {
        private static readonly log4net.ILog log = log4net.LogManager.GetLogger("EntryTiming");

        private long mapInfo, load, loaded, timerRan, entered;
        private double enterMs;
        private bool open;

        private static long Now { get { return Stopwatch.GetTimestamp(); } }
        private static double Ms(long a, long b) { return a == 0 || b == 0 ? -1 : (b - a) * 1000.0 / Stopwatch.Frequency; }

        public void MapInfoSent() { mapInfo = Now; load = loaded = timerRan = entered = 0; open = true; }
        public void LoadReceived() { load = Now; }
        public void Loaded() { loaded = Now; }
        public void TimerRan() { timerRan = Now; }
        public void Entered() { entered = Now; enterMs = Ms(timerRan, entered); }

        public void FirstUpdate(string world, int tiles, int objects, double buildMs)
        {
            if (!open) return;
            open = false;
            if (PerfLog.Mode == PerfLog.Modes.Off) return;
            long now = Now;
            log.InfoFormat("[perf] entry (#1570) {0}: MapInfo to Update {1:F0} ms = client to Load {2:F0}, database {3:F0}, to the logic thread {4:F0}, " +
                "entry {5:F1}, to the Update {6:F0} (its build {7:F1} ms, {8} tiles, {9} objects)",
                world, Ms(mapInfo, now), Ms(mapInfo, load), Ms(load, loaded), Ms(loaded, timerRan), enterMs, Ms(entered, now), buildMs, tiles, objects);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
