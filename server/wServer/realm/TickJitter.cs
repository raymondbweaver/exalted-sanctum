using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime;
using System.Threading;
using log4net;

namespace wServer.realm
{
    public static class TickJitter
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(TickJitter));

        public const int LateLimitMs = 20;

        private static readonly int[] lates = new int[8192];
        private static int lateCount, lateOver;
        private static long lateMax;
        private static int fellBehindWindow;

        public static void TickStarted(long lateUs)
        {
            if (lateUs < 0) lateUs = 0;
            if (lateCount < lates.Length) lates[lateCount++] = (int)Math.Min(int.MaxValue, lateUs);
            if (lateUs > LateLimitMs * 1000L) lateOver++;
            if (lateUs > lateMax) lateMax = lateUs;
        }

        public static void Behind() { fellBehindWindow++; }

        private static readonly Func<long> threadAllocated = FindThreadAllocated();
        private static Func<long> FindThreadAllocated()
        {
            try
            {
                var m = typeof(GC).GetMethod("GetAllocatedBytesForCurrentThread", Type.EmptyTypes);
                if (m != null) return (Func<long>)Delegate.CreateDelegate(typeof(Func<long>), m);
            }
            catch (Exception) { }
            return null;
        }
        public static long Allocated() { return threadAllocated == null ? -1 : threadAllocated(); }

        public static long AllocHandlers, AllocWorlds, AllocReport, AllocWaits;
        private static readonly Dictionary<World, long> allocByWorld = new Dictionary<World, long>();
        public static void WorldAllocated(World w, long bytes)
        {
            long had;
            allocByWorld.TryGetValue(w, out had);
            allocByWorld[w] = had + bytes;
        }

        private static readonly object gate = new object();
        private static readonly int[] pauses = new int[3];
        private static readonly long[] pauseUsSum = new long[3], pauseUsMax = new long[3];
        private static int stalls; private static long stallUsMax;
        private static long gcStopUsMax;
        internal static double TakeLongestStop()
        {
            lock (gate) { long us = gcStopUsMax; gcStopUsMax = 0; return us / 1000.0; }
        }
        private static int memLoadMax;
        private const int HighMemoryLoad = 90;
        private static DateTime lastMemoryWarn = DateTime.MinValue;
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        private struct MemoryStatus { public uint Length, MemoryLoad; public ulong TotalPhys, AvailPhys, TotalPageFile, AvailPageFile, TotalVirtual, AvailVirtual, AvailExtendedVirtual; }
        [System.Runtime.InteropServices.DllImport("kernel32.dll")]
        private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);
        internal static int MemoryLoad()
        {
            try { var s = new MemoryStatus { Length = 64 }; return GlobalMemoryStatusEx(ref s) ? (int)s.MemoryLoad : -1; }
            catch (Exception) { return -1; }
        }
        private static Thread sleeper;

        public const int LongStopMs = 20;
        private static readonly int[] longGen = new int[8], longMem = new int[8];
        private static readonly long[] longUs = new long[8], longBefore = new long[8], longAfter = new long[8], longWs = new long[8];
        private static readonly DateTime[] longAt = new DateTime[8];
        private static int longCount;
        public static volatile int InducedGen2 = -1;

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        private struct PowerThrottlingState { public uint Version, ControlMask, StateMask; }
        [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetProcessInformation(IntPtr process, int infoClass, ref PowerThrottlingState info, int size);
        private const int ProcessPowerThrottling = 4;
        private const uint ThrottleExecutionSpeed = 0x1, ThrottleIgnoreTimerResolution = 0x4;
        private static string throttling = "not asked";

        public static void KeepTimerResolution()
        {
            try
            {
                var state = new PowerThrottlingState { Version = 1, ControlMask = ThrottleExecutionSpeed | ThrottleIgnoreTimerResolution, StateMask = 0 };
                throttling = SetProcessInformation(Process.GetCurrentProcess().Handle, ProcessPowerThrottling, ref state, System.Runtime.InteropServices.Marshal.SizeOf(typeof(PowerThrottlingState)))
                    ? "off (timer resolution kept, no EcoQoS)" : "unchanged (error " + System.Runtime.InteropServices.Marshal.GetLastWin32Error() + ")";
            }
            catch (Exception e) { throttling = "unchanged (" + e.GetType().Name + ")"; }
        }

        public static void Start()
        {
            int minWorkers, minIo, maxWorkers, maxIo;
            ThreadPool.GetMinThreads(out minWorkers, out minIo);
            ThreadPool.GetMaxThreads(out maxWorkers, out maxIo);
            log.InfoFormat("GC: {0}, concurrent {1}, latency {2}; logic thread allocations {3}; thread pool min {4}/{5} max {6}/{7} (worker/IO); {8} processors; runtime {9}; power throttling {10}{11}",
                GCSettings.IsServerGC ? "server" : "workstation", ConcurrentGc() ? "on" : "off", GCSettings.LatencyMode,
                threadAllocated == null ? "not measured (runtime before 4.8)" : "measured", minWorkers, minIo, maxWorkers, maxIo,
                Environment.ProcessorCount, Environment.Version, throttling, RuntimeOverrides());
            if (sleeper != null) return;
            sleeper = new Thread(Sleep) { Name = "GC pause watch", IsBackground = true, Priority = ThreadPriority.Highest };
            sleeper.Start();
        }

        private static bool ConcurrentGc()
        {
            string env = Environment.GetEnvironmentVariable("DOTNET_gcConcurrent") ?? Environment.GetEnvironmentVariable("COMPlus_gcConcurrent");
            if (env != null) return env.Trim() != "0";
            var v = AppContext.GetData("System.GC.Concurrent");
            return v == null || !string.Equals(v.ToString(), "false", StringComparison.OrdinalIgnoreCase);
        }

        private static string RuntimeOverrides()
        {
            var set = new List<string>();
            foreach (System.Collections.DictionaryEntry e in Environment.GetEnvironmentVariables())
            {
                string k = (string)e.Key;
                if (k.StartsWith("COMPlus_", StringComparison.OrdinalIgnoreCase) || k.StartsWith("DOTNET_gc", StringComparison.OrdinalIgnoreCase) ||
                    k.StartsWith("DOTNET_ThreadPool", StringComparison.OrdinalIgnoreCase))
                    set.Add(k + "=" + e.Value);
            }
            set.Sort(StringComparer.OrdinalIgnoreCase);
            return set.Count == 0 ? "" : "; overrides " + string.Join(" ", set);
        }

        private static void Sleep()
        {
            int g0 = GC.CollectionCount(0), g1 = GC.CollectionCount(1), g2 = GC.CollectionCount(2);
            long last = Stopwatch.GetTimestamp();
            long heap = GC.GetTotalMemory(false);
            for (int pass = 0; !Environment.HasShutdownStarted; pass++)
            {
                Thread.Sleep(1);
                if (pass % 500 == 0) { int m = MemoryLoad(); if (m > memLoadMax) memLoadMax = m; }
                long now = Stopwatch.GetTimestamp();
                int n0 = GC.CollectionCount(0), n1 = GC.CollectionCount(1), n2 = GC.CollectionCount(2);
                long heapBefore = heap;
                heap = GC.GetTotalMemory(false);
                long gapUs = (now - last) * 1000000 / Stopwatch.Frequency;
                last = now;
                long stopUs = Math.Max(0, gapUs - 1000);
                lock (gate)
                {
                    if (n0 != g0 || n1 != g1 || n2 != g2)
                    {
                        int gen = n2 != g2 ? 2 : n1 != g1 ? 1 : 0;
                        pauses[gen]++;
                        pauseUsSum[gen] += stopUs;
                        if (stopUs > pauseUsMax[gen]) pauseUsMax[gen] = stopUs;
                        if (stopUs > gcStopUsMax) gcStopUsMax = stopUs;
                        if (stopUs >= LongStopMs * 1000 && longCount < longUs.Length)
                        {
                            longGen[longCount] = gen == 2 && n2 == InducedGen2 ? 3 : gen; longUs[longCount] = stopUs; longBefore[longCount] = heapBefore; longAfter[longCount] = heap;
                            longMem[longCount] = MemoryLoad(); longWs[longCount] = Environment.WorkingSet; longAt[longCount] = DateTime.Now;
                            longCount++;
                        }
                    }
                    else if (gapUs > 5000)
                    {
                        stalls++;
                        if (gapUs > stallUsMax) stallUsMax = gapUs;
                        if (gapUs >= LongStopMs * 1000 && longCount < longUs.Length)
                        {
                            longGen[longCount] = -1; longUs[longCount] = gapUs; longBefore[longCount] = heapBefore; longAfter[longCount] = heap;
                            longMem[longCount] = MemoryLoad(); longWs[longCount] = Environment.WorkingSet; longAt[longCount] = DateTime.Now;
                            longCount++;
                        }
                    }
                }
                g0 = n0; g1 = n1; g2 = n2;
            }
        }

        private static long processAllocatedAt = -1;
        private static long windowAt = Stopwatch.GetTimestamp();

        public static void Report(bool write)
        {
            long now = Stopwatch.GetTimestamp();
            double seconds = Math.Max(0.001, (now - windowAt) / (double)Stopwatch.Frequency);
            long processAllocated = AppDomain.MonitoringIsEnabled ? AppDomain.CurrentDomain.MonitoringTotalAllocatedMemorySize : -1;
            if (write || lateOver > 0 || fellBehindWindow > 0)
            {
                Array.Sort(lates, 0, lateCount);
                Func<int, double> pct = p => lateCount == 0 ? 0 : lates[Math.Min(lateCount - 1, (lateCount * p) / 100)] / 1000.0;
                string gc;
                int st, mem; long stMax;
                lock (gate)
                {
                    gc = string.Format("gen0 {0} (longest {1:F1} ms, {2:F0} ms in all), gen1 {3} (longest {4:F1} ms, {5:F0} ms), gen2 {6} (longest {7:F1} ms, {8:F0} ms)",
                        pauses[0], pauseUsMax[0] / 1000.0, pauseUsSum[0] / 1000.0, pauses[1], pauseUsMax[1] / 1000.0, pauseUsSum[1] / 1000.0,
                        pauses[2], pauseUsMax[2] / 1000.0, pauseUsSum[2] / 1000.0);
                    st = stalls; stMax = stallUsMax; mem = memLoadMax;
                }
                log.InfoFormat("[perf] tick lateness: {0} ticks, p50 {1:F1} ms, p99 {2:F1} ms, max {3:F1} ms, over {4} ms: {5}; fell behind: {6} | GC stops: {7} | other stops over 5 ms: {8} (longest {9:F1} ms) | PC memory load up to {10}%",
                    lateCount, pct(50), pct(99), lateMax / 1000.0, LateLimitMs, lateOver, fellBehindWindow, gc, st, stMax / 1000.0, mem);
                if (mem >= HighMemoryLoad && DateTime.UtcNow - lastMemoryWarn > TimeSpan.FromMinutes(10))
                {
                    lastMemoryWarn = DateTime.UtcNow;
                    log.WarnFormat("[perf] PC memory load reached {0}%: from {1}% every gen2 is a blocking one; keep the host under 85% under play (gc-report.ps1)", mem, HighMemoryLoad);
                }
                if (threadAllocated != null && processAllocatedAt >= 0 && processAllocated >= 0)
                {
                    Func<long, double> mbs = b => b / seconds / (1 << 20);
                    long logic = AllocHandlers + AllocWorlds + AllocReport + AllocWaits;
                    log.InfoFormat("[perf] allocated MB/s: process {0:F2}, logic thread {1:F2} (handlers {2:F2}, worlds {3:F2}: {4}; [perf] lines {5:F2}, in the waits {6:F2}), other threads {7:F2}",
                        mbs(processAllocated - processAllocatedAt), mbs(logic), mbs(AllocHandlers), mbs(AllocWorlds),
                        string.Join(", ", allocByWorld.OrderByDescending(kv => kv.Value).Take(4).Select(kv => string.Format("{0}({1}) {2:F2}", kv.Key.Name, kv.Key.Id, mbs(kv.Value)))),
                        mbs(AllocReport), mbs(AllocWaits), mbs(processAllocated - processAllocatedAt - logic));
                }
            }
            lock (gate)
            {
                for (int i = 0; i < longCount; i++)
                {
                    long fell = longBefore[i] - longAfter[i];
                    log.InfoFormat("[perf] long GC stop: {0:HH:mm:ss.fff} {1} {2:F1} ms, heap {3:F0} -> {4:F0} MB ({5}), working set {7} MB, PC memory load {6}%",
                        longAt[i], longGen[i] < 0 ? "no collection counted" : longGen[i] == 3 ? "gen2 asked for" : "gen" + longGen[i], longUs[i] / 1000.0,
                        longBefore[i] / 1048576.0, longAfter[i] / 1048576.0,
                        longGen[i] < 2 || longGen[i] == 3 ? (fell > 0 ? string.Format("{0:F0} MB freed", fell / 1048576.0) : "nothing freed")
                            : fell > 16L << 20 ? string.Format("{0:F0} MB freed in the stop: blocking", fell / 1048576.0) : "nothing freed in the stop",
                        longMem[i], longWs[i] >> 20);
                }
                longCount = 0;
            }
            lateCount = lateOver = fellBehindWindow = 0;
            lateMax = 0;
            AllocHandlers = AllocWorlds = AllocReport = AllocWaits = 0;
            allocByWorld.Clear();
            lock (gate)
            {
                for (int g = 0; g < 3; g++) { pauses[g] = 0; pauseUsSum[g] = pauseUsMax[g] = 0; }
                stalls = 0; stallUsMax = 0; memLoadMax = 0;
            }
            processAllocatedAt = processAllocated;
            windowAt = now;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
