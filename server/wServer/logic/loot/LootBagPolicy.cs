using System;
using System.Collections.Generic;

namespace wServer.logic.loot
{
    public static class LootBagPolicy
    {
        private static readonly ushort[] Objects = { 0x0500, 0x0506, 0x0507, 0x0508, 0x0509, 0x050B, 0x050C, 0x050E, 0x050F, 0x06AC };

        private static readonly ushort[] BoostObjects = { 0x06AD, 0x06AE, 0x06BA, 0x06BB, 0x06BD, 0x06BE, 0x0510, 0x06BC, 0x06BF, 0x06C0 };

        public static bool IsPublicBag(ushort objectType)
        {
            return objectType == Objects[0] || objectType == Objects[1] || objectType == BoostObjects[0] || objectType == BoostObjects[1];
        }

        private static readonly int[] Ranks = { 0, 1, 2, 3, 4, 5, 9, 6, 7, 8 };

        public static bool IsPrivate(int bagType, bool soulbound)
        {
            return soulbound || Rank(bagType) >= Rank(2);
        }

        public static bool DropIsPrivate(bool soulbound, int tier, bool weaponOrArmor, bool abilityOrRing, int bagType)
        {
            if (soulbound) return true;
            if (weaponOrArmor && tier >= 0) return tier >= 12;
            if (abilityOrRing && tier >= 0) return tier >= 6;
            return Rank(bagType) >= Rank(2);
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

        public static ushort ObjectFor(int bagType, bool boost = false)
        {
            var objects = boost ? BoostObjects : Objects;
            return bagType >= 0 && bagType < objects.Length ? objects[bagType] : objects[0];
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
// Last modified by raymond at 3:31 PM EST December 19th, 2026
