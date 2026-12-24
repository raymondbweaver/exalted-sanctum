using System;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using log4net;
using wServer.networking;

namespace wServer.realm
{
    internal static class PerfMinute
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(PerfMinute));
        private const int PeriodMs = 60000;
        private static Timer timer;
        private static readonly int[] counts = new int[3];
        private static TimeSpan paused;
        private static long allocated, blockingIndex, at;

        public static void Start(RealmManager manager)
        {
            if (timer != null) return;
            Take(out _, out _, out _, out _, out _, out _);
            TickJitter.TakeLongestStop();
            timer = new Timer(_ =>
            {
                try { Write(manager); }
                catch (Exception e) { log.Warn("The [perf] minute line failed", e); }
            }, null, PeriodMs, PeriodMs);
        }

        private static void Take(out int g0, out int g1, out int g2, out double pauseMs, out double allocatedMb, out double seconds)
        {
            int n0 = GC.CollectionCount(0), n1 = GC.CollectionCount(1), n2 = GC.CollectionCount(2);
            g0 = n0 - n1 - (counts[0] - counts[1]);
            g1 = n1 - n2 - (counts[1] - counts[2]);
            g2 = n2 - counts[2];
            counts[0] = n0; counts[1] = n1; counts[2] = n2;
            var p = GC.GetTotalPauseDuration();
            pauseMs = (p - paused).TotalMilliseconds;
            paused = p;
            long a = GC.GetTotalAllocatedBytes(), now = Stopwatch.GetTimestamp();
            allocatedMb = (a - allocated) / 1048576.0;
            allocated = a;
            seconds = Math.Max(0.001, (now - at) / (double)Stopwatch.Frequency);
            at = now;
        }

        private static void Write(RealmManager manager)
        {
            int g0, g1, g2;
            double pauseMs, allocatedMb, seconds;
            Take(out g0, out g1, out g2, out pauseMs, out allocatedMb, out seconds);
            var full = GC.GetGCMemoryInfo(GCKind.FullBlocking);
            string blocking = "none";
            if (full.Index != blockingIndex)
            {
                double ms = 0;
                foreach (var d in full.PauseDurations) ms += d.TotalMilliseconds;
                blocking = ms.ToString("F1", CultureInfo.InvariantCulture) + " ms";
                blockingIndex = full.Index;
            }
            var last = GC.GetGCMemoryInfo(GCKind.Any);
            double large = last.GenerationInfo.Length > 3 ? last.GenerationInfo[3].SizeAfterBytes / 1048576.0 : 0;
            long privateBytes;
            using (var me = Process.GetCurrentProcess()) privateBytes = me.PrivateMemorySize64;
            log.Info(string.Format(CultureInfo.InvariantCulture,
                "[perf] minute: {0:F0} s, {1} clients | gen0 {2}, gen1 {3}, gen2 {4} ({5} since the start), GC pause {6:F1} ms in all, longest stop {7:F1} ms, blocking gen2: {8} | working set {9} MB, private {10} MB, heap {11:F0} MB (large objects {12:F0} MB), allocated {13:F2} MB/s, PC memory load {14}% | send buffers {15} made, {16} reused",
                seconds, manager.Clients.Count, g0, g1, g2, counts[2], pauseMs, TickJitter.TakeLongestStop(), blocking,
                Environment.WorkingSet >> 20, privateBytes >> 20, GC.GetTotalMemory(false) / 1048576.0, large, allocatedMb / seconds, TickJitter.MemoryLoad(),
                SendBuffers.Made, SendBuffers.Reused));
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
