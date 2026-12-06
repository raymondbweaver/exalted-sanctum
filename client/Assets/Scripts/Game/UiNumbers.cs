using System.Collections.Generic;
using System.Globalization;

namespace ExaltedSanctum.Game
{
    public static class UiNumbers
    {
        private const int Low = -1024, High = 10000, MaxKept = 4096;
        private static readonly string[] small = new string[High - Low];
        private static readonly Dictionary<int, string> big = new Dictionary<int, string>();
        private static readonly Dictionary<long, string> pairs = new Dictionary<long, string>();
        private static readonly Dictionary<string, Dictionary<int, string>> prefixed = new Dictionary<string, Dictionary<int, string>>();

        public static string Of(int n)
        {
            if (n >= Low && n < High) return small[n - Low] ?? (small[n - Low] = n.ToString(CultureInfo.InvariantCulture));
            string s;
            if (big.TryGetValue(n, out s)) return s;
            if (big.Count >= MaxKept) big.Clear();
            return big[n] = n.ToString(CultureInfo.InvariantCulture);
        }

        public static string Ratio(int a, int b)
        {
            long key = ((long)a << 32) | (uint)b;
            string s;
            if (pairs.TryGetValue(key, out s)) return s;
            if (pairs.Count >= MaxKept) pairs.Clear();
            return pairs[key] = Of(a) + "/" + Of(b);
        }

        public static string Prefixed(string prefix, int n)
        {
            Dictionary<int, string> byNumber;
            if (!prefixed.TryGetValue(prefix, out byNumber))
            {
                if (prefixed.Count >= 256) prefixed.Clear();
                prefixed[prefix] = byNumber = new Dictionary<int, string>();
            }
            string s;
            if (byNumber.TryGetValue(n, out s)) return s;
            if (byNumber.Count >= MaxKept) byNumber.Clear();
            return byNumber[n] = prefix + Of(n);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
