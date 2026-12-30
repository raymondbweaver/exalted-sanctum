using System;
using wServer.networking.svrPackets;
using wServer.realm;
using db;

namespace wServer.logic.behaviors
{
    internal class JailerBombs : Behavior
    {
        private readonly int count, periodMs, offsetMs, flightMs, damage, effectMs;
        private readonly double[] ranges;
        private readonly double startDeg;
        private readonly float radius;
        private readonly ConditionEffectIndex effect;

        private sealed class RingState
        {
            public int Cool, Next;
        }

        public JailerBombs(int count, double[] ranges, int periodMs, int offsetMs, double radius, int damage, int flightMs,
            ConditionEffectIndex effect, int effectMs, double startDeg = 0)
        {
            this.count = count;
            this.ranges = ranges;
            this.periodMs = periodMs;
            this.offsetMs = offsetMs;
            this.radius = (float) radius;
            this.damage = damage;
            this.flightMs = flightMs;
            this.effect = effect;
            this.effectMs = effectMs;
            this.startDeg = startDeg;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new RingState { Cool = offsetMs, Next = 0 };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var rs = state as RingState;
            if (rs == null || host.Owner == null) return;
            if (!Cooldown.Elapse(ref rs.Cool, time)) return;
            rs.Cool += periodMs;
            if (host.HasConditionEffect(ConditionEffects.Stunned)) return;
            double range = ranges[rs.Next];
            rs.Next = (rs.Next + 1) % ranges.Length;
            var from = new Position { X = host.X, Y = host.Y };
            for (int k = 0; k < count; k++)
            {
                double a = (startDeg + k * 360.0 / count) * Math.PI / 180;
                var at = new Position { X = from.X + (float) (range * Math.Cos(a)), Y = from.Y + (float) (range * Math.Sin(a)) };
                Fx.Bomb(host, at, flightMs, 0xffff0000, radius, damage, effect, effectMs, pierce: true);
            }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
