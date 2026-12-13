using System;

namespace ExaltedSanctum.Protocol
{
    public static class ShotRoll
    {
        public static int Roll(uint seed, int n, int min, int max)
        {
            if (max <= min) return min;
            return min + (int)(Mix(seed ^ unchecked((uint)n * 0x9E3779B9u)) % (uint)(max - min));
        }

        private static uint Mix(uint x)
        {
            unchecked
            {
                x ^= x >> 16; x *= 0x7feb352du;
                x ^= x >> 15; x *= 0x846ca68bu;
                x ^= x >> 16;
                return x;
            }
        }

        public static float AttackMult(int attack, bool weak, bool damaging, bool paused)
        {
            if (paused) return 0;
            if (weak) return MinAttackMult;
            var mult = MinAttackMult + (MaxAttackMult - MinAttackMult) * (attack / 75f);
            if (damaging) mult *= 1.25f;
            return mult;
        }

        public const float MinAttackMult = 0.5f, MaxAttackMult = 2f;

        public static int ShotDamage(int roll, float mult, int percent)
        {
            return (int)(roll * mult * (float)(1 + (percent * 0.01)));
        }

        public const int ExposedDefense = 20;

        public static int AfterDefense(int dmg, int def, bool armorBroken, bool armored, bool exposed, bool petrified, bool curse,
            float lethalFlat = 0f, float lethalPerc = 0f)
        {
            int d = def;
            if (armorBroken)
                d = 0;
            else if (armored)
                d = (int)(d * 1.5f);
            if (exposed)
                d -= ExposedDefense;
            int taken = Math.Max(dmg * 2 / 20, dmg - d + (int)lethalFlat + (int)(d * lethalPerc));
            if (petrified)
                taken = (int)(taken * 0.9f);
            if (curse)
                taken = (int)(taken * 1.25f);
            return taken;
        }

        public static int Taken(int afterDefense, int hp, int maxHp, float currentHealthDamage, float maxHealthDamage, float takenMult)
        {
            if (afterDefense < 1) return afterDefense;
            int d = afterDefense;
            if (currentHealthDamage > 0) d += RoundToInt((float)hp * currentHealthDamage);
            if (maxHealthDamage > 0) d += RoundToInt((float)maxHp * maxHealthDamage);
            if (Math.Abs(takenMult - 1f) > 1e-6f) d = (int)(d * takenMult);
            return d;
        }

        public static int RoundToInt(float f)
        {
            return (int)Math.Round((double)f, MidpointRounding.ToEven);
        }

        public static int Leech(int dealt, float perc)
        {
            return dealt > 0 && perc > 0 ? RoundToInt(dealt * perc) : 0;
        }
    }
}
// Last modified by raymond at 5:17 PM EST December 12th, 2026
