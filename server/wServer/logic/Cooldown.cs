#region

using System;

#endregion

namespace wServer.logic
{
    public struct Cooldown
    {
        public readonly int CoolDown;
        public readonly int Variance;

        public Cooldown(int cooldown, int variance)
        {
            CoolDown = cooldown;
            Variance = variance;
        }

        public Cooldown Normalize()
        {
            if (CoolDown == 0)
                return 1000;
            return this;
        }

        public Cooldown Normalize(int def)
        {
            if (CoolDown == 0)
                return def;
            return this;
        }

        public int Next(Random rand)
        {
            int next = Variance == 0 ? CoolDown : CoolDown + rand.Next(-Variance, Variance + 1);
            return CoolDown > 0 ? Math.Max(next, wServer.realm.LogicTicker.ExaltTickMs) : next;
        }

        public static implicit operator Cooldown(int cooldown)
        {
            return new Cooldown(cooldown, 0);
        }

        public static int OnEntry(int wait, wServer.realm.RealmTime time)
        {
            return wait + time.thisTickTimes;
        }

        public static bool Elapse(ref int left, wServer.realm.RealmTime time)
        {
            left -= time.thisTickTimes;
            return left <= 0;
        }

        public static bool Waiting(ref object state, wServer.realm.RealmTime time, out int left)
        {
            left = (int) state;
            if (Elapse(ref left, time)) return false;
            state = left;
            return true;
        }

        public static int Rearm(int left, int next, wServer.realm.RealmTime time)
        {
            return Math.Max(next, wServer.realm.LogicTicker.ExaltTickMs) + Math.Max(Math.Min(left, 0), -time.thisTickTimes);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
