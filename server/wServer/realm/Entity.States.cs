using System;
using System.Collections.Generic;
using wServer.logic;
using wServer.realm.entities;
using db;

namespace wServer.realm
{
    public partial class Entity
    {
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, byte> switchOutsideSeen = new System.Collections.Concurrent.ConcurrentDictionary<string, byte>();

        public void SwitchToTree(State root)
        {
            if (!stateEntry && CurrentState != null)
                log.Warn("SwitchToTree after the first tick of " + (ObjectDesc != null ? ObjectDesc.ObjectId : GetType().Name));
            CurrentState = null;
            SwitchTo(root);
        }

        public void SwitchTo(State state)
        {
            State origState = CurrentState;
            var enemy = this as Enemy;
            if (enemy != null) enemy.HpAtSwitch = enemy.HP;

            CurrentState = state;
            EnterDeepestState();

            State common = State.CommonParent(origState, CurrentState);
            if (stateEntry) common = stateEntryCommonRoot == null ? null : State.CommonParent(stateEntryCommonRoot, CurrentState);
            if (common == null && origState != null && state != null && State.RootOf(origState) != State.RootOf(state))
            {
                string who = ObjectDesc != null ? ObjectDesc.ObjectId : GetType().Name;
                if (switchOutsideSeen.TryAdd(who + "|" + state.Name, 0))
                    log.Warn("SwitchTo state \"" + state.Name + "\" is outside the state tree of " + who + "; entered whole (logged once per kind)");
            }
            stateEntryCommonRoot = common;
            stateEntry = true;
        }

        private void EnterDeepestState()
        {
            if (CurrentState == null) return;
            while (CurrentState.States.Count > 0)
                CurrentState = CurrentState.States[0];
        }

        public void ExitState(RealmTime time)
        {
            State s = CurrentState;
            while (s != null && s != stateEntryCommonRoot)
            {
                foreach (Behavior i in s.Behaviors)
                    i.OnStateExit(this, time);
                s = s.Parent;
            }
        }

        private int headStartMs;
        private State headStartIn;
        internal bool HeadStarting { get; private set; }

        private void TickState(RealmTime time)
        {
            bool transited = TickStateOnce(time);
            if (headStartMs <= 0) return;
            int left = headStartMs;
            State within = headStartIn;
            headStartMs = 0;
            headStartIn = null;
            if (transited) return;
            var step = time;
            HeadStarting = true;
            try
            {
                while (left > 0 && Owner != null && CurrentState != null && CurrentState.Is(within))
                {
                    step.thisTickTimes = Math.Min(left, Math.Max(1, Manager.Logic.MsPT));
                    left -= step.thisTickTimes;
                    TickStateOnce(step);
                }
            }
            finally { HeadStarting = false; }
        }

        private bool TickStateOnce(RealmTime time)
        {
            if (stateEntry)
            {
                State s = CurrentState;
                while (s != null && s != stateEntryCommonRoot)
                {
                    foreach (Behavior i in s.Behaviors)
                    {
                        i.OnStateEntry(this, time);
                        if (!HeadStarting && i.HeadStartMs > 0) { headStartMs = i.HeadStartMs; headStartIn = s; }
                    }
                    foreach (Transition i in s.Transitions)
                        i.OnStateEntry(this, time);
                    s = s.Parent;
                }
                if (keptIntoEntry != null) DropKeptNotPutBack();
                stateEntryCommonRoot = null;
                stateEntry = false;
            }

            State origState = CurrentState;
            State state = CurrentState;
            bool transited = false;
            while (state != null)
            {
                foreach (Transition i in state.Transitions)
                    if (i.Tick(this, time))
                    {
                        transited = true;
                        break;
                    }

                foreach (Behavior i in state.Behaviors)
                {
                    if (Owner == null) break;
                    if (TickProfile.ByBehaviour)
                    {
                        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
                        i.Tick(this, time);
                        TickProfile.BehaviourTicked(i.GetType(), System.Diagnostics.Stopwatch.GetTimestamp() - t0);
                    }
                    else i.Tick(this, time);
                }
                if (Owner == null) break;

                state = state.Parent;
            }
            if (transited)
            {
                State s = origState;
                exitingIntoEntry = true;
                try
                {
                    while (s != null && s != stateEntryCommonRoot)
                    {
                        foreach (Behavior i in s.Behaviors)
                            i.OnStateExit(this, time);
                        s = s.Parent;
                    }
                }
                finally { exitingIntoEntry = false; }
                PutOnEntryConditions();
            }
            return transited;
        }

        private void PutOnEntryConditions()
        {
            if (!stateEntry || Owner == null) return;
            for (State s = CurrentState; s != null && s != stateEntryCommonRoot; s = s.Parent)
                foreach (Behavior b in s.Behaviors)
                {
                    var c = b as logic.behaviors.ConditionalEffect;
                    if (c == null) continue;
                    c.PutOn(this);
                    if (keptIntoEntry == null) keptIntoEntry = new List<KeyValuePair<ConditionEffectIndex, bool>>(2);
                    keptIntoEntry.Add(new KeyValuePair<ConditionEffectIndex, bool>(c.Effect, c.IgnoreImmunity));
                }
        }

        private bool exitingIntoEntry;
        private List<KeyValuePair<ConditionEffectIndex, bool>> keptIntoEntry;

        internal bool KeepsIntoEntry(ConditionEffectIndex effect, bool forced)
        {
            if (!exitingIntoEntry || !stateEntry || !EntryPutsOn(effect, forced)) return false;
            if (keptIntoEntry == null) keptIntoEntry = new List<KeyValuePair<ConditionEffectIndex, bool>>(2);
            keptIntoEntry.Add(new KeyValuePair<ConditionEffectIndex, bool>(effect, forced));
            return true;
        }

        internal bool HeldByStayingState(ConditionEffectIndex effect, bool forced)
        {
            if (!exitingIntoEntry || !stateEntry) return false;
            for (State s = stateEntryCommonRoot; s != null; s = s.Parent)
                foreach (Behavior b in s.Behaviors)
                {
                    var c = b as logic.behaviors.ConditionalEffect;
                    if (c != null && c.PutsOn(effect, forced)) return true;
                }
            return false;
        }

        private bool EntryPutsOn(ConditionEffectIndex effect, bool forced)
        {
            for (State s = CurrentState; s != null && s != stateEntryCommonRoot; s = s.Parent)
                foreach (Behavior b in s.Behaviors)
                {
                    var c = b as logic.behaviors.ConditionalEffect;
                    if (c != null && c.PutsOn(effect, forced)) return true;
                }
            return false;
        }

        private void DropKeptNotPutBack()
        {
            var kept = keptIntoEntry;
            keptIntoEntry = null;
            foreach (var k in kept)
                if (!EntryPutsOn(k.Key, k.Value))
                    logic.behaviors.ConditionalEffect.TakeOff(this, k.Key, k.Value);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
