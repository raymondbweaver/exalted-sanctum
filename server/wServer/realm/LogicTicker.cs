using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using log4net;
using db;

namespace wServer.realm
{
    public class LogicTicker
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(LogicTicker));
        private readonly ConcurrentQueue<Pending>[] pendings;

        private struct Pending
        {
            public Action<RealmTime> Callback;
            public LogicWork Work;
            public object A, B;
            public long N;
            public int M;
            public long At;
            public networking.Client From;
            public long Seq;
            public Pending(Action<RealmTime> callback) { Callback = callback; Work = null; A = B = null; N = 0; M = 0; At = Stopwatch.GetTimestamp(); From = networking.Client.Handling; Seq = From != null ? From.WorkQueued() : 0; }
            public Pending(LogicWork work, object a, object b, long n, int m) { Callback = null; Work = work; A = a; B = b; N = n; M = m; At = Stopwatch.GetTimestamp(); From = networking.Client.Handling; Seq = From != null ? From.WorkQueued() : 0; }
            public Delegate Run { get { return (Delegate)Work ?? Callback; } }
        }

        public delegate void LogicWork(RealmTime time, object a, object b, long n, int m);

        public int MsPT;
        public int TPS;

        public RealmTime globalTime;

        public LogicTicker(RealmManager manager)
        {
            Manager = manager;
            pendings = new ConcurrentQueue<Pending>[5];
            for (int i = 0; i < 5; i++)
                pendings[i] = new ConcurrentQueue<Pending>();

            TPS = manager.TPS;
            MsPT = 1000 / TPS;
        }

        public RealmManager Manager { get; private set; }

        public int TicksFor(int ms)
        {
            return Math.Max(1, ms / MsPT);
        }

        public const int UpdateMs = 100;

        public const int ExaltTickMs = 200;

        public int UpdatesPerTick { get { return Math.Max(1, MsPT / UpdateMs); } }

        public int UpdatesFor(int ms)
        {
            return Math.Max(1, ms / Math.Min(MsPT, UpdateMs));
        }

        private static readonly Stopwatch serverClock = Stopwatch.StartNew();

        public static int ServerMs { get { return (int)serverClock.ElapsedMilliseconds; } }

        public int QueuedActions
        {
            get
            {
                int depth = prompts.Count + arrivals.Count;
                foreach (var i in pendings) depth += i.Count;
                return depth;
            }
        }

        public void AddPendingAction(Action<RealmTime> callback)
        {
            AddPendingAction(callback, PendingPriority.Normal);
        }

        public void AddPendingAction(Action<RealmTime> callback, PendingPriority priority)
        {
            pendings[(int)priority].Enqueue(new Pending(callback));
        }

        public void AddPendingAction(LogicWork work, object a, object b, long n = 0, int m = 0, PendingPriority priority = PendingPriority.Normal)
        {
            pendings[(int)priority].Enqueue(new Pending(work, a, b, n, m));
        }

        private readonly ConcurrentQueue<Pending> arrivals = new ConcurrentQueue<Pending>();

        public void AddArrivalAction(Action<RealmTime> callback)
        {
            arrivals.Enqueue(new Pending(callback));
        }

        public void AddArrivalAction(LogicWork work, object a, object b, long n = 0, int m = 0)
        {
            arrivals.Enqueue(new Pending(work, a, b, n, m));
        }

        private readonly ConcurrentQueue<Pending> prompts = new ConcurrentQueue<Pending>();
        private readonly AutoResetEvent promptWake = new AutoResetEvent(false);
        private TickTimer fine;
        private WaitHandle[] fineWait;
        public static bool FineWait = true;

        public void AddPromptAction(Action<RealmTime> callback)
        {
            prompts.Enqueue(new Pending(callback));
            promptWake.Set();
        }

        private void RunPrompts()
        {
            string phase = Phase;
            Phase = "prompt actions";
            if (Drain(prompts, DrainUntil(), "prompt action", true)) promptWake.Set();
            Phase = phase;
        }

        private void RunArrivals()
        {
            Drain(arrivals, DrainUntil(), "arrival action", false);
        }

        private static long DrainUntil()
        {
            return Stopwatch.GetTimestamp() + networking.TransportLimits.LogicDrainMs * Stopwatch.Frequency / 1000;
        }

        private bool Drain(ConcurrentQueue<Pending> queue, long until, string what, bool prompted)
        {
            Pending item;
            while (queue.TryDequeue(out item))
            {
                if (item.From != null && item.From.RanEarly(item.Seq)) continue;
                if (item.From != null && item.From.SavesClosed) { item.From.WorkDone(); continue; }
                long h0 = Stopwatch.GetTimestamp();
                int waited = (int)Math.Min(int.MaxValue, (h0 - item.At) * 1000 / Stopwatch.Frequency);
                if (waited > networking.TransportLimits.LogicOldestMax) networking.TransportLimits.LogicOldestMax = waited;
                try
                {
                    if (item.Work != null) item.Work(globalTime, item.A, item.B, item.N, item.M);
                    else item.Callback(globalTime);
                    if (prompted) TickProfile.Prompted(item.Run, Stopwatch.GetTimestamp() - h0);
                    else TickProfile.Handled(item.Run, Stopwatch.GetTimestamp() - h0);
                }
                catch (Exception ex)
                {
                    RepeatedErrors.Error(log, what + "|" + ex.GetType().Name + "|" + ex.Message + "|" + ex.TargetSite, char.ToUpper(what[0]) + what.Substring(1) + " failed", ex);
                }
                item.From?.WorkDone();
                if (Stopwatch.GetTimestamp() > until && !queue.IsEmpty)
                {
                    networking.TransportLimits.LogicDrainsCut++;
                    return true;
                }
            }
            return false;
        }

        internal void RunQueuedOf(networking.Client client)
        {
            RunQueuedOf(client, arrivals, "arrival action");
            foreach (var i in pendings) RunQueuedOf(client, i, "pending action");
        }

        private void RunQueuedOf(networking.Client client, ConcurrentQueue<Pending> queue, string what)
        {
            foreach (var item in queue)
            {
                if (item.From != client || !client.RunsEarly(item.Seq)) continue;
                long h0 = Stopwatch.GetTimestamp();
                try
                {
                    if (item.Work != null) item.Work(globalTime, item.A, item.B, item.N, item.M);
                    else item.Callback(globalTime);
                    TickProfile.Handled(item.Run, Stopwatch.GetTimestamp() - h0);
                }
                catch (Exception ex)
                {
                    RepeatedErrors.Error(log, what + "|" + ex.GetType().Name + "|" + ex.Message + "|" + ex.TargetSite, char.ToUpper(what[0]) + what.Substring(1) + " failed", ex);
                }
                client.WorkDone();
            }
        }

        private static Thread logicThread;
        public static bool IsLogicThread { get { return Thread.CurrentThread == logicThread; } }
        public static int LogicThreadId { get { var t = logicThread; return t == null ? -1 : t.ManagedThreadId; } }

        public static volatile string WaitingFor;
        public static volatile string Phase = "starting";
        public static volatile World TickingWorld;
        private static long lastLoopAt = -1;
        public static long LastLoopAt { get { return Interlocked.Read(ref lastLoopAt); } }

        public void TickLoop()
        {
            logicThread = Thread.CurrentThread;
            log.Info("Logic loop started.");
            var watch = new Stopwatch();
            long count = 0;

            watch.Start();
            globalTime = new RealmTime();
            long dueAt = watch.ElapsedMilliseconds;
            fine = FineWait ? TickTimer.Create() : null;
            if (fine != null) fineWait = new WaitHandle[] { promptWake, fine };
            log.InfoFormat("Wait between ticks: {0}", fine != null ? "high-resolution timer, 0.6 ms spin" : "1 ms timer, 2 ms spin");
            TickJitter.Start();
            long allocAt = TickJitter.Allocated();
            do
            {
                if (Manager.Terminating) break;

                long late = watch.ElapsedMilliseconds - dueAt;
                TickJitter.TickStarted(watch.ElapsedTicks * 1000000 / Stopwatch.Frequency - dueAt * 1000);
                long alloc = TickJitter.Allocated();
                TickJitter.AllocWaits += alloc - allocAt;
                if (late > 1000) { log.WarnFormat("Logic loop fell {0} ms behind; the rest is skipped", late); TickJitter.Behind(); dueAt += late / MsPT * MsPT; late %= MsPT; }

                var loopStartMS = watch.ElapsedMilliseconds;
                Interlocked.Exchange(ref lastLoopAt, ServerMs);
                count++;

                globalTime.tickTimes = dueAt;
                globalTime.tickCount = count;
                globalTime.thisTickCounts = 1;
                globalTime.thisTickTimes = MsPT;

                long preTick = Stopwatch.GetTimestamp(), tickCycles0 = TickCpu.Cycles();
                int depth = prompts.Count + arrivals.Count;
                foreach (var i in pendings) depth += i.Count;
                if (depth > networking.TransportLimits.LogicDepthMax) networking.TransportLimits.LogicDepthMax = depth;
                networking.NetworkHandler.SampleQueues();
                RunPrompts();
                Phase = "arrivals";
                RunArrivals();
                Phase = "pending actions";
                long until = DrainUntil();
                foreach (var i in pendings)
                    if (Drain(i, until, "pending action", false)) break;
                Manager.Restart.Tick();
                Manager.Drain.Tick(count);
                WorldSlot.Current?.Tick(count);
                TickProfile.PreTick += Stopwatch.GetTimestamp() - preTick;
                long allocWorlds = TickJitter.Allocated();
                TickJitter.AllocHandlers += allocWorlds - alloc;

                var worldsStartMS = watch.ElapsedMilliseconds;
                Phase = "ticking worlds";
                TickWorlds();
                TickingWorld = null;
                Phase = "updates between ticks";
                long allocReport = TickJitter.Allocated();
                TickJitter.AllocWorlds += allocReport - allocWorlds;
                perfTickCycles += TickCpu.Cycles() - tickCycles0;
                RecordPerf(watch.ElapsedMilliseconds - worldsStartMS, watch.ElapsedMilliseconds - loopStartMS, late);
                allocAt = TickJitter.Allocated();
                TickJitter.AllocReport += allocAt - allocReport;

                int updates = UpdatesPerTick;
                for (int u = 1; u < updates; u++)
                {
                    var at = dueAt + (long)MsPT * u / updates;
                    if (watch.ElapsedMilliseconds >= at + MsPT / updates) continue;
                    WaitUntil(watch, at);
                    var updateStartMS = watch.ElapsedMilliseconds;
                    RunArrivals();
                    UpdateWorlds();
                    RecordUpdatePerf(watch.ElapsedMilliseconds - updateStartMS);
                }

                Phase = "waiting for the next tick";
                dueAt += MsPT;
                WaitUntil(watch, dueAt);
            } while (true);
            log.Info("Logic loop stopped.");
        }

        private void WaitUntil(Stopwatch watch, long deadline)
        {
            if (fine != null && WaitUntilFine(watch, deadline)) return;
            long remaining;
            while ((remaining = deadline - watch.ElapsedMilliseconds) > 2)
                if (promptWake.WaitOne((int)(remaining - 2)))
                {
                    long r0 = watch.ElapsedMilliseconds;
                    RunPrompts();
                    if (busyThisTick >= 0) busyThisTick += watch.ElapsedMilliseconds - r0;
                }
            while (watch.ElapsedMilliseconds < deadline)
                Thread.SpinWait(50);
        }

        private bool WaitUntilFine(Stopwatch watch, long deadline)
        {
            long due = deadline * Stopwatch.Frequency / 1000, remaining;
            while ((remaining = due - TickTimer.SpinTicks - watch.ElapsedTicks) > 0)
            {
                if (!fine.Arm(remaining)) { fine = null; return false; }
                if (WaitHandle.WaitAny(fineWait) == 0)
                {
                    long r0 = watch.ElapsedMilliseconds;
                    RunPrompts();
                    if (busyThisTick >= 0) busyThisTick += watch.ElapsedMilliseconds - r0;
                }
            }
            while (watch.ElapsedTicks < due)
                Thread.SpinWait(50);
            return true;
        }

        private void UpdateWorlds()
        {
            foreach (var i in Manager.Worlds.Where(_ => _.Key != 0))
            {
                if (i.Value.Quarantined) continue;
                foreach (var player in i.Value.Players.Values)
                {
                    try
                    {
                        if (player.Owner == i.Value) player.SendUpdate(false);
                    }
                    catch (Exception ex)
                    {
                        RepeatedErrors.Error(log, "mid-tick update|" + ex.GetType().Name + "|" + ex.TargetSite, "Update between ticks failed", ex);
                    }
                }
            }
        }

        private long perfWindowStart = Environment.TickCount64;
        private int perfTicks, perfOverruns, perfCatchUpTicks;
        private long perfWorldsSum, perfWorldsMax, perfLoopMax;
        private int perfGc0, perfGc1, perfGc2;
        private long perfCpu0 = -1, perfCycles0 = -1, perfAlloc0 = -1;
        private long perfContention0;
        private long perfTickCycles;
        private int perfUpdates; private long perfUpdatesSum, perfUpdatesMax;

        private readonly System.Collections.Generic.List<long> perfBusy = new System.Collections.Generic.List<long>();
        private long busyThisTick = -1;
        private readonly System.Collections.Generic.Dictionary<World, long> perfWorldTicks = new System.Collections.Generic.Dictionary<World, long>();

        public sealed class TickWindow
        {
            public DateTime At;
            public int Ticks, BudgetMs, OverBudget, Late;
            public double BusyAverageMs;
            public long Busy95Ms, BusyMaxMs;
        }
        public static volatile TickWindow LastWindow;

        private void RecordUpdatePerf(long ms)
        {
            if (busyThisTick >= 0) busyThisTick += ms;
            perfUpdates++;
            perfUpdatesSum += ms;
            if (ms > perfUpdatesMax) perfUpdatesMax = ms;
        }

        private void RecordPerf(long worldsMS, long loopMS, long lateMS)
        {
            perfTicks++;
            perfWorldsSum += worldsMS;
            if (worldsMS > perfWorldsMax) perfWorldsMax = worldsMS;
            if (loopMS > perfLoopMax) perfLoopMax = loopMS;
            if (loopMS > MsPT) perfOverruns++;
            if (lateMS >= MsPT) perfCatchUpTicks++;
            if (busyThisTick >= 0) perfBusy.Add(busyThisTick);
            busyThisTick = loopMS;

            if (Environment.TickCount64 - perfWindowStart < 10000) return;
            int players = Manager.Clients.Count(c => c.Value.Player != null);
            int g0 = GC.CollectionCount(0), g1 = GC.CollectionCount(1), g2 = GC.CollectionCount(2);
            if (perfBusy.Count > 0)
            {
                perfBusy.Sort();
                LastWindow = new TickWindow
                {
                    At = DateTime.UtcNow, Ticks = perfTicks, BudgetMs = MsPT, OverBudget = perfOverruns, Late = perfCatchUpTicks,
                    BusyAverageMs = perfBusy.Average(), Busy95Ms = perfBusy[perfBusy.Count * 95 / 100], BusyMaxMs = perfBusy[perfBusy.Count - 1]
                };
            }
            if (players > 0 || perfOverruns > 0)
            {
                log.InfoFormat("[perf] {0} ticks: world work avg {1:F1} ms, max {2} ms | slowest full loop {3} ms (budget {4} ms) | over budget: {5}, catch-up ticks: {6} | entities ticked/tick: {7} | GC gen0/1/2: {8}/{9}/{10} | players: {11}",
                    perfTicks, perfWorldsSum / (double)Math.Max(1, perfTicks), perfWorldsMax, perfLoopMax, MsPT,
                    perfOverruns, perfCatchUpTicks, World.TickedEntities / Math.Max(1, perfTicks),
                    g0 - perfGc0, g1 - perfGc1, g2 - perfGc2, players);
                if (perfUpdates > 0)
                    log.InfoFormat("[perf] {0} Updates between ticks: avg {1:F1} ms, max {2} ms", perfUpdates, perfUpdatesSum / (double)perfUpdates, perfUpdatesMax);
                log.InfoFormat("[perf] where the time goes (per tick): players+updates {0:F1} ms, enemies {1:F1} ms, projectiles {2:F1} ms for {3:F0} live projectiles", World.PerfPlayersMs * 1000.0 / System.Diagnostics.Stopwatch.Frequency / Math.Max(1, perfTicks), World.PerfEnemiesMs * 1000.0 / System.Diagnostics.Stopwatch.Frequency / Math.Max(1, perfTicks), World.PerfProjectilesMs * 1000.0 / System.Diagnostics.Stopwatch.Frequency / Math.Max(1, perfTicks), World.PerfProjectileCount / (double)Math.Max(1, perfTicks));
                double f = 1000.0 / System.Diagnostics.Stopwatch.Frequency / Math.Max(1, perfTicks);
                var top = World.PerfTypes.GroupBy(kv => World.PerfTypeName(kv.Key)).Select(g => new { Name = g.Key, Ticks = g.Sum(kv => kv.Value[0]), Count = g.Sum(kv => kv.Value[1]) })
                    .OrderByDescending(t => t.Ticks).Take(8).Select(t => string.Format("{0} {1:F2}ms ({2:F0} ticked)", t.Name, t.Ticks * f, t.Count / (double) Math.Max(1, perfTicks)));
                log.Info("[perf] costliest per tick: " + string.Join(", ", top));
                if (perfBusy.Count > 0)
                {
                    perfBusy.Sort();
                    int realms = Manager.Monitor.OpenRealms().Length;
                    log.InfoFormat("[perf] logic thread busy per tick: avg {0:F1} ms, median {1} ms, 95th {2} ms, max {3} ms of {4} ms | realms open: {5} | memory: GC heap {6} MB, working set {7} MB",
                        perfBusy.Average(), perfBusy[perfBusy.Count / 2], perfBusy[(perfBusy.Count * 95) / 100], perfBusy[perfBusy.Count - 1], MsPT, realms,
                        GC.GetTotalMemory(false) >> 20, Environment.WorkingSet >> 20);
                }
                long cpu1 = TickCpu.Time(), cyc1 = TickCpu.Cycles(), al1 = TickJitter.Allocated();
                if (perfCpu0 >= 0 && cpu1 >= 0)
                    log.InfoFormat("[perf] logic thread own CPU per tick (b54): {0:F3} ms, {1:F3} M cycles, allocated {2:F1} KB | {3} ticks | the ticks' work {4:F3} M cycles (no waits, no spin) | NewTick workers {5:F3} M cycles, {6:F1} KB | lock contentions (process) {7:F1}",
                        (cpu1 - perfCpu0) / 10000.0 / Math.Max(1, perfTicks), (cyc1 - perfCycles0) / 1e6 / Math.Max(1, perfTicks),
                        (al1 - perfAlloc0) / 1024.0 / Math.Max(1, perfTicks), perfTicks, perfTickCycles / 1e6 / Math.Max(1, perfTicks),
                        Interlocked.Read(ref ParallelNewTick.WorkerCycles) / 1e6 / Math.Max(1, perfTicks), Interlocked.Read(ref ParallelNewTick.WorkerAlloc) / 1024.0 / Math.Max(1, perfTicks),
                        (Monitor.LockContentionCount - perfContention0) / (double) Math.Max(1, perfTicks));
                Interlocked.Exchange(ref ParallelNewTick.WorkerCycles, 0); Interlocked.Exchange(ref ParallelNewTick.WorkerAlloc, 0);
                log.Info("[perf] world ticks per tick: " + string.Join(", ", perfWorldTicks.OrderByDescending(kv => kv.Value).Take(6)
                    .Select(kv => string.Format("{0}({1}) {2:F2}ms", kv.Key.Name, kv.Key.Id, kv.Value * f))));
                log.Info(networking.TransportLimits.Report(networking.TlsFront.HandshakesInProgress));
                var order = networking.UpdateOrder.Report();
                if (order != null) log.Warn(order);
            }
            else networking.TransportLimits.Report(0);
            TickProfile.Report(perfTicks, players > 0 || perfOverruns > 0, perfBusy);
            TickJitter.Report(players > 0 || perfOverruns > 0);
            perfBusy.Clear();
            perfWorldTicks.Clear();
            World.PerfTypes.Clear();
            RepeatedErrors.Flush();
            World.PerfPlayersMs = World.PerfEnemiesMs = World.PerfProjectilesMs = World.PerfProjectileCount = 0;
            perfWindowStart = Environment.TickCount64;
            perfTicks = perfOverruns = perfCatchUpTicks = 0;
            perfWorldsSum = perfWorldsMax = perfLoopMax = 0;
            perfUpdates = 0; perfUpdatesSum = perfUpdatesMax = 0;
            perfGc0 = g0; perfGc1 = g1; perfGc2 = g2;
            perfCpu0 = TickCpu.Time(); perfCycles0 = TickCpu.Cycles(); perfAlloc0 = TickJitter.Allocated(); perfTickCycles = 0; perfContention0 = Monitor.LockContentionCount;
            World.TickedEntities = 0;
        }

        private void TickWorlds()
        {
            foreach (var i in Manager.Worlds.Where(_ => _.Key != 0))
            {
                long started = Stopwatch.GetTimestamp(), allocated = TickJitter.Allocated();
                try
                {
                    TickingWorld = i.Value;
                    if (i.Value.Quarantined) { i.Value.QuarantineStep(); continue; }
                    i.Value.Tick(globalTime);
                }
                catch (Exception ex)
                {
                    log.Error("Tick failed in world " + i.Value.Name + ":", ex);
                }
                long spent, took = Stopwatch.GetTimestamp() - started;
                perfWorldTicks.TryGetValue(i.Value, out spent);
                perfWorldTicks[i.Value] = spent + took;
                TickProfile.WorldTicked(i.Value, took);
                TickJitter.WorldAllocated(i.Value, TickJitter.Allocated() - allocated);
            }
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
