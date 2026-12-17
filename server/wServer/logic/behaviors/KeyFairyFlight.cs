using System;
using db;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.behaviors
{
    internal class KeyFairyFlight : Behavior
    {
        private const float Radius = 5f, CircleSpeed = 5.8f, Near = 1.3f, DriftSpeed = 2f;
        private readonly bool circle;

        public KeyFairyFlight(bool circle)
        {
            this.circle = circle;
        }

        private sealed class FlightState
        {
            public float Cx, Cy;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new FlightState { Cx = host.X, Cy = host.Y };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as FlightState;
            if (s == null) state = s = new FlightState { Cx = host.X, Cy = host.Y };
            if (host.HasConditionEffect(ConditionEffects.Paralyzed) || host.HasConditionEffect(ConditionEffects.Stasis)) return;
            float slow = host.HasConditionEffect(ConditionEffects.Slowed) ? 0.5f : 1f;
            if (circle)
            {
                float dx, dy;
                BehaviorMath.OrbitStep(host.X, host.Y, s.Cx, s.Cy, Radius, CircleSpeed * slow, time.thisTickTimes, true,
                    1, 0, out dx, out dy);
                host.ValidateAndMove(host.X + dx, host.Y + dy);
                host.UpdateCount++;
                return;
            }
            var target = host.GetNearestEntity(20, true);
            if (target == null) return;
            double vx = target.X - host.X, vy = target.Y - host.Y, d = Math.Sqrt(vx * vx + vy * vy);
            if (d <= Near) return;
            float speed = (d > Near + 0.6 ? CircleSpeed : DriftSpeed) * slow;
            double step = Math.Min(speed * time.thisTickTimes / 1000.0, d - Near);
            host.ValidateAndMove((float)(host.X + vx / d * step), (float)(host.Y + vy / d * step));
            host.UpdateCount++;
        }
    }
}
// Last modified by raymond at 6:35 PM EST December 17th, 2026
