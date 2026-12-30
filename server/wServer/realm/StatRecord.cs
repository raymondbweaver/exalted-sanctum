using System.Collections.Generic;

namespace wServer.realm
{
    internal static class StatBox
    {
        private const int Min = -1, Max = 65535;
        private static readonly object[] boxes = new object[Max - Min + 1];
        public static object Int(int v)
        {
            if (v < Min || v > Max) return v;
            return boxes[v - Min] ?? (boxes[v - Min] = v);
        }
    }

    public class StatRecord : Dictionary<StatsType, object>
    {
        public const int Unknown = -1;
        public int Version = Unknown;
        public int SentUpdate;

        public void Reset()
        {
            Clear();
            Version = Unknown;
            SentUpdate = 0;
        }

        private static readonly Stack<StatRecord> shared = new Stack<StatRecord>();
        private const int SharedMax = 2048;

        public static StatRecord Rent()
        {
            lock (shared)
                if (shared.Count > 0) return shared.Pop();
            return new StatRecord();
        }

        public static void Return(StatRecord rec, bool isReset)
        {
            lock (shared)
            {
                if (shared.Count >= SharedMax) return;
                if (!isReset) rec.Reset();
                shared.Push(rec);
            }
        }

        public void Forget(StatsType key)
        {
            Remove(key);
            Version = Unknown;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
