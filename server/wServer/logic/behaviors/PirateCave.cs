using System;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{
    internal class DreadstumpToMidships : CycleBehavior
    {
        private readonly float speed;
        private readonly float west;
        private readonly float band;

        public DreadstumpToMidships(double speed, double west = 8, double band = 1.5)
        {
            this.speed = (float) speed;
            this.west = (float) west;
            this.band = (float) band;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            Status = CycleStatus.NotStarted;
            var enemy = host as Enemy;
            if (enemy == null || host.HasConditionEffect(ConditionEffects.Paralyzed)) return;

            var home = enemy.SpawnPoint;
            if (host.X <= home.X - west || Math.Abs(host.Y - home.Y) <= band) return;

            float vx = home.X - host.X, vy = home.Y - host.Y;
            float len = (float) Math.Sqrt(vx * vx + vy * vy);
            float step = host.GetSpeed(speed) * (time.thisTickTimes / 1000f);
            float x = host.X, y = host.Y;
            if (host.ValidateAndMove(host.X + vx / len * step, host.Y + vy / len * step) && (host.X.CompareTo(x) != 0 || host.Y.CompareTo(y) != 0))
            {
                host.UpdateCount++;
                Status = CycleStatus.InProgress;
            }
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
