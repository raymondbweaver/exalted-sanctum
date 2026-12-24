using System;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{

    internal class WanderNear : Behavior
    {

        private readonly double range;
        private readonly float homeSpeed;
        private readonly Wander wander;

        public WanderNear(double speed, double range, double homeSpeed)
        {
            this.range = range;
            this.homeSpeed = (float)homeSpeed;
            wander = new Wander(speed);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var enemy = host as Enemy;
            if (enemy == null || host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            var home = enemy.SpawnPoint;
            float dx = home.X - host.X, dy = home.Y - host.Y;
            float dist = (float)Math.Sqrt(dx * dx + dy * dy);
            if (dist <= range)
            {
                wander.Tick(host, time);
                return;
            }
            float step = Math.Min(dist, homeSpeed * time.thisTickTimes / 1000f);
            if (host.ValidateAndMove(host.X + dx / dist * step, host.Y + dy / dist * step))
                host.UpdateCount++;
        }
    }

    internal class CircleSpot : Behavior
    {

        private sealed class Progress
        {
            public long Ms;
            public double CentreX, CentreY, Angle;
            public bool Started;
        }

        private readonly double radius, degPerSec;
        private readonly int afterMs;

        public CircleSpot(double radius, double degPerSec, int afterMs = 0)
        {
            this.radius = radius;
            this.degPerSec = degPerSec;
            this.afterMs = afterMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Progress();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var p = state as Progress ?? (Progress)(state = new Progress());
            p.Ms += time.thisTickTimes;
            if (p.Ms < afterMs || host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            if (!p.Started)
            {
                p.Started = true;
                p.CentreX = host.X + radius;
                p.CentreY = host.Y;
                p.Angle = Math.PI;
            }
            p.Angle -= degPerSec * Math.PI / 180 * time.thisTickTimes / 1000.0;
            if (host.ValidateAndMove((float)(p.CentreX + radius * Math.Cos(p.Angle)), (float)(p.CentreY + radius * Math.Sin(p.Angle))))
                host.UpdateCount++;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
