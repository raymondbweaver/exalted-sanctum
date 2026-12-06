using System.Collections.Generic;
using System.Linq;
using wServer.realm;

namespace wServer.logic.transitions
{
    internal class RandomTransition : Transition
    {

        private readonly int time;
        private readonly string[] names;
        private State[] targets;

        public RandomTransition(int time, params string[] targetStates)
            : base(targetStates[0])
        {
            this.time = time;
            names = targetStates;
        }

        internal override void Resolve(IDictionary<string, State> states)
        {
            base.Resolve(states);
            targets = names.Select(n => states[n]).ToArray();
        }

        protected override State Next() { return targets[Random.Next(targets.Length)]; }

        protected internal override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = null;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = state == null ? System.Math.Max(this.time, LogicTicker.ExaltTickMs) : (int)state - time.thisTickTimes;
            if (cool <= host.Manager.Logic.MsPT)
            {
                state = null;
                return true;
            }
            state = cool;
            return false;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
