using System;
using Mono.Game;
using wServer.realm;
using db;

namespace wServer.logic.behaviors
{
    internal class Swirl : CycleBehavior
    {
        private readonly float acquireRange;
        private readonly float radius;
        private readonly float speed;
        private readonly bool targeted;
        private readonly bool reverse;

        public Swirl(double speed = 1, double radius = 8, double acquireRange = 10, bool targeted = true, bool reverse = false)
        {
            this.reverse = reverse;
            this.speed = (float) speed;
            this.radius = (float) radius;
            this.acquireRange = (float) acquireRange;
            this.targeted = targeted;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new SwirlState
            {
                Center = targeted ? Vector2.Zero : new Vector2(host.X, host.Y),
                Acquired = !targeted,
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (SwirlState) state;

            Status = CycleStatus.NotStarted;

            if (host.HasConditionEffect(ConditionEffects.Paralyzed)) return;

            var period = (int) (1000*radius/host.GetSpeed(speed)*(2*Math.PI));
            if (BehaviorMath.SwirlTick(ref s.RemainingTime, ref s.Acquired, time.thisTickTimes, period, targeted,
                    () => host.GetNearestEntity(acquireRange, null) != null, () => host.GetNearestEntity(2, null) != null) == BehaviorMath.SwirlAct.Acquire)
            {
                Entity entity = host.GetNearestEntity(acquireRange, null);
                if (entity != null && entity.X.CompareTo(host.X) != 0 && entity.Y.CompareTo(host.Y) != 0)
                {
                    double l = entity.Dist(host);
                    float hx = (host.X + entity.X)/2;
                    float hy = (host.Y + entity.Y)/2;
                    double c = Math.Sqrt(Math.Abs(radius*radius - l*l)/4);
                    s.Center = new Vector2(
                        (float) (hx + c*(host.Y - entity.Y)/l),
                        (float) (hy + c*(entity.X - host.X)/l));

                    BehaviorMath.SwirlAcquired(ref s.RemainingTime, ref s.Acquired, period);
                }
                else
                    s.Acquired = false;
            }

            double angle;
            if (host.Y.CompareTo(s.Center.Y) == 0 && host.X.CompareTo(s.Center.X) == 0)
                angle = Math.Atan2(host.Y - s.Center.Y + (Random.NextDouble()*2 - 1),
                    host.X - s.Center.X + (Random.NextDouble()*2 - 1));
            else
                angle = Math.Atan2(host.Y - s.Center.Y, host.X - s.Center.X);

            double spd = host.GetSpeed(speed)*(s.Acquired ? 1 : 0.2);
            double angularSpd = spd/radius;
            angle += (reverse ? -1 : 1)*angularSpd*(time.thisTickTimes/1000f);

            double x = s.Center.X + Math.Cos(angle)*radius;
            double y = s.Center.Y + Math.Sin(angle)*radius;
            Vector2 vect = new Vector2((float) x, (float) y) - new Vector2(host.X, host.Y);
            vect.Normalize();
            vect *= (float) spd*(time.thisTickTimes/1000f);

            host.ValidateAndMove(host.X + vect.X, host.Y + vect.Y);
            host.UpdateCount++;

            Status = CycleStatus.InProgress;

            state = s;
        }

        private sealed class SwirlState
        {
            public bool Acquired;
            public Vector2 Center;
            public int RemainingTime;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
