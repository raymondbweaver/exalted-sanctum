using System;
using System.Collections.Generic;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.behaviors
{

    internal class ShootAlongHeading : Behavior, IShootsProjectiles
    {
        private readonly double radius, gap, angleOffset;
        private readonly int count, projectileIndex, coolDownOffset;
        private readonly Cooldown coolDown;

        private class S { public int Cool; public float X, Y; public double Heading; }

        public ShootAlongHeading(double radius, int count, double gap, int projectileIndex, double angleOffset, Cooldown coolDown, int coolDownOffset = 0)
        {
            this.radius = radius;
            this.count = count;
            this.gap = gap;
            this.projectileIndex = projectileIndex;
            this.angleOffset = angleOffset * Math.PI / 180;
            this.coolDown = coolDown.Normalize();
            this.coolDownOffset = coolDownOffset;
        }

        public IEnumerable<int> ProjectileIds { get { yield return projectileIndex; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S { Cool = Cooldown.OnEntry(coolDownOffset, time), X = host.X, Y = host.Y };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            float dx = host.X - s.X, dy = host.Y - s.Y;
            if (dx * dx + dy * dy > 1e-4)
            {
                s.Heading = Math.Atan2(dy, dx);
                s.X = host.X;
                s.Y = host.Y;
            }
            if (!Cooldown.Elapse(ref s.Cool, time)) return;
            if (host.HasConditionEffect(ConditionEffects.Stunned) || host.GetNearestEntity(radius, null) == null)
            {
                s.Cool = 200;
                return;
            }
            double heading = s.Heading;
            ShootVolleys.Fire(host, time, p => heading + angleOffset, projectileIndex, count, gap);
            s.Cool = Cooldown.Rearm(s.Cool, coolDown.Next(Random), time);
        }
    }

    internal class SoldierBolts : Behavior, IShootsProjectiles
    {
        private readonly ushort self;
        private readonly double radius;
        private readonly int fast, slow, coolDownMs;

        private class S { public int Cool; public double Angle; }

        public SoldierBolts(string soldier, double radius, int fast, int slow, int coolDownMs)
        {
            self = BehaviorDb.InitGameData.IdToObjectType[soldier];
            this.radius = radius;
            this.fast = fast;
            this.slow = slow;
            this.coolDownMs = coolDownMs;
        }

        public IEnumerable<int> ProjectileIds { get { yield return fast; yield return slow; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            int k = 0;
            foreach (var e in host.GetNearestEntities(12, self))
                if (e.Id < host.Id) k++;
            state = new S { Cool = 400 * k, Angle = (20 + 20 * k) * Math.PI / 180 };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null) return;
            s.Cool -= time.thisTickTimes;
            if (s.Cool > 0) return;
            if (host.HasConditionEffect(ConditionEffects.Stunned) || host.GetNearestEntity(radius, null) == null)
            {
                s.Cool = 200;
                return;
            }
            double a = s.Angle;
            ShootVolleys.Fire(host, time, p => a + Math.PI / 2, fast, 2, 180, aimed: false);
            ShootVolleys.Fire(host, time, p => a + Math.PI / 2, slow, 2, 180, aimed: false);
            s.Angle -= 132 * Math.PI / 180;
            s.Cool += coolDownMs;
        }
    }

    internal class PlayerNearTargetTransition : Transition
    {
        private readonly ushort target;
        private readonly double radius;

        public PlayerNearTargetTransition(string target, double radius, string targetState) : base(targetState)
        {
            this.target = BehaviorDb.InitGameData.IdToObjectType[target];
            this.radius = radius;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            Entity at = host.GetNearestEntity(40, target);
            return at != null && at.GetNearestEntity(radius, null) != null;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
