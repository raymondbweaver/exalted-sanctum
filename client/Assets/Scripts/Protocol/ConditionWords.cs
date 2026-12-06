namespace ExaltedSanctum.Protocol
{
    public static class ConditionWords
    {
        public const int Word0Stat = 29, Word1Stat = 69, Word2Stat = 70;
        public const int HexStacksBit = 1;

        public static ulong Bit(int n)
        {
            if (n <= 0 || n > 63) return 0;
            return n < 32 ? 1UL << (n - 1) : 1UL << n;
        }

        public static int Word0(ulong flags) { return (int)(uint)flags; }
        public static int Word1(ulong flags) { return (int)(uint)(flags >> 32); }
        public static ulong Join(int word0, int word1) { return (uint)word0 | (ulong)(uint)word1 << 32; }

        public static int Mask(int n, out int word)
        {
            word = n < 32 ? 0 : 1;
            if (n <= 0 || n > 63) return 0;
            return n < 32 ? 1 << (n - 1) : 1 << (n - 32);
        }

        public static bool Has(int word0, int word1, int n)
        {
            int w, m = Mask(n, out w);
            return m != 0 && ((w == 0 ? word0 : word1) & m) != 0;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
