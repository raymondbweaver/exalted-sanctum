using System.Collections.Generic;
using System.Linq;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.transitions
{
    internal class PickUnusedTransition : Transition
    {

        private readonly int time;
        private readonly string key;
        private readonly string[] names;
        private State[] targets;
        [System.ThreadStatic] private static State next;

        public PickUnusedTransition(int time, string group, params string[] targetStates)
            : base(targetStates[0])
        {
            this.time = time;
            key = "PickUnused:" + group;
            names = targetStates;
        }

        internal override void Resolve(IDictionary<string, State> states)
        {
            base.Resolve(states);
            targets = names.Select(n => states[n]).ToArray();
        }

        protected override State Next() { var s = next ?? targets[0]; next = null; return s; }

        protected internal override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = null;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = state == null ? System.Math.Max(this.time, LogicTicker.ExaltTickMs) : (int)state - time.thisTickTimes;
            if (cool > host.Manager.Logic.MsPT)
            {
                state = cool;
                return false;
            }
            state = null;
            object o;
            var used = host.StateStorage.TryGetValue(key, out o) ? (HashSet<string>)o : new HashSet<string>();
            var left = names.Where(n => !used.Contains(n)).ToArray();
            if (left.Length == 0) left = names;
            string pick = left[Random.Next(left.Length)];
            used.Add(pick);
            host.StateStorage[key] = used;
            next = targets[System.Array.IndexOf(names, pick)];
            return true;
        }
    }

    internal class HpLessOnceTransition : Transition
    {

        private readonly double threshold;
        private readonly string key;

        public HpLessOnceTransition(double threshold, string targetState)
            : base(targetState)
        {
            this.threshold = threshold;
            key = "HpLessOnce:" + targetState;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            var enemy = host as Enemy;
            if (host.StateStorage.ContainsKey(key) || enemy == null || enemy.MaxHP <= 0 || (double)enemy.HP / enemy.MaxHP >= threshold) return false;
            host.StateStorage[key] = true;
            return true;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
