using System;

namespace wServer.realm
{
    public class WorldTimer
    {
        private readonly Action<World, RealmTime> cb;
        private readonly int total;
        private int remain;

        private int t;

        public WorldTimer(int tickMs, Action<World, RealmTime> callback)
        {
            remain = total = tickMs;
            cb = callback;
            t = Environment.TickCount;
        }

        internal string What { get { return TickProfile.Describe(cb); } }

        public void Reset()
        {
            remain = total;
        }

        public bool Tick(World world, RealmTime time)
        {
            if (wServer.logic.BehaviorMath.TimerDue(ref remain, time.thisTickTimes))
            {
                cb(world, time);
                return true;
            }
            return false;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
