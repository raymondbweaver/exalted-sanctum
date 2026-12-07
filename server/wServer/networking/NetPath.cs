using System;
using System.Diagnostics;
using System.Threading;
using log4net;

namespace wServer.networking
{
    internal static class NetPath
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(NetPath));

        public static long Writes, Bytes, Packets;
        private static long held, logicNow, otherThread;
        private static readonly int[] notHeld = new int[256];

        public static void Queued(PacketID id, bool wasHeld, bool onLogic)
        {
            if (wasHeld) { Interlocked.Increment(ref held); return; }
            Interlocked.Increment(ref onLogic ? ref logicNow : ref otherThread);
            Interlocked.Increment(ref notHeld[(byte)id]);
        }
        private static readonly int[] waits = new int[256];

        private static int ticks;
        private static long connTicks;
        private static long windowStart = Stopwatch.GetTimestamp();

        public static void Wrote(int bytes, int packets)
        {
            Interlocked.Increment(ref Writes);
            Interlocked.Add(ref Bytes, bytes);
            Interlocked.Add(ref Packets, packets);
        }

        private static readonly long[] idBytes = new long[256];
        private static readonly int[] idCount = new int[256];

        public static void WroteId(PacketID id, int bytes)
        {
            Interlocked.Add(ref idBytes[(byte)id], bytes);
            Interlocked.Increment(ref idCount[(byte)id]);
        }

        private static TimeSpan cpuAt = Process.GetCurrentProcess().TotalProcessorTime;

        public static void Waited(long queuedAt, long now)
        {
            long ms = (now - queuedAt) * 1000 / Stopwatch.Frequency;
            Interlocked.Increment(ref waits[ms < 0 ? 0 : ms > 255 ? 255 : ms]);
        }

        public static void Tick(int connections)
        {
            ticks++;
            connTicks += connections;
            long now = Stopwatch.GetTimestamp();
            if (now - windowStart < Stopwatch.Frequency * 10) return;
            long w = Interlocked.Exchange(ref Writes, 0), b = Interlocked.Exchange(ref Bytes, 0), p = Interlocked.Exchange(ref Packets, 0);
            long n = 0, sum = 0;
            var counts = new int[waits.Length];
            for (int i = 0; i < waits.Length; i++) { counts[i] = Interlocked.Exchange(ref waits[i], 0); n += counts[i]; sum += (long)counts[i] * i; }
            long qh = Interlocked.Exchange(ref held, 0), ql = Interlocked.Exchange(ref logicNow, 0), qo = Interlocked.Exchange(ref otherThread, 0);
            var ids = new int[notHeld.Length];
            for (int i = 0; i < ids.Length; i++) ids[i] = Interlocked.Exchange(ref notHeld[i], 0);
            var byId = new long[idBytes.Length];
            var nById = new int[idCount.Length];
            for (int i = 0; i < byId.Length; i++) { byId[i] = Interlocked.Exchange(ref idBytes[i], 0); nById[i] = Interlocked.Exchange(ref idCount[i], 0); }
            var cpuNow = Process.GetCurrentProcess().TotalProcessorTime;
            double cpuMs = (cpuNow - cpuAt).TotalMilliseconds, windowS = (now - windowStart) / (double)Stopwatch.Frequency;
            cpuAt = cpuNow;
            if (connTicks > 0 && w > 0)
            {
                double conns = connTicks / (double)Math.Max(1, ticks);
                var kinds = new System.Text.StringBuilder();
                for (int k = 0; k < 8; k++)
                {
                    int best = -1;
                    for (int i = 0; i < byId.Length; i++) if (byId[i] > 0 && (best < 0 || byId[i] > byId[best])) best = i;
                    if (best < 0) break;
                    kinds.Append(kinds.Length > 0 ? ", " : "").Append((PacketID)best).Append(' ').Append((byId[best] / (double)connTicks).ToString("F0"))
                        .Append(" (").Append((nById[best] / (double)connTicks).ToString("F2")).Append(')');
                    byId[best] = 0;
                }
                log.InfoFormat("[perf] net bytes by id: per tick per connection {0} (bytes, packets); {1:F0} bytes a second per connection; process CPU {2:F1} ms a second, {3:F2} ms a second per connection",
                    kinds, b / Math.Max(0.001, windowS) / Math.Max(1, conns), cpuMs / Math.Max(0.001, windowS), cpuMs / Math.Max(0.001, windowS) / Math.Max(1, conns));
            }
            if (connTicks > 0 && w > 0)
            {
                double ct = connTicks, q = Math.Max(1, qh + ql + qo);
                var top = new System.Text.StringBuilder();
                for (int k = 0; k < 4; k++)
                {
                    int best = -1;
                    for (int i = 0; i < ids.Length; i++) if (ids[i] > 0 && (best < 0 || ids[i] > ids[best])) best = i;
                    if (best < 0) break;
                    top.Append(top.Length > 0 ? ", " : "").Append((PacketID)best).Append(' ').Append((ids[best] / ct).ToString("F2"));
                    ids[best] = 0;
                }
                log.InfoFormat("[perf] net (#1462): {0:F1} connections; per tick per connection {1:F1} packets, {2:F0} bytes, {3:F2} socket writes ({4:F0} bytes a write); queued to written avg {5:F1} ms, 99th {6} ms, max {7} ms; {8}; queued {9:F0}% held, {10:F0}% at once on the logic thread, {11:F0}% from other threads (not held, a tick per connection: {12})",
                    ct / Math.Max(1, ticks), p / ct, b / ct, w / ct, b / (double)w, n > 0 ? sum / (double)n : 0, Percentile(counts, n, 99), Percentile(counts, n, 100),
                    NetworkHandler.PerTick ? "a tick's sends wait for the connection's NewTick" : "sends start at once", 100 * qh / q, 100 * ql / q, 100 * qo / q,
                    top.Length > 0 ? top.ToString() : "none");
            }
            ticks = 0;
            connTicks = 0;
            windowStart = now;
        }

        private static int Percentile(int[] counts, long n, int pct)
        {
            if (n == 0) return 0;
            long want = Math.Max(1, (n * pct + 99) / 100), seen = 0;
            for (int i = 0; i < counts.Length; i++)
                if ((seen += counts[i]) >= want) return i;
            return counts.Length - 1;
        }
    }
}
// Last modified by raymond at 6:56 AM EST December 7th, 2026
