using wServer.realm;
using db;

namespace wServer.logic.behaviors
{
    internal class BackAndForth : CycleBehavior
    {

        private readonly int distance;
        private readonly float speed;
        private readonly bool centred;

        public BackAndForth(double speed, int distance = 5, bool centred = false)
        {
            this.speed = (float) speed;
            this.distance = distance;
            this.centred = centred;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            float dist;
            if (state == null) dist = centred ? distance/2f : distance;
            else dist = (float) state;

            Status = CycleStatus.NotStarted;

            if (host.HasConditionEffect(ConditionEffects.Paralyzed)) return;

            float moveDist = host.GetSpeed(speed)*(time.thisTickTimes/1000f);
            if (dist > 0)
            {
                Status = CycleStatus.InProgress;
                host.ValidateAndMove(host.X + moveDist, host.Y);
                host.UpdateCount++;
                dist -= moveDist;
                if (dist <= 0)
                {
                    dist = -distance;
                    Status = CycleStatus.Completed;
                }
            }
            else
            {
                Status = CycleStatus.InProgress;
                host.ValidateAndMove(host.X - moveDist, host.Y);
                host.UpdateCount++;
                dist += moveDist;
                if (dist >= 0)
                {
                    dist = distance;
                    Status = CycleStatus.Completed;
                }
            }

            state = dist;
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
