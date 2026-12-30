using System;

namespace wServer.realm
{
    public class WorldTimer
    {
        private readonly Action<World, RealmTime> cb;
        private readonly int total;
        private int remain;

        public WorldTimer(int tickMs, Action<World, RealmTime> callback)
        {
            remain = total = tickMs;
            cb = callback;
        }

        internal string What { get { return TickProfile.Describe(cb); } }

        internal Entity By;
        internal int Shows;
        private bool cancelled;
        internal void Cancel() { cancelled = true; }
        internal bool Cancelled { get { return cancelled; } }

        public void Reset()
        {
            remain = total;
        }

        public bool Tick(World world, RealmTime time)
        {
            if (cancelled) return true;
            if (wServer.logic.BehaviorMath.TimerDue(ref remain, time.thisTickTimes))
            {
                cb(world, time);
                return true;
            }
            return false;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
