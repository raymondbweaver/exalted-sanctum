using System;
using wServer.realm;

namespace wServer.logic
{
    public abstract class Behavior : IStateChildren
    {
        [ThreadStatic] private static Random rand;

        protected internal static Random Random
        {
            get
            {
#pragma warning disable S2245
                if (rand == null) rand = new Random();
#pragma warning restore S2245
                return rand;
            }
        }

        private static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, bool> idleTypes =
            new System.Collections.Concurrent.ConcurrentDictionary<Type, bool>();
        private readonly bool ticksNothing;

        protected Behavior()
        {
            ticksNothing = idleTypes.GetOrAdd(GetType(), TicksNothing);
        }

        private static bool TicksNothing(Type t)
        {
            var m = t.GetMethod("TickCore", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic, null,
                new[] { typeof(Entity), typeof(RealmTime), typeof(object).MakeByRefType() }, null);
            var body = m == null ? null : m.GetMethodBody();
            var il = body == null ? null : body.GetILAsByteArray();
            return il != null && il.Length == 1 && il[0] == 0x2A;
        }

        public void Tick(Entity host, RealmTime time)
        {
            if (host == null || ticksNothing)
                return;
            var storage = host.StateStorage;
            object state;
            bool had = storage.TryGetValue(this, out state);
            object before = state;

            TickCore(host, time, ref state);

            Store(storage, this, had, before, state);
        }

        internal static void Store(System.Collections.Generic.IDictionary<object, object> storage, object key, bool had, object before, object state)
        {
            if (state == null) { if (had) storage.Remove(key); }
            else if (!had || !ReferenceEquals(state, before)) storage[key] = state;
        }

        protected abstract void TickCore(Entity host, RealmTime time, ref object state);

        private static readonly object[] boxedSmall = MakeBoxes();
        private static object[] MakeBoxes() { var b = new object[33]; for (int i = 0; i < b.Length; i++) b[i] = i - 1; return b; }
        protected static object Boxed(int value) { return value >= -1 && value < 32 ? boxedSmall[value + 1] : value; }

        public void OnStateEntry(Entity host, RealmTime time)
        {
            var storage = host.StateStorage;
            object state;
            bool had = storage.TryGetValue(this, out state);
            object before = state;

            OnStateEntry(host, time, ref state);

            Store(storage, this, had, before, state);
        }

        protected virtual void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
        }

        public void OnStateExit(Entity host, RealmTime time)
        {
            var storage = host.StateStorage;
            object state;
            bool had = storage.TryGetValue(this, out state);
            object before = state;

            OnStateExit(host, time, ref state);

            Store(storage, this, had, before, state);
        }

        protected virtual void OnStateExit(Entity host, RealmTime time, ref object state)
        {
        }

        protected internal virtual void Resolve(State parent)
        {
        }

        internal virtual int HeadStartMs { get { return 0; } }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
