using System;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    internal static class CharacterStatColors
    {
        private static readonly StatsType[] Types = { StatsType.MaximumHP, StatsType.MaximumMP, StatsType.Attack, StatsType.Defense, StatsType.Speed, StatsType.Dexterity, StatsType.Vitality, StatsType.Wisdom };
        private static readonly StatsType[] Bonuses = { StatsType.HPBoost, StatsType.MPBoost, StatsType.AttackBonus, StatsType.DefenseBonus, StatsType.SpeedBonus, StatsType.DexterityBonus, StatsType.VitalityBonus, StatsType.WisdomBonus };
        internal static readonly Color Gold = new Color32(0xF8, 0xEA, 0x07, 255), Bonus = new Color32(0x00, 0xFF, 0x00, 255), Penalty = new Color32(0xFF, 0x00, 0x00, 255);
        internal static bool Maxed(ObjectInfo info, int index, int baseValue)
        {
            return info != null && info.MaxStats != null && index >= 0 && index < info.MaxStats.Length && info.MaxStats[index] > 0 && baseValue >= info.MaxStats[index];
        }
        internal static Color ForBase(ObjectInfo info, int index, int baseValue) { return Maxed(info, index, baseValue) ? Gold : Color.white; }
        internal static bool Maxed(WorldObject character, StatsType stat)
        {
            int index = Array.IndexOf(Types, stat), value, bonus;
            if (character == null || index < 0 || !character.Stats.TryGetValue(stat, out value)) return false;
            character.Stats.TryGetValue(Bonuses[index], out bonus);
            return Maxed(character.Info, index, value - bonus);
        }
        internal static Color For(WorldObject character, StatsType stat)
        {
            if (Maxed(character, stat)) return Gold;
            int index = Array.IndexOf(Types, stat), bonus = 0;
            if (character != null && index >= 0) character.Stats.TryGetValue(Bonuses[index], out bonus);
            return bonus > 0 ? Bonus : bonus < 0 ? Penalty : Color.white;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
