using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using log4net;

namespace wServer.realm
{
    internal static class TickProfile
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(TickProfile));

        public static long Behaviours;
        public static long UpdateTotal;
        public static long NewTickTotal;
        public static long SendOnLogic;
        public static long SerializeOnLogic;
        public static long PacketsOnLogic;
        public static long PreTick;
        public static long StatusesFull, StatusesChanged, StatusesSame, StatsCompared;
        public static long ParallelNewTicks;
        public static long DbWaits, DbWaitTicks, DbWaitMax;
        public static long DbQueued, DbQueueMsSum, DbQueueMsMax;
        public static long DbOldestConn;
        public static long DbDepthMax, DbDepthConn;
        public static long DbSlots, DbSlotMsSum, DbSlotMsMax;

        public static long UpdSight, UpdNew, UpdTiles, UpdRemoved, UpdStatics, UpdPacket, NtLoop, NtExport, NtSend;
        public static long TilesScanned, EntitiesVisited, PlayerTicks;
        public static long ShotSteps, ShotCandidates, ShotSweeps;
        public static long HitTests, HitTestNodes;
        public static long Volleys, VolleysSent, VolleysFar, VolleyOwnersBrought, FarStatusesHeld;
        public static long MissedHitShots, MissedHitReplays, MissedHitTicks;
        private static readonly Dictionary<string, int[]> missedHitsBy = new Dictionary<string, int[]>();
        public static void MissedHit(string player, int inWorld)
        {
            int[] n;
            if (!missedHitsBy.TryGetValue(player, out n)) missedHitsBy[player] = n = new int[2];
            n[0]++; n[1] = inWorld;
        }
        public static readonly long[] AllocUpd = new long[5];
        private static long allocMark;
        public static void AllocStage(int k) { long now = TickJitter.Allocated(); if (k >= 0) AllocUpd[k] += now - allocMark; allocMark = now; }
        public static long AllocUpdate, AllocUpdPacket, AllocNewTick, AllocNtExport, AllocNtSend, AllocPlayers, AllocEnemies, AllocShots;

        public static readonly bool ByBehaviour = Environment.GetEnvironmentVariable("EXALTEDSANCTUM_PERF_BEHAVIOURS") == "1";
        private static readonly Dictionary<Type, long[]> behaviourTypes = new Dictionary<Type, long[]>();
        public static void BehaviourTicked(Type t, long ticks)
        {
            long[] v;
            if (!behaviourTypes.TryGetValue(t, out v)) behaviourTypes[t] = v = new long[2];
            v[0] += ticks; v[1]++;
        }

        private static readonly Dictionary<object, HandledEntry> handled = new Dictionary<object, HandledEntry>();
        public static void Handled(Delegate d, long ticks)
        {
            object key = d.Target != null ? (object)d.Target.GetType() : d.Method;
            HandledEntry v;
            if (!handled.TryGetValue(key, out v)) handled[key] = v = new HandledEntry { First = d };
            v.Ticks += ticks; v.Count++;
        }

        private sealed class HandledEntry { public long Ticks, Count; public Delegate First; }

        public static long PromptMax;
        public static string PromptMaxWhat;
        public static void Prompted(Delegate d, long ticks) { if (ticks > PromptMax) { PromptMax = ticks; PromptMaxWhat = Describe(d); } }
        public static string Describe(Delegate d)
        {
            var m = d.Method;
            string type = m.DeclaringType == null ? "?" : m.DeclaringType.Name;
            var outer = m.DeclaringType == null ? null : m.DeclaringType.DeclaringType;
            return (outer != null ? outer.Name + "." : "") + type + "." + m.Name;
        }

        public static void DbQueueWait(long ms, int conn)
        {
            Interlocked.Increment(ref DbQueued);
            Interlocked.Add(ref DbQueueMsSum, ms);
            if (RaiseMax(ref DbQueueMsMax, ms)) Interlocked.Exchange(ref DbOldestConn, conn);
        }

        public static void DbDepth(int depth, int conn)
        {
            if (RaiseMax(ref DbDepthMax, depth)) Interlocked.Exchange(ref DbDepthConn, conn);
        }

        public static void DbSlotWait(long ms)
        {
            Interlocked.Increment(ref DbSlots);
            Interlocked.Add(ref DbSlotMsSum, ms);
            RaiseMax(ref DbSlotMsMax, ms);
        }

        private static bool RaiseMax(ref long max, long value)
        {
            long now;
            while (value > (now = Interlocked.Read(ref max)))
                if (Interlocked.CompareExchange(ref max, value, now) == now) return true;
            return false;
        }

        private sealed class WorldTicks
        {
            public readonly List<long> Ticks = new List<long>();
            public long Max = -1;
            public string MaxWhat;
        }
        private static readonly Dictionary<World, WorldTicks> worlds = new Dictionary<World, WorldTicks>();

        public static void WorldTicked(World w, long ticks)
        {
            WorldTicks t;
            if (!worlds.TryGetValue(w, out t)) worlds[w] = t = new WorldTicks();
            t.Ticks.Add(ticks);
            if (ticks > t.Max)
            {
                t.Max = ticks;
                t.MaxWhat = w.DescribeLastTick();
            }
        }

        public enum Part { Far, CollectActive, Shared, TickWalk, TickExport }
        private static readonly long[] partTicks = new long[5], partCounts = new long[5];
        [Conditional("EXALTEDSANCTUM_TEST")]
        public static void Took(Part p, long since, long count = 1)
        {
            Interlocked.Add(ref partTicks[(int)p], Stopwatch.GetTimestamp() - since);
            Interlocked.Add(ref partCounts[(int)p], count);
        }
        [Conditional("EXALTEDSANCTUM_TEST")]
        private static void ReportParts(double n, bool write)
        {
            if (write)
                log.Info("[perf] parts, all threads (b58): " + string.Join(", ", Enumerable.Range(0, partTicks.Length).Select(k =>
                    string.Format("{0} {1:F3} ms ({2:F1})", (Part)k, Ms(partTicks[k]) / n, partCounts[k] / n))));
            Array.Clear(partTicks, 0, partTicks.Length); Array.Clear(partCounts, 0, partCounts.Length);
        }

        public static double Ms(long ticks) { return ticks * 1000.0 / Stopwatch.Frequency; }

        private static long allocatedAtStart = -1;
        private static TimeSpan cpuAtStart;
        private static long windowStart = Stopwatch.GetTimestamp();

        public static void Start()
        {
            try { AppDomain.MonitoringIsEnabled = true; } catch (Exception) { }
        }

        public static void Report(int ticks, bool write, List<long> busy)
        {
            write |= DbWaits > 0;
            long now = Stopwatch.GetTimestamp();
            double seconds = Math.Max(0.001, (now - windowStart) / (double)Stopwatch.Frequency);
            long allocated = AppDomain.MonitoringIsEnabled ? AppDomain.CurrentDomain.MonitoringTotalAllocatedMemorySize : -1;
            var cpu = Process.GetCurrentProcess().TotalProcessorTime;
            if (write)
            {
                double n = Math.Max(1, ticks);
                if (busy.Count > 0)
                    log.InfoFormat("[perf] logic thread busy 99th {0} ms; allocated {1:F1} MB/s; before the worlds (packet handlers) {2:F2} ms a tick; longest prompt action {3:F1} ms ({4}); the process used {5:F0}% of one core",
                        busy[Math.Min(busy.Count - 1, (busy.Count * 99) / 100)],
                        allocatedAtStart >= 0 && allocated >= 0 ? (allocated - allocatedAtStart) / seconds / (1 << 20) : -1, Ms(PreTick) / n, Ms(PromptMax), PromptMaxWhat ?? "-", cpuAtStart.Ticks > 0 ? (cpu - cpuAtStart).TotalSeconds / seconds * 100 : -1);
                log.InfoFormat("[perf] behaviours {0:F2} ms a tick | SendUpdate {1:F2} ms (NewTick {2:F2}) | sends on the logic thread {3:F2} ms for {4:F0} packets, of it writing {5:F2} ms | database: logic thread waited {6} times, {7:F0} ms in all, longest {8:F0} ms; {9} items queued, waited avg {10:F0} ms, longest {11} ms",
                    Ms(Behaviours) / n, Ms(UpdateTotal) / n, Ms(NewTickTotal) / n, Ms(SendOnLogic) / n, PacketsOnLogic / n, Ms(SerializeOnLogic) / n,
                    DbWaits, Ms(DbWaitTicks), Ms(DbWaitMax), DbQueued, DbQueued > 0 ? DbQueueMsSum / (double)DbQueued : 0, DbQueueMsMax);
                if (UpdateTotal > 0)
                    log.InfoFormat("[perf] Update by part (server-100): sight {0:F2}, new entities {1:F2}, ground {2:F2} ({3:F0} squares), removed {4:F2}, map objects {5:F2}, packet {6:F2} ms | NewTick loop {7:F2}, stats {8:F2}, send {9:F2} ms | players' own ticks {10:F2} ms | {11:F0} entities from sight queries a tick",
                        Ms(UpdSight) / n, Ms(UpdNew) / n, Ms(UpdTiles) / n, TilesScanned / n, Ms(UpdRemoved) / n, Ms(UpdStatics) / n, Ms(UpdPacket) / n,
                        Ms(NtLoop) / n, Ms(NtExport) / n, Ms(NtSend) / n, Ms(PlayerTicks) / n, EntitiesVisited / n);
                if (AllocUpdate + AllocPlayers + AllocEnemies + AllocShots > 0)
                {
                    Func<long, double> mbs = b => b / seconds / (1 << 20);
                    log.InfoFormat("[perf] logic thread allocated MB/s by part: SendUpdate {0:F2} (sight {8:F2}, new entities {9:F2}, ground {10:F2}, removed {11:F2}, map objects {12:F2}, packet {1:F2}; NewTick {2:F2}: statuses {3:F2}, send {4:F2}) | players' own ticks {5:F2} | enemies, their shots made {6:F2} | projectiles' flight {7:F2}",
                        mbs(AllocUpdate), mbs(AllocUpdPacket), mbs(AllocNewTick), mbs(AllocNtExport), mbs(AllocNtSend), mbs(AllocPlayers), mbs(AllocEnemies), mbs(AllocShots), mbs(AllocUpd[0]), mbs(AllocUpd[1]), mbs(AllocUpd[2]), mbs(AllocUpd[3]), mbs(AllocUpd[4]));
                }
                if (ShotSteps + HitTests > 0)
                    log.InfoFormat("[perf] collision (server-100): {0:F0} HitTests a tick walked {1:F0} nodes; projectiles {2:F0} path samples, {3:F0} candidates tested, {4:F0} wall sweep steps",
                        HitTests / n, HitTestNodes / n, ShotSteps / n, ShotCandidates / n, ShotSweeps / n);
                if (MissedHitShots > 0 || missedHitsBy.Count > 0)
                    log.InfoFormat("[perf] missed hits: {0} ended enemy shots judged, {1} replayed against the spots, {2:F3} ms a tick | missed: {3}",
                        MissedHitShots, MissedHitReplays, Ms(MissedHitTicks) / n,
                        missedHitsBy.Count == 0 ? "none" : string.Join(", ", missedHitsBy.Select(kv => kv.Key + " " + kv.Value[0] + " (" + kv.Value[1] + " in its world)")));
                if (Volleys + FarStatusesHeld > 0)
                    log.InfoFormat("[perf] sight sends: {0:F1} volleys a tick, {1:F1} sent, {2:F1} not sent (over 30 tiles from their start), {3} shooters brought into a view for a volley; {4:F1} far players' statuses held back a tick",
                        Volleys / n, VolleysSent / n, VolleysFar / n, VolleyOwnersBrought, FarStatusesHeld / n);
                if (behaviourTypes.Count > 0)
                    log.Info("[perf] behaviour classes a tick: " + string.Join(", ", behaviourTypes.OrderByDescending(kv => kv.Value[0]).Take(10).Select(kv =>
                        string.Format("{0} {1:F2} ms ({2:F0})", kv.Key.Name, Ms(kv.Value[0]) / n, kv.Value[1] / n))));
                if (StatusesFull + StatusesChanged + StatusesSame > 0)
                    log.InfoFormat("[perf] NewTick statuses: {0:F0} a tick, {1:F0} compared in full, {2:F0} from the changed list, {3:F0} unchanged since the viewer's last; {4:F0} stats compared a tick; {5:F1} worlds a tick built them on several threads",
                        (StatusesFull + StatusesChanged + StatusesSame) / n, StatusesFull / n, StatusesChanged / n, StatusesSame / n, StatsCompared / n, ParallelNewTicks / n);
                if (DbQueued > 0)
                    log.InfoFormat("[perf] database queues: oldest item waited {0} ms (conn {1}); deepest client queue {2} items (conn {3}); drain slots ({4}) waited for {5} times, avg {6:F0} ms, longest {7} ms",
                        DbQueueMsMax, DbOldestConn, DbDepthMax, DbDepthConn, wServer.networking.DatabaseHandler.MaxDrains, DbSlots, DbSlots > 0 ? DbSlotMsSum / (double)DbSlots : 0, DbSlotMsMax);
                if (handled.Count > 0)
                    log.Info("[perf] handlers a tick: " + string.Join(", ", handled.Values.OrderByDescending(e => e.Ticks).Take(6).Select(e =>
                    {
                        var m = e.First.Method;
                        return string.Format("{0} {1:F2} ms ({2:F1})", (m.DeclaringType != null && m.DeclaringType.DeclaringType != null ? m.DeclaringType.DeclaringType.Name : m.DeclaringType == null ? "?" : m.DeclaringType.Name) + "." + m.Name, Ms(e.Ticks) / n, e.Count / n);
                    })));
                foreach (var kv in worlds.OrderByDescending(kv => kv.Value.Ticks.Sum()).Take(6))
                {
                    var t = kv.Value.Ticks;
                    t.Sort();
                    log.InfoFormat("[perf] world {0}({1}): {2} ticks, mean {3:F2} ms, 99th {4:F2} ms, longest {5:F2} ms: {6}",
                        kv.Key.Name, kv.Key.Id, t.Count, Ms((long)t.Average()), Ms(t[Math.Min(t.Count - 1, (t.Count * 99) / 100)]), Ms(kv.Value.Max), kv.Value.MaxWhat);
                }
            }
            ReportParts(Math.Max(1, ticks), write);
            worlds.Clear();
            handled.Clear();
            missedHitsBy.Clear(); MissedHitShots = MissedHitReplays = MissedHitTicks = 0;
            Volleys = VolleysSent = VolleysFar = VolleyOwnersBrought = FarStatusesHeld = 0;
            behaviourTypes.Clear();
            UpdSight = UpdNew = UpdTiles = UpdRemoved = UpdStatics = UpdPacket = NtLoop = NtExport = NtSend = 0;
            Array.Clear(AllocUpd, 0, AllocUpd.Length);
            AllocUpdate = AllocUpdPacket = AllocNewTick = AllocNtExport = AllocNtSend = AllocPlayers = AllocEnemies = AllocShots = 0;
            TilesScanned = EntitiesVisited = PlayerTicks =ShotSteps = ShotCandidates = ShotSweeps = HitTests = HitTestNodes = 0;
            Behaviours =UpdateTotal = NewTickTotal = SendOnLogic = SerializeOnLogic = PacketsOnLogic = PreTick = 0;
            StatusesFull = StatusesChanged = StatusesSame = StatsCompared = ParallelNewTicks = 0;
            DbWaits = DbWaitTicks = DbWaitMax = 0;
            PromptMax = 0; PromptMaxWhat = null;
            Interlocked.Exchange(ref DbQueued, 0); Interlocked.Exchange(ref DbQueueMsSum, 0); Interlocked.Exchange(ref DbQueueMsMax, 0);
            Interlocked.Exchange(ref DbDepthMax, 0); Interlocked.Exchange(ref DbSlots, 0); Interlocked.Exchange(ref DbSlotMsSum, 0); Interlocked.Exchange(ref DbSlotMsMax, 0);
            allocatedAtStart = allocated;
            cpuAtStart = cpu;
            windowStart = now;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
