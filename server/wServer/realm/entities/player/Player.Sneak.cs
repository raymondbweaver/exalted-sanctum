using System;
using wServer.networking.svrPackets;
using db;

namespace wServer.realm.entities
{
    partial class Player
    {
        private int sneakFrom;
        private int sneakCancelMS = int.MaxValue;
        private ConditionEffectIndex? sneakCondition;
        private ConditionEffects lastConditions;
        private ConditionEffectIndex? procEnded;

        private float lethalFlat, lethalPerc;
        private int lethalUntil = Environment.TickCount;

        private void ActivateSneak(ActivateEffect eff)
        {
            if (eff.ConditionEffect == null || eff.DurationMS <= 0) return;
            sneakCondition = eff.ConditionEffect;
            sneakFrom = Environment.TickCount;
            sneakCancelMS = eff.CancelTimeMS;
            ApplyConditionEffect(new ConditionEffect { Effect = eff.ConditionEffect.Value, DurationMS = eff.DurationMS });
        }

        private void ShotEndsSneak()
        {
            if (sneakCondition == null) return;
            if (!HasConditionEffect(ConditionEffect.Flag(sneakCondition.Value))) { sneakCondition = null; return; }
            if (Environment.TickCount - sneakFrom < sneakCancelMS) return;
            ApplyConditionEffect(new ConditionEffect { Effect = sneakCondition.Value, DurationMS = 0 });
            sneakCondition = null;
        }

        private void ConditionEndProcs(RealmTime time)
        {
            ConditionEffects ended = lastConditions & ~ConditionEffects;
            lastConditions = ConditionEffects;
            if (ended == 0) return;
            for (int index = 1; index < 64; index++)
            {
                if ((ended & ConditionEffect.Flag(index)) == 0) continue;
                procEnded = (ConditionEffectIndex)index;
                try { RunProcs(time, "OnConditionEndActivate", new Position { X = X, Y = Y }, 0f, null); }
                finally { procEnded = null; }
            }
        }

        private void RunSneakProc(RealmTime time, Item item, ProcEffect eff)
        {
            if (eff.Name == "Sneak")
            {
                ActivateSneak(eff.Activate);
                return;
            }
            float over = eff.ScalingStat >= 0 ? Math.Max(0, ProcStatValue(eff.ScalingStat) - eff.ScalingMin) : 0;
            lethalFlat = eff.IgnoreFlat + eff.ScalingFlat * over;
            lethalPerc = eff.IgnorePerc + eff.ScalingPerc * over;
            lethalUntil = Environment.TickCount + eff.DurationMS;
            ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.LethalStrike, DurationMS = eff.DurationMS });
            BroadcastSync(new ShowEffectPacket
            {
                EffectType = EffectType.Potion,
                TargetId = Id,
                Color = new ARGB(0xffff0000)
            }, p => this.Dist(p) < 25);
        }

        internal void LethalStrike(Projectile prj, out float flat, out float perc)
        {
            flat = perc = 0f;
            if (Environment.TickCount - lethalUntil >= 0 || prj == null || Inventory[0] == null || prj.Container != Inventory[0].ObjectType)
                return;
            flat = lethalFlat;
            perc = lethalPerc;
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
