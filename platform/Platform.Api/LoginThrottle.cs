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

        public void Miss(string username)
        {
            if (streaks.Count >= MaxTracked && !streaks.ContainsKey(username)) MakeRoom();
            var streak = streaks.GetOrAdd(username, _ => new Streak());
            lock (streak)
            {
                if (now() - streak.Last > Forget) streak.Misses = 0;
                streak.Misses++;
                streak.Last = now();
            }
        }

        public void Success(string username) => streaks.TryRemove(username, out _);

        private void MakeRoom()
        {
            lock (pruneLock)
            {
                if (now() - lastPrune >= PruneEvery) { lastPrune = now(); Prune(); }
                if (streaks.Count < MaxTracked) return;
#pragma warning disable S1751
                foreach (var pair in streaks) { streaks.TryRemove(pair.Key, out _); break; }
#pragma warning restore S1751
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
// Last modified by raymond at 5:17 PM EST December 12th, 2026
