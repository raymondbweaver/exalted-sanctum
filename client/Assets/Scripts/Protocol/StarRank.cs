namespace ExaltedSanctum.Protocol
{
    public static class StarRank
    {
        public const int QuestsPerClass = 5;
        private static readonly int[] Starts = { 19, 38, 57, 76, 95 };

        public static int Tier(int stars, int classes)
        {
            if (classes > 0 && stars >= classes * QuestsPerClass) return Starts.Length;
            int tier = 0;
            while (tier < Starts.Length && stars >= Starts[tier]) tier++;
            return tier;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
