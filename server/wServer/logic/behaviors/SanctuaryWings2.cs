using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{

    internal class TurnCircle : Behavior
    {
        private readonly double radius, degPerSec;

        private sealed class S { public float Cx, Cy; public double Angle; }

        public TurnCircle(double radius = 0.45, double degPerSec = 160)
        {
            this.radius = radius;
            this.degPerSec = degPerSec;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S { Cx = host.X + (float)radius, Cy = host.Y, Angle = 180 };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (S)state;
            s.Angle += degPerSec * time.thisTickTimes / 1000.0;
            double a = s.Angle * Math.PI / 180;
            float x = s.Cx + (float)(radius * Math.Cos(a)), y = s.Cy + (float)(radius * Math.Sin(a));
            if (host.Owner == null || !host.Owner.IsPassable((int)x, (int)y)) return;
            host.Move(x, y);
            host.UpdateCount++;
        }
    }

    internal class NearCondition : Behavior
    {
        private readonly double radius;
        private readonly ConditionEffectIndex effect;
        private readonly int ms;

        public NearCondition(double radius, ConditionEffectIndex effect, int ms)
        {
            this.radius = radius;
            this.effect = effect;
            this.ms = ms;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null) return;
            foreach (var p in host.Owner.Players.Values.Where(p => p.Dist(host) <= radius).ToList())
                p.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = ms });
        }
    }

    internal class LeucoryxSweep : Behavior, IShootsProjectiles
    {
        private readonly int a, b;
        private readonly float centreDx, centreDy;

        public LeucoryxSweep(int a, int b, float centreDx, float centreDy)
        {
            this.a = a;
            this.b = b;
            this.centreDx = centreDx;
            this.centreDy = centreDy;
        }

        public IEnumerable<int> ProjectileIds { get { yield return a; yield return b; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = -1220;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int was = (int)state, now = was + time.thisTickTimes;
            state = now;
            if (now < 0 || (was >= 0 && now / 200 == was / 200)) return;
            var en = host as Enemy;
            float sx = en != null ? en.SpawnPoint.X : host.X, sy = en != null ? en.SpawnPoint.Y : host.Y;
            double fwd = Math.Atan2(sy + centreDy - host.Y, sx + centreDx - host.X);
            double swing = 60 * Math.Sin(2 * Math.PI * now / 4000.0) * Math.PI / 180;
            LeucoryxShots.Fire(host, time, a, fwd + swing - 2 * Math.PI / 180, host.X, host.Y);
            LeucoryxShots.Fire(host, time, b, fwd + swing + 2 * Math.PI / 180, host.X, host.Y);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
