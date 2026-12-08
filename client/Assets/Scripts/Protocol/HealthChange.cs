using System;

namespace ExaltedSanctum.Protocol
{
    public static class HealthChange
    {
        public static int UnreportedDamage(int before, int after, int oldMaximum, int newMaximum, int reportedDamage)
        {
            int baseline = newMaximum < oldMaximum ? Math.Min(before, newMaximum) : before;
            return Math.Max(0, baseline - after - reportedDamage);
        }

        public const float OtherHitSoundTiles = 15f;

        public static bool HitSoundHeard(bool mine, bool player, float dx, float dy)
        {
            return mine || !player || dx * dx + dy * dy <= OtherHitSoundTiles * OtherHitSoundTiles;
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
