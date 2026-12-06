using System;
using System.Collections.Generic;
using wServer.realm;

namespace wServer.logic
{
    public abstract class Transition : IStateChildren
    {
        [ThreadStatic] private static Random rand;
        private readonly string targetStateName;

        public Transition(string targetState)
        {
            targetStateName = targetState;
        }

        public State TargetState { get; private set; }

        protected static Random Random
        {
            get
            {
                if (rand == null) rand = new Random();
                return rand;
            }
        }

        public bool Tick(Entity host, RealmTime time)
        {
            object state;
            if (!host.StateStorage.TryGetValue(this, out state))
                state = null;

            bool ret = TickCore(host, time, ref state);
            if (ret)
                host.SwitchTo(Next());

            if (state == null)
                host.StateStorage.Remove(this);
            else
                host.StateStorage[this] = state;
            return ret;
        }

        protected abstract bool TickCore(Entity host, RealmTime time, ref object state);

        public void OnStateEntry(Entity host, RealmTime time)
        {
            object state;
            if (!host.StateStorage.TryGetValue(this, out state))
                state = null;

            OnStateEntry(host, time, ref state);

            if (state == null)
                host.StateStorage.Remove(this);
            else
                host.StateStorage[this] = state;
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
// Last modified by raymond at 12:52 AM EST December 6th, 2026
