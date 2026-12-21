using wServer.realm;
using db;

namespace wServer.logic.behaviors
{
    internal class ConditionalEffect : Behavior
    {

        private readonly ConditionEffectIndex effect;
        private readonly bool perm;
        private readonly bool ignoreImmunity;
        internal ConditionEffectIndex Effect { get { return effect; } }
        internal bool IgnoreImmunity { get { return ignoreImmunity; } }

        public ConditionalEffect(ConditionEffectIndex effect, bool perm = false, bool ignoreImmunity = false)
        {
            this.effect = effect;
            this.perm = perm;
            this.ignoreImmunity = ignoreImmunity;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            PutOn(host);
        }

        internal void PutOn(Entity host)
        {
            if (ignoreImmunity)
            {
                host.ForceConditionEffect(effect, true);
                return;
            }
            host.ApplyConditionEffect(new ConditionEffect
            {
                Effect = effect,
                DurationMS = -1
            });
        }

        protected override void OnStateExit(Entity host, RealmTime time, ref object state)
        {
            if (!perm)
            {
                if (host.KeepsIntoEntry(effect, ignoreImmunity)) return;
                if (host.HeldByStayingState(effect, ignoreImmunity)) return;
                TakeOff(host, effect, ignoreImmunity);
            }
        }

        internal static void TakeOff(Entity host, ConditionEffectIndex effect, bool ignoreImmunity)
        {
            if (ignoreImmunity)
            {
                host.ForceConditionEffect(effect, false);
                return;
            }
            host.ApplyConditionEffect(new ConditionEffect
            {
                Effect = effect,
                DurationMS = 0
            });
        }

        internal bool PutsOn(ConditionEffectIndex e, bool forced)
        {
            return e == effect && (ignoreImmunity || !forced);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }
}
// Last modified by raymond at 2:02 AM EST December 21st, 2026
