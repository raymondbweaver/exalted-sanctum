using System;
using db;

namespace wServer.realm.entities
{
    partial class Player
    {
        private int CanTPCooldownTime;
        private const float HealingPerSecond = 20f, BleedingPerSecond = 20f;
        private float bleeding;
        private int healCount;
        private float healing;
        private int newbieTime;

        public bool Paused
        {
            get { return paused; }
            set { if (paused != value) { paused = value; UpdateCount++; } }
        }
        private bool paused;

        public bool IsVisibleToEnemy()
        {
            if (Paused)
                return false;
            if (HasConditionEffect(ConditionEffects.Invisible))
                return false;
            if (newbieTime > 0)
                return false;
            return true;
        }

        private void HandleEffects(RealmTime time)
        {
            if (HasConditionEffect(ConditionEffects.Healing) && CanBeHealed)
            {
                if (healing > 1)
                {
                    int healed = Math.Min(Stats[0] + Boost[0], HP + (int) healing) - HP;
                    if (healed > 0) Healed(healed);
                    HP = Math.Min(Stats[0] + Boost[0], HP + (int) healing);
                    healing -= (int) healing;
                    UpdateCount++;
                    healCount++;
                }
                healing += HealingPerSecond * DungeonRegen(true) * (time.thisTickTimes / 1000f);
            }
            if (HasConditionEffect(ConditionEffects.Bleeding) &&
                HP > 1)
            {
                if (bleeding > 1)
                {
                    HP = Math.Max(1, HP - (int) bleeding);
                    bleeding -= (int) bleeding;
                    UpdateCount++;
                }
                bleeding += BleedingPerSecond * (time.thisTickTimes / 1000f);
            }

            if (newbieTime > 0)
            {
                newbieTime -= time.thisTickTimes;
                if (newbieTime < 0)
                    newbieTime = 0;
            }
            if (CanTPCooldownTime > 0)
            {
                CanTPCooldownTime -= time.thisTickTimes;
                if (CanTPCooldownTime < 0)
                    CanTPCooldownTime = 0;
            }
        }

        internal bool CanBeHealed { get { return !HasConditionEffect(ConditionEffects.Sick); } }

        internal bool CanGainMp { get { return !HasConditionEffect(ConditionEffects.Quiet); } }

        private bool CanHpRegen()
        {
            if (HasConditionEffect(ConditionEffects.Sick))
                return false;
            return true;
        }

        private bool CanMpRegen()
        {
            if (HasConditionEffect(ConditionEffects.Quiet))
                return false;
            return !ShurikenStopsRegen;
        }

        internal void SetNewbiePeriod()
        {
            newbieTime = 3000;
        }

        internal void ArrivalGrace(int ms)
        {
            newbieTime = ms;
            bool was = ForceConditions;
            ForceConditions = true;
            ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Stunned, DurationMS = ms },
                new ConditionEffect { Effect = ConditionEffectIndex.Silenced, DurationMS = ms });
            ForceConditions = was;
            if (!HasConditionEffect(ConditionEffects.Invincible))
                ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Invincible, DurationMS = ms });
        }

        internal static int EntryGraceMs(World w)
        {
            if (w is worlds.Nexus || w is worlds.NexusLimbo || w is worlds.Vault || w is worlds.PetYard || w is worlds.GuildHall ||
                w is worlds.DailyQuestRoom || w is worlds.Market)
                return 0;
            return w is worlds.GameWorld ? 3000 : 2000;
        }

        protected override void ConditionLanded(ConditionEffectIndex effect)
        {
            if (effect == ConditionEffectIndex.Quiet && HasConditionEffect(ConditionEffects.Invisible))
                ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Invisible, DurationMS = 0 });
        }

        internal void SetTPDisabledPeriod()
        {
            CanTPCooldownTime = 10*1000;
        }

        public int TPCooldownLeft { get { return CanTPCooldownTime; } }

        public bool TPCooledDown()
        {
            if (CanTPCooldownTime > 0)
                return false;
            return true;
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
