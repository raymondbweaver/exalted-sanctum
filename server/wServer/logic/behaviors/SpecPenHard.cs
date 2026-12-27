using wServer.logic.transitions;
using wServer.realm;

namespace wServer.logic.behaviors
{
    internal static class SpecPenHard
    {
        private const string Key = "SpecPenHard";

        internal const double HpTimes = 1.35;

        internal static void Mark(Entity boss)
        {
            if (boss != null) boss.StateStorage[Key] = true;
        }

        internal static bool Is(Entity boss)
        {
            return boss != null && boss.StateStorage.ContainsKey(Key);
        }
    }

    internal class HardHpLessTransition : HpLessTransition
    {
        public HardHpLessTransition(double threshold, string targetState) : base(threshold, targetState) { }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            return SpecPenHard.Is(host) && base.TickCore(host, time, ref state);
        }
    }

    internal class HardTimedTransition : TimedTransition
    {
        public HardTimedTransition(int time, string targetState) : base(time, targetState) { }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            return SpecPenHard.Is(host) && base.TickCore(host, time, ref state);
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
