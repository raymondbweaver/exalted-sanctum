using Mono.Game;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{
    internal class StayCloseToSpawn : CycleBehavior
    {

        private readonly int range;
        private readonly float speed;
        private readonly bool fromSpawn;

        public StayCloseToSpawn(double speed, int range = 5, bool fromSpawn = false)
        {
            this.speed = (float) speed;
            this.range = range;
            this.fromSpawn = fromSpawn;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var enemy = host as Enemy;
            state = fromSpawn && enemy != null ? new Vector2(enemy.SpawnPoint.X, enemy.SpawnPoint.Y) : new Vector2(host.X, host.Y);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            Status = CycleStatus.NotStarted;

            if (host.HasConditionEffect(ConditionEffects.Paralyzed)) return;

            var vect = (Vector2) state;
            if ((vect - new Vector2(host.X, host.Y)).Length() > range)
            {
                vect -= new Vector2(host.X, host.Y);
                vect.Normalize();
                float dist = host.GetSpeed(speed)*(time.thisTickTimes/1000f);
                host.ValidateAndMove(host.X + vect.X*dist, host.Y + vect.Y*dist);
                host.UpdateCount++;

                Status = CycleStatus.InProgress;
            }
            else
                Status = CycleStatus.Completed;
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
