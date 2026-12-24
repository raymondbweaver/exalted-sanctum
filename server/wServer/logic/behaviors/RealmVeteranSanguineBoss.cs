using System;
using System.Collections.Generic;
using wServer.realm;
using db;

namespace wServer.logic.behaviors
{
    internal class MissionaryOrbit : Behavior
    {
        private readonly ushort target;
        private readonly double tilesPerSec, radius;
        private readonly int lagMs, projectile, count, coolDownMs;
        private readonly double gap;

        private sealed class S
        {
            public Queue<float[]> Trail = new Queue<float[]>();
            public float Cx, Cy;
            public int Age, Cool;
            public bool Has;
        }

        public MissionaryOrbit(string target, double tilesPerSec, double radius, int lagMs, int projectile, int count, double gap, int coolDownMs)
        {
            this.target = BehaviorDb.InitGameData.IdToObjectType[target];
            this.tilesPerSec = tilesPerSec;
            this.radius = radius;
            this.lagMs = lagMs;
            this.projectile = projectile;
            this.count = count;
            this.gap = gap;
            this.coolDownMs = coolDownMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            Entity him = s == null ? null : host.GetNearestEntity(40, target);
            if (him == null) return;
            s.Age += time.thisTickTimes;
            s.Trail.Enqueue(new[] { him.X, him.Y, s.Age });
            while (s.Trail.Count > 1 && s.Age - s.Trail.Peek()[2] > lagMs)
            {
                var old = s.Trail.Dequeue();
                s.Cx = old[0]; s.Cy = old[1]; s.Has = true;
            }
            if (!s.Has) { var first = s.Trail.Peek(); s.Cx = first[0]; s.Cy = first[1]; }
            if (!host.HasConditionEffect(ConditionEffects.Paralyzed))
            {
                double a = Math.Atan2(host.Y - s.Cy, host.X - s.Cx) + tilesPerSec * time.thisTickTimes / 1000.0 / radius;
                host.ValidateAndMove(s.Cx + (float)(radius * Math.Cos(a)), s.Cy + (float)(radius * Math.Sin(a)));
                host.UpdateCount++;
            }
            s.Cool -= time.thisTickTimes;
            if (s.Cool > 0 || host.HasConditionEffect(ConditionEffects.Stunned)) return;
            s.Cool += coolDownMs;
            if (s.Cool < 0) s.Cool = coolDownMs;
            float cx = s.Cx, cy = s.Cy;
            ShootVolleys.Fire(host, time, p => Math.Atan2(cy - p.Y, cx - p.X), projectile, count, gap);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
