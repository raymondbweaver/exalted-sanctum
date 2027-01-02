using System;
using System.Collections.Generic;
using System.Linq;
using db;
using wServer.realm.entities;

namespace wServer.realm.entities
{
    public partial class Enemy
    {
        private const float DefaultBleed = 20f;

        private sealed class BleedStack { public Player By; public float PerSecond; public long End; }

        private readonly List<BleedStack> bleeds = new List<BleedStack>();
        private readonly Dictionary<Player, float> bled = new Dictionary<Player, float>();
        private float bleedLoose;

        private void Land(ConditionEffect[] effs, Player from)
        {
            ApplyConditionEffect(effs);
            foreach (var eff in effs)
            {
                if (eff.Effect != ConditionEffectIndex.Bleeding || eff.DurationMS <= 0) continue;
                long now = Environment.TickCount64;
                int last = eff.DurationMS;
                lock (bleeds)
                {
                    bleeds.Add(new BleedStack { By = from, PerSecond = eff.Amount > 0 ? eff.Amount : DefaultBleed, End = now + eff.DurationMS });
                    foreach (var b in bleeds) last = Math.Max(last, (int)(b.End - now));
                }
                if (last > eff.DurationMS) ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Bleeding, DurationMS = last });
            }
        }

        public static float BleedRate(float perSecond, float bleedMax, int maxHp)
        {
            return bleedMax > 0 ? Math.Min(perSecond, maxHp * bleedMax / 100f) : perSecond;
        }

        private void Bleed(RealmTime time)
        {
            float seconds = time.thisTickTimes / 1000f;
            bool safe = nonDamage || Hidden || immune || HasConditionEffect(ConditionEffects.Invulnerable) ||
                HasConditionEffect(ConditionEffects.Invincible) || HasConditionEffect(ConditionEffects.Stasis);
            int lost = 0;
            lock (bleeds)
            {
                if (bleeds.Count > 0)
                {
                    long now = Environment.TickCount64;
                    bleeds.RemoveAll(b => now - b.End >= 0);
                }
                if (safe || (bleeds.Count == 0 && !HasConditionEffect(ConditionEffects.Bleeding))) return;
                float sum = bleeds.Count > 0 ? bleeds.Sum(b => b.PerSecond) : DefaultBleed;
                float share = BleedRate(sum, ObjectDesc.BleedMax, MaxHP) / sum * seconds;
                if (bleeds.Count == 0) bleedLoose += sum * share;
                foreach (var b in bleeds)
                {
                    if (b.By == null) { bleedLoose += b.PerSecond * share; continue; }
                    float part;
                    bled.TryGetValue(b.By, out part);
                    bled[b.By] = part + b.PerSecond * share;
                }
            }
            lost += (int)bleedLoose;
            bleedLoose -= (int)bleedLoose;
            foreach (var by in bled.Keys.ToArray())
            {
                int whole = (int)bled[by];
                if (whole == 0) continue;
                bled[by] -= whole;
                lost += whole;
                if (by.IsValid()) counter.BledBy(by, whole);
                if (dpsBy == by && Environment.TickCount64 - dpsEnds < 0) dpsTaken += whole;
            }
            if (lost == 0) return;
            if (!dummy) HP -= KeepPositive(lost);
            UpdateCount++;
            if (HP <= 0 && Owner != null) Death(time);
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
