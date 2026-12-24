using System;
using db;

namespace wServer.realm.entities
{
    public partial class Player
    {
        public int Blizzard { get; private set; }
        private double blizzard;
        private const double BlizzardRisePerTick = 1.4;
        private const int BlizzardHpPerTick = 14;

        private void StepBlizzard(worlds.IceCitadel citadel)
        {
            int before = Blizzard;
            double warm = citadel.WarmthPerTick(X, Y);
            if (citadel.BlizzardOver) blizzard = 0;
            else if (warm > 0) blizzard = Math.Max(0, blizzard - warm);
            else if (blizzard < 100) blizzard = Math.Min(100, blizzard + BlizzardRisePerTick);
            else if (!HasConditionEffect(db.ConditionEffects.Invincible))
            {
                HP -= BlizzardHpPerTick;
                UpdateCount++;
                if (HP <= 0)
                {
                    Death("Blizzard");
                    return;
                }
            }
            Blizzard = (int)Math.Floor(blizzard);
            if (Blizzard != before) UpdateCount++;
        }

        internal void SetBlizzard(int value)
        {
            blizzard = Math.Max(0, Math.Min(100, value));
            Blizzard = (int)blizzard;
            UpdateCount++;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
