using System;

namespace ExaltedSanctum.Protocol
{
    public static class PetRules
    {
        public const int Common = 0, Uncommon = 1, Rare = 2, Legendary = 3, Divine = 4;
        public static readonly int[] MaxLevels = { 30, 50, 70, 90, 100 };
        public static readonly double[] Share = { 1.0, 0.65, 0.30 };
        public const int MaxFeedItems = 8;
        public const int MaxYardType = 5;
        public const int MaxPets = 50;

        public const byte UpgradeYard = 1, Feed = 2, Fuse = 3, Reskin = 4;
        public const byte AddInvSlot = 5;
        public const byte SetStyle = 6;

        public const int MaxInvSlots = 8;

        public static int InvSlotCost(int have) { return have < 0 || have >= MaxInvSlots ? -1 : 100 + 50 * have; }
        public const byte PayGold = 0, PayFame = 1;

        private static readonly int[] feedFame = { 15, 50, 175, 625, 1750 }, feedGold = { 5, 12, 30, 60, 150 };
        private static readonly int[] fuseFame = { 525, 1750, 7000, 26250 }, fuseGold = { 100, 240, 600, 1800 };
        private static readonly int[] yardFame = { 0, 0, 525, 3500, 43750, 87500 }, yardGold = { 0, 0, 150, 400, 1200, 2000 };

        public static int Unlocked(int rarity) { return rarity >= Legendary ? 3 : rarity >= Uncommon ? 2 : 1; }

        public static int FeedCost(int rarity, bool fame)
        {
            rarity = Math.Max(0, Math.Min(Divine, rarity));
            return fame ? feedFame[rarity] : feedGold[rarity];
        }

        public static int FuseCost(int rarity, bool fame)
        {
            if (rarity < 0 || rarity >= Divine) return -1;
            return fame ? fuseFame[rarity] : fuseGold[rarity];
        }

        public static int YardUpgradeCost(int toType, bool fame)
        {
            if (toType < 2 || toType > MaxYardType) return -1;
            return fame ? yardFame[toType] : yardGold[toType];
        }

        public static int ReskinCost(bool sameFamily, bool fame)
        {
            return sameFamily ? (fame ? 200 : 20) : (fame ? 1000 : 100);
        }

        public static bool CanHatch(int yardType, int eggRarity) { return eggRarity <= yardType; }
        public static bool CanFeed(int yardType, int petRarity) { return petRarity < yardType; }
        public static bool CanFuse(int yardType, int petRarity) { return petRarity < Divine && petRarity + 2 <= yardType; }

        public static int PointsAt(int level)
        {
            level = Math.Max(0, level);
            return (int)Math.Ceiling(250.0 * (Math.Pow(1.08, level - 1) - 1) - 1e-6);
        }

        public static int LevelFor(int points, int cap)
        {
            int level = points < 0 ? 0 : 1;
            while (level < cap && points >= PointsAt(level + 1)) level++;
            return level;
        }

        public static bool Maxed(int rarity, int maxLevel, int[] levels)
        {
            for (int i = 0; i < Unlocked(rarity); i++)
                if (levels[i] < maxLevel) return false;
            return true;
        }

        public static void ApplyFeed(int rarity, int maxLevel, int[] levels, int[] points, int feedPower)
        {
            for (int i = 0; i < Unlocked(rarity); i++)
            {
                points[i] += (int)(feedPower * Share[i]);
                levels[i] = Math.Max(levels[i], LevelFor(points[i], maxLevel));
            }
        }

        public static void FeedPreview(int rarity, int maxLevel, int[] levels, int[] points, int[] feedPowers, int[] newLevels, int[] newPoints)
        {
            Array.Copy(levels, newLevels, 3);
            Array.Copy(points, newPoints, 3);
            foreach (int fp in feedPowers)
            {
                if (Maxed(rarity, maxLevel, newLevels)) break;
                ApplyFeed(rarity, maxLevel, newLevels, newPoints, fp);
            }
        }

        public static double LevelProgress(int level, int maxLevel, int points)
        {
            if (level >= maxLevel) return 1;
            int from = PointsAt(level), to = PointsAt(level + 1);
            return Math.Max(0, Math.Min(1, (points - from) / (double)Math.Max(1, to - from)));
        }

        public static void FuseLevels(int rarity, int[] keptLevels, int[] otherLevels, int[] levels, int[] points, out int maxLevel)
        {
            int next = Math.Min(Divine, rarity + 1);
            maxLevel = Math.Min(MaxLevels[next], (keptLevels[0] + otherLevels[0]) / 2 + (rarity == Legendary ? 10 : 20));
            for (int i = 0; i < 3; i++)
            {
                levels[i] = Math.Max(1, Math.Min(maxLevel, (keptLevels[i] + otherLevels[i]) / 2));
                points[i] = PointsAt(levels[i]);
            }
        }

        public static readonly string[] FusionStrengths = { "BAD", "LOW", "GOOD", "GREAT", "FANTASTIC", "MAXED" };

        public static int FusionStrength(int rarity, int[] levelsA, int[] levelsB)
        {
            int top = MaxLevels[Math.Max(0, Math.Min(Divine, rarity))];
            double share = (Math.Min(levelsA[0], top) + Math.Min(levelsB[0], top)) / (2.0 * top);
            return share >= 1 ? 5 : share >= 0.9 ? 4 : share >= 0.75 ? 3 : share >= 0.5 ? 2 : share >= 0.25 ? 1 : 0;
        }

        public static int HatchedFirstLevel(int rarity) { return rarity <= Common ? 1 : MaxLevels[Math.Min(Divine, rarity) - 1]; }

        public static int HatchedSecondLevels(int rarity) { return rarity <= Common ? 0 : HatchedFirstLevel(rarity) / 2; }

        private static readonly double[] expIncr =
        {
            0.0041, 0.0041, 0.0041, 0.0041, 0.0041, 0.0041, 0.0041, 0.0048, 0.0056, 0.0066,
            0.0076, 0.0088, 0.0101, 0.0115, 0.0132, 0.015, 0.0169, 0.0189, 0.0211, 0.0233,
            0.0258, 0.0284, 0.0311, 0.0339, 0.0369, 0.0401, 0.0433, 0.0468, 0.0504, 0.0542,
            0.058, 0.0621, 0.0664, 0.0709, 0.0756, 0.0804, 0.0853, 0.0905, 0.0958, 0.1014,
            0.1072, 0.1132, 0.1194, 0.1258, 0.1324, 0.1392, 0.1462, 0.1536, 0.1611, 0.1688,
            0.1768, 0.1852, 0.1936, 0.2024, 0.2114, 0.2208, 0.2302, 0.2402, 0.2502, 0.2608,
            0.2715, 0.2825, 0.2938, 0.3055, 0.3176, 0.3298, 0.3425, 0.3556, 0.3688, 0.3826,
            0.3966, 0.411, 0.4258, 0.441, 0.4566, 0.4726, 0.489, 0.5059, 0.5231, 0.5408,
            0.5588, 0.5774, 0.5964, 0.616, 0.636, 0.6564, 0.6774, 0.6988, 0.7208, 0.7434,
            0.7664, 0.79, 0.8142, 0.8389, 0.8642, 0.8902, 0.9167, 0.9438, 0.9716, 1
        };

        private const double DimShift = 1.12;

        public static double CurveShare(string curve, int level)
        {
            level = Math.Max(1, Math.Min(100, level));
            switch (curve)
            {
                case "exp_incr": return expIncr[level - 1];
                case "dim_returns": return Math.Log((level + DimShift) / (1 + DimShift)) / Math.Log((100 + DimShift) / (1 + DimShift));
                case "exp_decr": return Math.Log(level) / Math.Log(100);
                default: return (level - 1) / 99.0;
            }
        }

        public static int Amount(double value) { return (int)Math.Floor(value + 1e-6); }

        public const int ExaltTickMs = 200;

        public static int PeriodMs(double seconds)
        {
            return ExaltTickMs * Math.Max(1, (int)Math.Ceiling(seconds * 1000 / ExaltTickMs - 1e-6));
        }

        public static double Curve(string curve, double min, double max, int level)
        {
            return min + (max - min) * CurveShare(curve, level);
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
