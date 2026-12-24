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
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
