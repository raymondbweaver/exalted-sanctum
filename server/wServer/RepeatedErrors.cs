using System;
using System.Collections.Concurrent;
using log4net;

namespace wServer
{
    public static class RepeatedErrors
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(RepeatedErrors));
        private static readonly ConcurrentDictionary<string, int[]> seen = new ConcurrentDictionary<string, int[]>();

        public static void Error(ILog to, string key, string message, Exception ex)
        {
            int[] count;
            if (seen.TryGetValue(key, out count))
            {
                System.Threading.Interlocked.Increment(ref count[0]);
                return;
            }
            if (seen.TryAdd(key, new int[1]))
                to.Error(message + " (later repeats are counted, not logged)", ex);
        }

        public static void Flush()
        {
            foreach (var kv in seen)
            {
                int n = System.Threading.Interlocked.Exchange(ref kv.Value[0], 0);
                if (n > 0) log.WarnFormat("Repeated {0} more times since the last report: {1}", n, kv.Key);
            }
        }

        public static void Forget(string text)
        {
            foreach (var kv in seen)
            {
                if (kv.Key.IndexOf(text, StringComparison.Ordinal) < 0) continue;
                int[] count;
                if (seen.TryRemove(kv.Key, out count) && count[0] > 0)
                    log.WarnFormat("Repeated {0} more times before the world closed: {1}", count[0], kv.Key);
            }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
