using System;
using Mono.Game;
using wServer.realm;
using db;

namespace wServer.logic.behaviors
{
    internal class Orbit : CycleBehavior
    {
        private readonly float acquireRange;
        private readonly float radius;
        private readonly float radiusVariance;
        private readonly float speed;
        private readonly float speedVariance;
        private readonly ushort? target;
        private readonly bool reverse;

        public Orbit(double speed, double radius, double acquireRange = 10,
            string target = null, double? speedVariance = null, double? radiusVariance = null, bool reverse = false)
        {
            this.reverse = reverse;
            this.speed = (float) speed;
            this.radius = (float) radius;
            this.acquireRange = (float) acquireRange;
            this.target = target == null ? null : (ushort?) BehaviorDb.InitGameData.IdToObjectType[target];
            this.speedVariance = (float) (speedVariance ?? speed*0.1);
            this.radiusVariance = (float) (radiusVariance ?? speed*0.1);
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new OrbitState
            {
                Speed = BehaviorMath.Vary(speed, speedVariance, Random.NextDouble()),
                Radius = BehaviorMath.Vary(radius, radiusVariance, Random.NextDouble())
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (OrbitState) state;

            Status = CycleStatus.NotStarted;

            if (host.HasConditionEffect(ConditionEffects.Paralyzed)) return;

            Entity entity = host.GetNearestEntity(acquireRange, target);
            if (entity != null)
            {
                float dx, dy;
                BehaviorMath.OrbitStep(host.X, host.Y, entity.X, entity.Y, s.Radius, host.GetSpeed(s.Speed), time.thisTickTimes, reverse,
                    Random.NextDouble()*2 - 1, Random.NextDouble()*2 - 1, out dx, out dy);
                if (!host.Validate(host.X + dx, host.Y + dy))
                    BehaviorMath.OrbitTangent(host.X, host.Y, entity.X, entity.Y, (float) Math.Sqrt(dx * dx + dy * dy), reverse, out dx, out dy);

                host.ValidateAndMove(host.X + dx, host.Y + dy);
                host.UpdateCount++;

                Status = CycleStatus.InProgress;
            }

            state = s;
        }

        private sealed class OrbitState
        {
            public float Radius;
            public float Speed;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
