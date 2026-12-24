using System.Runtime.CompilerServices;
using wServer.networking.svrPackets;
using wServer.realm;

namespace wServer.logic.behaviors
{
    internal static class O3Pulses
    {
        public const uint Blue = 0x18BFF2;
        public const int Every = 810, CounterEvery = 200;

        private sealed class Clock { public long Next = long.MinValue / 4; }
        private static readonly ConditionalWeakTable<Entity, Clock> clocks = new ConditionalWeakTable<Entity, Clock>();

        public static void Pulse(Entity host, RealmTime time, int every)
        {
            if (host.Owner == null) return;
            var c = clocks.GetValue(host, _ => new Clock());
            long now = time.tickTimes;
            if (now < c.Next) return;
            c.Next = now - c.Next < every ? c.Next + every : now + every;
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Flashing,
                PosA = new Position { X = 0.75f, Y = 1 },
                TargetId = host.Id,
                Color = new ARGB(0xff000000 | Blue)
            }, null);
        }
    }

    internal class O3BluePulse : Behavior
    {
        private readonly int every, delayMs;

        public O3BluePulse(int every, int delayMs = 0)
        {
            this.every = every;
            this.delayMs = delayMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = time.tickTimes + delayMs;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (state is long && time.tickTimes >= (long) state) O3Pulses.Pulse(host, time, every);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
