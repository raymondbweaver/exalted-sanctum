using wServer.realm;

namespace wServer.logic.behaviors
{
    internal class Sequence : Behavior
    {

        private readonly CycleBehavior[] children;

        public Sequence(params CycleBehavior[] children)
        {
            this.children = children;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            foreach (CycleBehavior i in children)
                i.OnStateEntry(host, time);
        }

        private class SequenceState { public int Index, Dwell; public bool Finished; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as SequenceState ?? new SequenceState();

            children[s.Index].Tick(host, time);
            bool finished = children[s.Index].Status == CycleStatus.Completed ||
                            children[s.Index].Status == CycleStatus.NotStarted;
            if (BehaviorMath.SequenceAdvances(ref s.Dwell, ref s.Finished, time.thisTickTimes, finished, LogicTicker.ExaltTickMs))
            {
                s.Index++;
                if (s.Index == children.Length) s.Index = 0;
            }

            state = s;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
