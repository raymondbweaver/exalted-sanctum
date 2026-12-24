using System;
using System.Collections.Generic;
using wServer.realm;

namespace wServer.logic
{
    public abstract class Transition : IStateChildren
    {
        private readonly string targetStateName;

        protected Transition(string targetState)
        {
            targetStateName = targetState;
        }

        public State TargetState { get; private set; }

        protected static Random Random => Behavior.Random;

        public bool Tick(Entity host, RealmTime time)
        {
            var storage = host.StateStorage;
            object state;
            bool had = storage.TryGetValue(this, out state);
            object before = state;

            bool ret = TickCore(host, time, ref state);
            if (ret)
                host.SwitchTo(Next());

            Behavior.Store(storage, this, had, before, state);
            return ret;
        }

        protected abstract bool TickCore(Entity host, RealmTime time, ref object state);

        public void OnStateEntry(Entity host, RealmTime time)
        {
            var storage = host.StateStorage;
            object state;
            bool had = storage.TryGetValue(this, out state);
            object before = state;

            OnStateEntry(host, time, ref state);

            Behavior.Store(storage, this, had, before, state);
        }

        protected internal virtual void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
        }

        protected virtual State Next() { return TargetState; }

        internal virtual void Resolve(IDictionary<string, State> states)
        {
            TargetState = states[targetStateName];
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
