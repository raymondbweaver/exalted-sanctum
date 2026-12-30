using System;
using System.Collections.Generic;
using wServer.realm.entities;

namespace wServer.realm
{
    public partial class Entity
    {
        [ThreadStatic] private static StatSheet scratchStats;
        [ThreadStatic] private static List<KeyValuePair<StatsType, object>> scratchSend;
        [ThreadStatic] private static StatSheet scratchOwn;
        [ThreadStatic] private static StatSheet scratchWhole;

        private static bool SameStat(object a, object b)
        {
            if (Equals(a, b)) return true;
            return a != null && b != null && a.GetType() != b.GetType() && a.ToString() == b.ToString();
        }

        private List<KeyValuePair<StatsType, object>> sharedStats;
        private List<int> sharedAt;
        private List<int> sharedChanged;
        private KeyValuePair<StatsType, object>[] sharedChangedStats;
        private int sharedVersion;
        private long sharedTick = -1;
        private int sharedUpdate;
        [ThreadStatic] private static List<KeyValuePair<StatsType, object>> scratchBuilt;
        [ThreadStatic] private static List<int> scratchAt;
        [ThreadStatic] private static List<int> scratchChanged;
        private const bool FullCompare = false;

        protected virtual bool HasViewerStats { get { return false; } }

        private List<KeyValuePair<StatsType, object>> SharedStats(long tick)
        {
            if (sharedStats != null && sharedTick == tick && sharedUpdate == UpdateCount) return sharedStats;
            long s0 = System.Diagnostics.Stopwatch.GetTimestamp();
            var made = MakeSharedStats(tick);
            TickProfile.Took(TickProfile.Part.Shared, s0);
            return made;
        }

        private List<KeyValuePair<StatsType, object>> MakeSharedStats(long tick)
        {
            var stats = scratchStats ?? (scratchStats = new StatSheet());
            stats.Clear();
            ExportStats(stats);
            var was = sharedStats;
            int next = sharedVersion + 1, shift = 0;
            var built = scratchBuilt ?? (scratchBuilt = new List<KeyValuePair<StatsType, object>>());
            var at = scratchAt ?? (scratchAt = new List<int>());
            var changed = scratchChanged ?? (scratchChanged = new List<int>());
            built.Clear();
            at.Clear();
            changed.Clear();
            for (int k = 0; k < stats.Count; k++)
            {
                var i = stats[k];
                object v = i.Value;
                int p = was == null ? -1 : PlaceOf(was, i.Key, k + shift);
                bool same = false;
                if (p >= 0)
                {
                    shift = p - k;
                    object old = was[p].Value;
                    if (v != null && old != null && v.GetType() == old.GetType() && v.Equals(old)) v = old;
                    same = ReferenceEquals(v, old);
                }
                if (!same) changed.Add(k);
                at.Add(same ? sharedAt[p] : next);
                built.Add(new KeyValuePair<StatsType, object>(i.Key, v));
            }
            sharedTick = tick;
            sharedUpdate = UpdateCount;
            if (sharedStats != null && changed.Count == 0 && built.Count == sharedStats.Count) return sharedStats;
            scratchBuilt = sharedStats ?? new List<KeyValuePair<StatsType, object>>();
            scratchAt = sharedAt ?? new List<int>();
            scratchChanged = sharedChanged ?? new List<int>();
            sharedStats = built;
            sharedAt = at;
            sharedWhole = null;
            sharedChanged = changed;
            sharedChangedStats = changed.Count == 0 ? NoStats : new KeyValuePair<StatsType, object>[changed.Count];
            for (int c = 0; c < changed.Count; c++) sharedChangedStats[c] = built[changed[c]];
            sharedVersion = next;
            return sharedStats;
        }

        internal static bool SendPhase;

        private KeyValuePair<StatsType, object>[] sharedWhole;

        private ObjectStats WholeShared(long tick)
        {
            var list = SharedStats(tick);
            return new ObjectStats { Id = Id, Position = new Position { X = X, Y = Y }, Stats = sharedWhole ?? (sharedWhole = list.ToArray()) };
        }

        private static int PlaceOf(List<KeyValuePair<StatsType, object>> list, StatsType key, int likely)
        {
            if (likely >= 0 && likely < list.Count && list[likely].Key == key) return likely;
            for (int k = 0; k < list.Count; k++) if (list[k].Key == key) return k;
            return -1;
        }

        private static void Compare(KeyValuePair<StatsType, object> i, bool sendAll, Dictionary<StatsType, object> prev, List<KeyValuePair<StatsType, object>> send)
        {
            object old;
            if (sendAll || !prev.TryGetValue(i.Key, out old) || !SameStat(old, i.Value))
            {
                send.Add(i);
                prev[i.Key] = i.Value;
            }
        }

        private object statsGate;

        internal static volatile bool ParallelStats;

        private ObjectStats ExportStatsCore(Player player, StatRecord prev)
        {
            var stats = scratchStats ?? (scratchStats = new StatSheet());
            var send = scratchSend ?? (scratchSend = new List<KeyValuePair<StatsType, object>>());
            send.Clear();
            var logic = Manager?.Logic;
            bool own = player == this || HasViewerStats || logic == null;
            StatSheet ownStats = null;
            if (player == this && !HasViewerStats && logic != null && !FullCompare)
            {
                ownStats = scratchOwn ?? (scratchOwn = new StatSheet());
                ownStats.Clear();
                ExportOwnStats(ownStats);
                ExportViewerStats(player, ownStats);
                foreach (var kv in SharedStats(logic.globalTime.tickCount))
                    if (ownStats.ContainsKey(kv.Key)) { ownStats = null; break; }
                if (ownStats != null) own = false;
            }
            if (own)
            {
                stats.Clear();
                ExportStats(stats);
                if (player == this) ExportOwnStats(stats);
                ExportViewerStats(player, stats);
            }

            bool known = prev != null;
            if (!known)
            {
                prev = player.NewRecord();
                prev.SentUpdate = UpdateCount;
                player.oldStats.Add(this, prev);
            }
            bool sendAll = !known || !player.firstExport;
            player.firstExport = true;

            KeyValuePair<StatsType, object>[] whole = null;
            if (own)
            {
                for (int k = 0; k < stats.Count; k++) Compare(stats[k], sendAll, prev, send);
                prev.Version = StatRecord.Unknown;
                player.NtFull++; player.NtCompared += stats.Count;
            }
            else
            {
                var arr = SharedStats(logic.globalTime.tickCount);
                bool quick = !sendAll && !FullCompare;
                if (quick && prev.Version == sharedVersion) player.NtSame++;
                else if (quick && prev.Version == sharedVersion - 1)
                {
                    foreach (int k in sharedChanged) Compare(arr[k], false, prev, send);
                    if (send.Count == sharedChangedStats.Length) whole = sharedChangedStats;
                    player.NtChanged++; player.NtCompared += sharedChanged.Count;
                }
                else if (quick && prev.Version > 0 && prev.Version < sharedVersion)
                {
                    var at = sharedAt;
                    int compared = 0;
                    for (int k = 0; k < at.Count; k++)
                        if (at[k] > prev.Version) { Compare(arr[k], false, prev, send); compared++; }
                    player.NtChanged++; player.NtCompared += compared;
                }
                else
                {
                    foreach (var i in arr) Compare(i, sendAll, prev, send);
                    player.NtFull++; player.NtCompared += arr.Count;
                }
                if (ownStats != null)
                {
                    for (int k = 0; k < ownStats.Count; k++) Compare(ownStats[k], sendAll, prev, send);
                    player.NtCompared += ownStats.Count;
                    whole = null;
                }
                prev.Version = sharedVersion;
            }

            return new ObjectStats
            {
                Id = Id,
                Position = new Position { X = X, Y = Y },
                Stats = whole ?? (send.Count == 0 ? NoStats : send.ToArray())
            };
        }

        private static readonly KeyValuePair<StatsType, object>[] NoStats = new KeyValuePair<StatsType, object>[0];
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
