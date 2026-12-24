using System;
using System.Collections.Concurrent;

namespace ExaltedSanctum.Platform
{
    public sealed class LoginThrottle
    {
        private const int FreeMisses = 5;
        private static readonly TimeSpan MaxWait = TimeSpan.FromMinutes(5);
        private static readonly TimeSpan Forget = TimeSpan.FromMinutes(15);
        private const int MaxTracked = 20000;

        private sealed class Streak { public int Misses; public DateTime Last; }
        private readonly ConcurrentDictionary<string, Streak> streaks = new ConcurrentDictionary<string, Streak>(StringComparer.OrdinalIgnoreCase);
        private readonly Func<DateTime> now;
        private static readonly TimeSpan PruneEvery = TimeSpan.FromMinutes(1);
        private readonly object pruneLock = new object();
        private DateTime lastPrune = DateTime.MinValue;

        public LoginThrottle() : this(() => DateTime.UtcNow) { }
        public LoginThrottle(Func<DateTime> clock) { now = clock; }

        private static TimeSpan WaitFor(int misses) =>
            misses < FreeMisses ? TimeSpan.Zero : TimeSpan.FromSeconds(Math.Min(MaxWait.TotalSeconds, Math.Pow(2, Math.Min(misses - FreeMisses + 1, 16))));

        public TimeSpan Wait(string username)
        {
            if (!streaks.TryGetValue(username, out var streak)) return TimeSpan.Zero;
            lock (streak)
            {
                var left = streak.Last + WaitFor(streak.Misses) - now();
                return left > TimeSpan.Zero ? left : TimeSpan.Zero;
            }
        }

        public TimeSpan Begin(string username)
        {
            var streak = Entry(username);
            lock (streak)
            {
                var left = streak.Last + WaitFor(streak.Misses) - now();
                if (left > TimeSpan.Zero) return left;
                Count(streak);
                return TimeSpan.Zero;
            }
        }

        public void Cancel(string username)
        {
            if (!streaks.TryGetValue(username, out var streak)) return;
            lock (streak) if (streak.Misses > 0) streak.Misses--;
        }

        private Streak Entry(string username)
        {
            if (streaks.Count >= MaxTracked && !streaks.ContainsKey(username)) MakeRoom();
            return streaks.GetOrAdd(username, _ => new Streak());
        }

        private void Count(Streak streak)
        {
            if (now() - streak.Last > Forget) streak.Misses = 0;
            streak.Misses++;
            streak.Last = now();
        }

        public void Miss(string username)
        {
            var streak = Entry(username);
            lock (streak) Count(streak);
        }

        public void Success(string username) => streaks.TryRemove(username, out _);

        private const int EvictSample = 64;

        private void MakeRoom()
        {
            lock (pruneLock)
            {
                if (now() - lastPrune >= PruneEvery) { lastPrune = now(); Prune(); }
                if (streaks.Count < MaxTracked) return;
                string drop = "";
                int fewest = int.MaxValue, seen = 0;
                DateTime oldest = DateTime.MaxValue;
                foreach (var pair in streaks)
                {
                    int misses = pair.Value.Misses;
                    DateTime last = pair.Value.Last;
                    if (misses < fewest || (misses == fewest && last < oldest)) { drop = pair.Key; fewest = misses; oldest = last; }
                    if (++seen >= EvictSample) break;
                }
                if (seen > 0) streaks.TryRemove(drop, out _);
            }
        }

        private void Prune()
        {
            var cutoff = now() - Forget;
            foreach (var pair in streaks)
                if (pair.Value.Last < cutoff) streaks.TryRemove(pair.Key, out _);
        }

        public int Tracked => streaks.Count;
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
