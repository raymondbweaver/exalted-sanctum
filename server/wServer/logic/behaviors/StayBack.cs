using Mono.Game;
using wServer.realm;
using db;

namespace wServer.logic.behaviors
{
    internal class StayBack : CycleBehavior
    {

        private readonly float distance;
        private readonly float speed;

        public StayBack(double speed, double distance = 8)
        {
            this.speed = (float) speed;
            this.distance = (float) distance;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cooldown;
            if (state == null) cooldown = 1000;
            else cooldown = (int) state;

            Status = CycleStatus.NotStarted;

            if (host.HasConditionEffect(ConditionEffects.Paralyzed)) return;

            var player = host.GetNearestEntity(distance, null);
            if (player != null)
            {
                Vector2 vect;
                vect = new Vector2(player.X - host.X, player.Y - host.Y);
                if (vect.LengthSquared() < 1e-6f) vect = new Vector2(1, 0);
                else vect.Normalize();
                float dist = host.GetSpeed(speed)*(time.thisTickTimes/1000f);
                host.ValidateAndMove(host.X + (-vect.X)*dist, host.Y + (-vect.Y)*dist);
                host.UpdateCount++;

                if (Cooldown.Elapse(ref cooldown, time))
                {
                    Status = CycleStatus.Completed;
                    cooldown = Cooldown.Rearm(cooldown, 1000, time);
                }
                else
                {
                    Status = CycleStatus.InProgress;
                }
            }

            state = cooldown;
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
