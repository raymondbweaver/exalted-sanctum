using System;

namespace ExaltedSanctum.Protocol
{
    public static class AccountLevels
    {
        public const int PetYard = 5, Enchanter = 17, Forge = 23, Crucible = 27;
        public const int Default = 30, Max = 99;

        public static string LockedText(string feature, int level)
        {
            return feature + " unlock at Account Level " + level;
        }

        public static string EnchanterLocked { get { return LockedText("Enchantments", Enchanter); } }
        public static string ForgeLocked { get { return "Blacksmith unlocks at Account Level " + Forge; } }
        public static string PetYardLocked { get { return "Pet Yard unlocks at Account Level " + PetYard; } }
        public static string CrucibleLocked { get { return "Crucible unlocks at Account Level " + Crucible; } }

        public static bool Unlocked(int accountLevel, int needed) { return accountLevel >= needed; }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
