using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{

    internal class FixedBursts : Behavior, IShootsProjectiles
    {
        private readonly int projectile, bursts, gapMs, firstGapMs, count;
        private readonly double spread, turn;
        private readonly double[] angles;

        public FixedBursts(int projectile, int bursts, int gapMs, double[] angles, int count = 1, double spread = 0, double turn = 0,
            int firstGapMs = -1)
        {
            this.projectile = projectile;
            this.bursts = bursts;
            this.gapMs = gapMs;
            this.firstGapMs = firstGapMs < 0 ? gapMs : firstGapMs;
            this.angles = angles;
            this.count = count;
            this.spread = spread;
            this.turn = turn;
        }

        public IEnumerable<int> ProjectileIds { get { yield return projectile; } }

        private class Progress
        {
            public int Fired, Wait;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Progress();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var p = state as Progress;
            if (p == null || p.Fired >= bursts) return;
            if (p.Fired > 0) p.Wait -= time.thisTickTimes;
            if (p.Wait > 0) return;
            if (host.HasConditionEffect(ConditionEffects.Stunned)) { p.Wait = 0; return; }
            double baseAngle = turn * p.Fired;
            foreach (double a in angles)
            {
                double angle = (a + baseAngle) * Math.PI / 180;
                ShootVolleys.Fire(host, time, pos => angle, projectile, count, spread);
            }
            p.Fired++;
            p.Wait += p.Fired == 1 ? firstGapMs : gapMs;
        }
    }

    internal class KeepOnVents : Behavior
    {
        private readonly ushort child, vent;
        private readonly double radius;
        private readonly int respawnMs;

        public KeepOnVents(string child, string vent, double radius, int respawnMs)
        {
            this.child = BehaviorDb.InitGameData.IdToObjectType[child];
            this.vent = BehaviorDb.InitGameData.IdToObjectType[vent];
            this.radius = radius;
            this.respawnMs = respawnMs;
        }

        private class Guard
        {
            public Position Spot;
            public Entity Child;
            public int Wait;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var guards = new List<Guard>();
            World world = host.Owner;
            if (world != null)
                foreach (Entity v in world.StaticObjects.Values.Concat<Entity>(world.Enemies.Values).Where(o => o.ObjectType == vent && o.Dist(host) < radius))
                {
                    var g = new Guard { Spot = new Position { X = v.X, Y = v.Y } };
                    g.Child = world.EnemiesCollision.HitTest(v.X, v.Y, 3)
                        .FirstOrDefault(e => e.ObjectType == child && e.IsValid() && guards.All(o => o.Child != e));
                    guards.Add(g);
                }
            state = guards;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var guards = state as List<Guard>;
            if (guards == null || host.Owner == null) return;
            foreach (Guard g in guards)
            {
                if (g.Child != null && g.Child.Owner == host.Owner && g.Child.IsValid()) continue;
                if (g.Child != null) { g.Child = null; g.Wait = respawnMs; }
                g.Wait -= time.thisTickTimes;
                if (g.Wait > 0) continue;
                Entity made = Entity.Resolve(host.Manager, child);
                made.Move(g.Spot.X, g.Spot.Y);
                var e = made as Enemy;
                if (e != null) e.Home = g.Spot;
                host.Owner.EnterWorld(made);
                g.Child = made;
            }
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
