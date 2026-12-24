using System;
using wServer.realm;
using db;

namespace wServer.logic.behaviors
{
    internal class CornerHop : CycleBehavior
    {
        public enum First { Nearest, Random, NotNearest }

        private readonly float speed, half;
        private readonly ushort anchor;
        private readonly First first;

        private sealed class HopState { public int Corner = -1; }

        public CornerHop(double speed, double half, string anchor, First first = First.Nearest)
        {
            this.speed = (float)speed;
            this.half = (float)half;
            this.first = first;
            this.anchor = BehaviorDb.InitGameData.IdToObjectType[anchor];
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new HopState();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (HopState)state;
            Status = CycleStatus.NotStarted;
            if (host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            Entity a = host.GetNearestEntity(30, anchor);
            if (a == null) return;
            if (s.Corner < 0)
            {
                int nearest = 0;
                double best = double.MaxValue;
                for (int c = 0; c < 4; c++)
                {
                    double d = Dist(host, a, c);
                    if (d < best) { best = d; nearest = c; }
                }
                s.Corner = first == First.Random ? Random.Next(4)
                    : first == First.NotNearest ? (nearest + 1 + Random.Next(3)) % 4
                    : nearest;
            }
            float tx = CornerX(a, s.Corner), ty = CornerY(a, s.Corner);
            float dx = tx - host.X, dy = ty - host.Y, dist = (float)Math.Sqrt(dx * dx + dy * dy);
            float step = host.GetSpeed(speed) * time.thisTickTimes / 1000f;
            if (dist <= step)
            {
                host.ValidateAndMove(tx, ty);
                s.Corner = (s.Corner + 1 + Random.Next(3)) % 4;
            }
            else
                host.ValidateAndMove(host.X + dx / dist * step, host.Y + dy / dist * step);
            host.UpdateCount++;
            Status = CycleStatus.InProgress;
        }

        private float CornerX(Entity a, int c) { return a.X + (c == 1 || c == 2 ? half : -half); }
        private float CornerY(Entity a, int c) { return a.Y + (c >= 2 ? half : -half); }

        private double Dist(Entity host, Entity a, int c)
        {
            double tx = CornerX(a, c), ty = CornerY(a, c);
            return (host.X - tx) * (host.X - tx) + (host.Y - ty) * (host.Y - ty);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
