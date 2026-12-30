using System;
using wServer.realm.entities;
using db;

namespace wServer.realm
{
    public partial class Entity
    {
        private void ProcessConditionEffects(RealmTime time)
        {
            if (effects == null || !tickingEffects) return;

            ConditionEffects newEffects = 0;
            tickingEffects = false;
            for (int i = 0; i < effects.Length; i++)
                if (effects[i] > 0)
                {
                    effects[i] -= time.thisTickTimes;
                    if (effects[i] > 0)
                        newEffects |= ConditionEffect.Flag(i);
                    else
                        effects[i] = 0;
                    tickingEffects = true;
                }
                else if (effects[i] != 0)
                    newEffects |= ConditionEffect.Flag(i);
            if (newEffects != ConditionEffects)
            {
                ConditionEffects = newEffects;
                UpdateCount++;
            }
        }

        public bool HasConditionEffect(ConditionEffects eff)
        {
            return (ConditionEffects & eff) != 0;
        }

        public bool ImmuneTo(ConditionEffectIndex effect)
        {
            if (desc != null && desc.ImmuneTo(effect)) return true;
            switch (effect)
            {
                case ConditionEffectIndex.Stunned: return HasConditionEffect(ConditionEffects.StunImmune);
                case ConditionEffectIndex.Stasis: return HasConditionEffect(ConditionEffects.StasisImmune);
                case ConditionEffectIndex.Paralyzed: return HasConditionEffect(ConditionEffects.ParalyzedImmune);
                case ConditionEffectIndex.Slowed: return HasConditionEffect(ConditionEffects.SlowedImmune);
                case ConditionEffectIndex.Dazed: return HasConditionEffect(ConditionEffects.DazedImmune);
                case ConditionEffectIndex.Petrified: return HasConditionEffect(ConditionEffects.PetrifiedImmune);
                case ConditionEffectIndex.Curse: return HasConditionEffect(ConditionEffects.CurseImmune);
                case ConditionEffectIndex.ArmorBroken: return HasConditionEffect(ConditionEffects.ArmorBrokenImmune);
            }
            return false;
        }

        protected virtual bool RefusesCondition(ConditionEffectIndex effect) { return false; }

        public bool ForceConditions;

        bool GodRefuses(ConditionEffectIndex e)
        {
            if (ForceConditions || !(this is Player) || !HasConditionEffect(ConditionEffects.Invincible)) return false;
            switch (e)
            {
                case ConditionEffectIndex.Quiet: case ConditionEffectIndex.Weak: case ConditionEffectIndex.Slowed: case ConditionEffectIndex.Sick:
                case ConditionEffectIndex.Dazed: case ConditionEffectIndex.Stunned: case ConditionEffectIndex.Blind: case ConditionEffectIndex.Hallucinating:
                case ConditionEffectIndex.Drunk: case ConditionEffectIndex.Confused: case ConditionEffectIndex.Paralyzed: case ConditionEffectIndex.Bleeding:
                case ConditionEffectIndex.Stasis: case ConditionEffectIndex.ArmorBroken: case ConditionEffectIndex.Hexed: case ConditionEffectIndex.Unstable:
                case ConditionEffectIndex.Darkness: case ConditionEffectIndex.Petrified: case ConditionEffectIndex.Curse: case ConditionEffectIndex.Silenced:
                case ConditionEffectIndex.Exposed: case ConditionEffectIndex.Drought:
                    return true;
            }
            return e >= ConditionEffectIndex.HPDebuff && e <= ConditionEffectIndex.DexDebuff;
        }

        public void ApplyConditionEffect(params ConditionEffect[] effs)
        {
            foreach (ConditionEffect i in effs)
            {
                if (i.DurationMS != 0 && (ImmuneTo(i.Effect) || RefusesCondition(i.Effect) || GodRefuses(i.Effect)))
                    continue;
                if (effects != null) effects[(int) i.Effect] = i.DurationMS;
                if (i.DurationMS != 0)
                {
                    ConditionEffects |= ConditionEffect.Flag(i.Effect);
                    if (behaviourHost != this) ConditionLanded(i.Effect);
                }
                else ConditionEffects &= ~ConditionEffect.Flag(i.Effect);
            }
            tickingEffects = true;
            UpdateCount++;
        }

        [System.ThreadStatic] private static Entity behaviourHost;
        protected bool OwnBehaviourTicking => behaviourHost == this;

        protected virtual void ConditionLanded(ConditionEffectIndex effect) { }

        internal virtual int StasisMsLeft { get { return effects == null ? 0 : Math.Max(0, effects[(int)ConditionEffectIndex.Stasis]); } }

        protected void HoldConditionEffect(ConditionEffectIndex effect, bool on)
        {
            if (effects == null) return;
            effects[(int)effect] = on ? -1 : 0;
            var flag = ConditionEffect.Flag(effect);
            var next = on ? ConditionEffects | flag : ConditionEffects & ~flag;
            if (next == ConditionEffects) return;
            ConditionEffects = next;
            UpdateCount++;
        }

        public void ForceConditionEffect(ConditionEffectIndex effect, bool on)
        {
            HoldConditionEffect(effect, on);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
