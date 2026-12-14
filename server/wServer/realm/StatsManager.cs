using System;
using ExaltedSanctum.Protocol;
using wServer.realm.entities;
using db;

namespace wServer.realm
{
    public class StatsManager
    {
        public SQLRandom Random { get; }
        private readonly Player player;

        public StatsManager(Player player, uint seed)
        {
            this.player = player;
            Random = new SQLRandom(seed);
        }

        public int GetStats(int id)
        {
            return player.Stats[id] + player.Boost[id];
        }

        public float GetAttackDamage(int min, int max, int percent = 0)
        {
            return Random.NextUInt2((uint)min, (uint)max) * DamageModifier() * (float)(1 + (percent * 0.01));
        }

        public float DamageModifier()
        {
            return ShotRoll.AttackMult(GetStats(2), player.HasConditionEffect(ConditionEffects.Weak), player.HasConditionEffect(ConditionEffects.Damaging),
                player.Paused || player.HasConditionEffect(ConditionEffects.Stasis)) * player.RitualDamage;
        }

        public int GetShotDamage(int roll)
        {
            return ShotRoll.ShotDamage(roll, DamageModifier() * player.ExaltationDamage * player.EnchantDamage, 0);
        }

        public const float MinAttackMult = ShotRoll.MinAttackMult, MaxAttackMult = ShotRoll.MaxAttackMult;
        public const float MinAttackFreq = 1.5f, MaxAttackFreq = 8f;
        public const float MinMoveSpeed = 4f, MaxMoveSpeed = 9.6f;

        public static float DamageAfterDefense(Entity host, int dmg, float def, float lethalFlat = 0f, float lethalPerc = 0f)
        {
            return ShotRoll.AfterDefense(dmg, (int)def, host.HasConditionEffect(ConditionEffects.ArmorBroken), host.HasConditionEffect(ConditionEffects.Armored),
                host.HasConditionEffect(ConditionEffects.Exposed), host.HasConditionEffect(ConditionEffects.Petrified), host.HasConditionEffect(ConditionEffects.Curse),
                lethalFlat, lethalPerc);
        }

        public static bool Pierces(Entity target, bool noDef)
        {
            return noDef || target.HasConditionEffect(ConditionEffects.ArmorBroken);
        }

        public static float GetEnemyDamage(Entity host, int dmg, int def, float lethalFlat = 0f, float lethalPerc = 0f)
        {
            if (host.HasConditionEffect(ConditionEffects.Invulnerable))
                return 0;
            return DamageAfterDefense(host, dmg, def, lethalFlat, lethalPerc);
        }

        public float GetPlayerDamage(int dmg, bool trueDamage)
        {
            if (player.HasConditionEffect(ConditionEffects.Invulnerable) || player.HasConditionEffect(ConditionEffects.Invincible))
                return 0;
            if (trueDamage)
                return dmg * player.DamageTakenMult;
            float taken = DamageAfterDefense(player, dmg, GetStats(3));
            return taken * player.DamageTakenMult * player.EnchantDamageTaken;
        }

        public static float GetSpeed(Entity entity, float stat)
        {
            if (entity.HasConditionEffect(ConditionEffects.Paralyzed) || entity.HasConditionEffect(ConditionEffects.Petrified))
                return 0;
            if (entity.HasConditionEffect(ConditionEffects.Slowed))
                return MinMoveSpeed;
            var speed = MinMoveSpeed + (MaxMoveSpeed - MinMoveSpeed) * (stat / 75f);
            if (entity.HasConditionEffect(ConditionEffects.Speedy))
                speed *= 1.5f;
            return speed;
        }

        public float GetSpeed()
        {
            return GetSpeed(player, GetStats(4));
        }

        public const float HpRegenBase = 1f, HpRegenPerVit = 0.24f, MpRegenBase = 0.5f, MpRegenPerWis = 0.12f;

        public static float HpRegen(int vit, bool inCombat)
        {
            return HpRegenBase + HpRegenPerVit * vit * (inCombat ? 0.5f : 1f);
        }

        public static float MpRegen(int wis, bool inCombat)
        {
            return MpRegenBase + MpRegenPerWis * wis * (inCombat ? 0.5f : 1f);
        }

        public float GetHPRegen()
        {
            if (player.HasConditionEffect(ConditionEffects.Sick))
                return 0;
            bool inCombat = player.HasConditionEffect(ConditionEffects.InCombat);
            return HpRegen(GetStats(5), inCombat) + player.EnchantHpRegen(inCombat);
        }

        public float GetMPRegen()
        {
            if (player.HasConditionEffect(ConditionEffects.Quiet))
                return 0;
            bool inCombat = player.HasConditionEffect(ConditionEffects.InCombat);
            return MpRegen(GetStats(6), inCombat) + (player.HasConditionEffect(ConditionEffects.Energized) ? 10f : 0f) + player.EnchantMpRegen(inCombat);
        }

        public float GetDex()
        {
            if (player.HasConditionEffect(ConditionEffects.Stunned) || player.HasConditionEffect(ConditionEffects.Petrified))
                return 0;
            if (player.HasConditionEffect(ConditionEffects.Dazed))
                return MinAttackFreq;
            var freq = MinAttackFreq + (MaxAttackFreq - MinAttackFreq) * (GetStats(7) / 75f);
            if (player.HasConditionEffect(ConditionEffects.Berserk))
                freq *= 1.25f;
            return freq;
        }

        public static int StatsNameToIndex(string name)
        {
            switch (name)
            {
                case "MaxHitPoints":
                    return 0;
                case "MaxMagicPoints":
                    return 1;
                case "Attack":
                    return 2;
                case "Defense":
                    return 3;
                case "Speed":
                    return 4;
                case "HpRegen":
                    return 5;
                case "MpRegen":
                    return 6;
                case "Dexterity":
                    return 7;
            }
            return -1;
        }

        public static string StatsIndexToName(int index)
        {
            switch (index)
            {
                case 0:
                    return "MaxHitPoints";
                case 1:
                    return "MaxMagicPoints";
                case 2:
                    return "Attack";
                case 3:
                    return "Defense";
                case 4:
                    return "Speed";
                case 5:
                    return "HpRegen";
                case 6:
                    return "MpRegen";
                case 7:
                    return "Dexterity";
            }
            return null;
        }

        public class SQLRandom
        {
            public SQLRandom(uint seed = 1)
            {
                Seed = seed;
            }

            public uint Seed { get; private set; }

            public static uint NextUInt()
            {
                return (uint)Math.Round(new Random().NextDouble() * (uint.MaxValue - 1) + 1);
            }

            private uint Reseed()
            {
                var a = 16807 * (Seed & 65535);
                var b = 16807 * (Seed >> 16);
                a = a + ((b & 32767) << 16);
                a = a + (b >> 15);
                if (a > 2147483647)
                    a = a - 2147483647;
                return Seed = a;
            }

            public static uint ReseedStatic(uint Seed)
            {
                var a = 16807 * (Seed & 65535);
                var b = 16807 * (Seed >> 16);
                a = a + ((b & 32767) << 16);
                a = a + (b >> 15);
                if (a > 2147483647)
                    a = a - 2147483647;
                return a;
            }

            public float NextSingle()
            {
                return Reseed() / 2147483647f;
            }

            public static float NextSingleStatic()
            {
                return ReseedStatic(NextUInt()) / 2147483647f;
            }

            public float NextSingle2(float @base = 0.0f, float range = 1.0f)
            {
                return @base + (float)Math.Sqrt(-2 * (float)Math.Log(Reseed() / 2147483647f)) * (float)Math.Cos(2 * (Reseed() / 2147483647f) * Math.PI) * range;
            }

            public static float NextSingle2Static(float @base = 0.0f, float range = 1.0f)
            {
                return @base + (float)Math.Sqrt(-2 * (float)Math.Log(ReseedStatic(NextUInt()) / 2147483647f)) * (float)Math.Cos(2 * (ReseedStatic(NextUInt()) / 2147483647f) * Math.PI) * range;
            }

            public uint NextUInt2(uint min, uint max)
            {
                if (min == max) return min;
                return min + Reseed() % (max - min);
            }

            public static uint NextUInt2Static(uint Seed, uint min, uint max)
            {
                if (min == max) return min;
                return min + ReseedStatic(Seed) % (max - min);
            }

            public float NextSingle3(float min, float max)
            {
                return min + (max - min) * NextSingle();
            }

            public static float NextSingle3Static(float min, float max)
            {
                return min + (max - min) * NextSingleStatic();
            }
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
