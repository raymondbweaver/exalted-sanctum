using System;
using System.Collections.Generic;

namespace wServer.logic.loot
{
    public static class LootBagPolicy
    {
        private static readonly ushort[] Objects = { 0x0500, 0x0506, 0x0507, 0x0508, 0x0509, 0x050B, 0x050C, 0x050E, 0x050F, 0x06AC };

        private static readonly int[] Ranks = { 0, 1, 2, 3, 4, 5, 9, 6, 7, 8 };

        public static bool IsPrivate(int bagType, bool soulbound)
        {
            return soulbound || Rank(bagType) >= Rank(2);
        }

        public static bool DropIsPrivate(bool soulbound, int tier, bool weaponOrArmor, bool abilityOrRing)
        {
            return soulbound || (weaponOrArmor && tier >= 12) || (abilityOrRing && tier >= 6);
        }

        public static List<List<T>> Split<T>(IList<T> items)
        {
            var bags = new List<List<T>>();
            for (int i = 0; i < items.Count; i += 8)
                bags.Add(new List<T>(System.Linq.Enumerable.Take(System.Linq.Enumerable.Skip(items, i), 8)));
            return bags;
        }

        public static int Rank(int bagType)
        {
            return bagType >= 0 && bagType < Ranks.Length ? Ranks[bagType] : 0;
        }

        public static ushort ObjectFor(int bagType)
        {
            return bagType >= 0 && bagType < Objects.Length ? Objects[bagType] : Objects[0];
        }

        public static int Choose(int[] bagTypes, bool anySoulbound)
        {
            int best = 0;
            foreach (var t in bagTypes)
                if (Rank(t) > Rank(best)) best = t;
            if (anySoulbound && Rank(best) < Rank(2)) best = 2;
            return best;
        }

        public static int LifetimeMs(int bagType)
        {
            return bagType == 6 || bagType == 8 || bagType == 9 ? 2 * 60 * 1000 : 60 * 1000;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
