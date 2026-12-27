using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{

    internal class LostLandsCircles : Behavior
    {
        private readonly ushort circle;
        private readonly double radius;
        private readonly int periodMs;

        public LostLandsCircles(string circle, double radius, int periodMs)
        {
            this.circle = BehaviorDb.InitGameData.IdToObjectType[circle];
            this.radius = radius;
            this.periodMs = periodMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = Cooldown.OnEntry(0, time); }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state;
            if (Cooldown.Elapse(ref cool, time))
            {
                double a = Random.NextDouble() * 2 * Math.PI;
                LostLands.Bring(host, circle, a, radius);
                cool = Cooldown.Rearm(cool, periodMs, time);
            }
            state = cool;
        }
    }

    internal class LostLandsCircle : Behavior, IShootsProjectiles
    {
        private const int FireMs = 1600, GoneMs = 1800, FirstSize = 40, GrowBy = 20, FullSize = 100;
        private readonly ushort lord;

        public LostLandsCircle(string lord) { this.lord = BehaviorDb.InitGameData.IdToObjectType[lord]; }

        public IEnumerable<int> ProjectileIds { get { return new[] { 0, 1 }; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = 0; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int was = (int)state, now = was + time.thisTickTimes;
            state = now;
            int size = Math.Min(FullSize, FirstSize + GrowBy * (now / LogicTicker.ExaltTickMs));
            if (host.Size != size)
            {
                host.Size = size;
                host.UpdateCount++;
            }
            if (was < FireMs && now >= FireMs)
            {
                Entity boss = host.GetNearestEntity(30, lord);
                if (boss != null)
                {
                    double at = Math.Atan2(boss.Y - host.Y, boss.X - host.X) + Math.PI / 2;
                    ShootVolleys.Fire(host, time, p => at, 0, 2, 180);
                    ShootVolleys.Fire(host, time, p => at - Math.PI / 6, 1, 2, 180);
                    ShootVolleys.Fire(host, time, p => at + Math.PI / 6, 1, 2, 180);
                }
            }
            if (now >= GoneMs) host.Owner.LeaveWorld(host);
        }
    }

    internal class LostLandsCrystals : Behavior
    {
        private readonly ushort crystal;
        private readonly int count, afterMs;
        private readonly double radius;

        public LostLandsCrystals(string crystal, int count, double radius, int afterMs)
        {
            this.crystal = BehaviorDb.InitGameData.IdToObjectType[crystal];
            this.count = count;
            this.radius = radius;
            this.afterMs = afterMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = afterMs; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int left = (int)state;
            if (left == int.MinValue) return;
            left -= time.thisTickTimes;
            if (left > 0) { state = left; return; }
            state = int.MinValue;
            var ring = new List<Entity>();
            for (int i = 0; i < count; i++) ring.Add(LostLands.Bring(host, crystal, i * 2 * Math.PI / count, radius));
            host.StateStorage[LostLands.RingKey] = ring;
        }

        protected override void OnStateExit(Entity host, RealmTime time, ref object state)
        {
            foreach (Entity e in LostLands.Ring(host))
                if (e.Owner != null) e.Owner.LeaveWorld(e);
            host.StateStorage.Remove(LostLands.RingKey);
        }
    }

    internal class LostLandsBroken : Transition
    {
        public LostLandsBroken(string targetState) : base(targetState) { }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            if (!host.StateStorage.ContainsKey(LostLands.RingKey)) return false;
            return LostLands.Ring(host).All(e => e.Owner == null || ((Enemy)e).HP <= 1);
        }
    }

    internal class LostLandsLastHp : Transition
    {
        public LostLandsLastHp(string targetState) : base(targetState) { }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            var enemy = host as Enemy;
            return enemy != null && enemy.HP <= 1;
        }
    }

    internal class LostLandsOutward : Behavior, IShootsProjectiles
    {
        private readonly ushort lord;
        private readonly int projectile, periodMs, offsetMs;

        public LostLandsOutward(string lord, int projectile, int periodMs, int offsetMs)
        {
            this.lord = BehaviorDb.InitGameData.IdToObjectType[lord];
            this.projectile = projectile;
            this.periodMs = periodMs;
            this.offsetMs = offsetMs;
        }

        public IEnumerable<int> ProjectileIds { get { return new[] { projectile }; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = Cooldown.OnEntry(offsetMs, time); }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state;
            if (Cooldown.Elapse(ref cool, time))
            {
                Entity boss = host.GetNearestEntity(20, lord);
                if (boss != null && !host.HasConditionEffect(ConditionEffects.Stunned))
                    ShootVolleys.Fire(host, time, p => Math.Atan2(p.Y - boss.Y, p.X - boss.X), projectile, 1, 0);
                cool = Cooldown.Rearm(cool, periodMs, time);
            }
            state = cool;
        }
    }

    internal class LostLandsRush : CycleBehavior
    {
        private readonly double tilesPerSecond, radius;

        private sealed class Step
        {
            public int Left;
            public double X, Y;
        }

        public LostLandsRush(double tilesPerSecond, double radius)
        {
            this.tilesPerSecond = tilesPerSecond;
            this.radius = radius;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = new Step(); }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var step = (Step)state;
            Status = CycleStatus.NotStarted;
            if (step.Left <= 0)
            {
                step.Left += LogicTicker.ExaltTickMs;
                var near = host.GetNearestEntities(radius, null).Where(p => Math.Abs(p.X - host.X) + Math.Abs(p.Y - host.Y) > 0.5).ToList();
                step.X = step.Y = 0;
                if (near.Count > 0)
                {
                    Entity at = near[Random.Next(near.Count)];
                    double a = Math.Atan2(at.Y - host.Y, at.X - host.X);
                    step.X = Math.Cos(a);
                    step.Y = Math.Sin(a);
                }
            }
            step.Left -= time.thisTickTimes;
            if (step.X.Equals(0.0) && step.Y.Equals(0.0)) return;
            Status = CycleStatus.InProgress;
            double far = tilesPerSecond * time.thisTickTimes / 1000.0;
            host.ValidateAndMove(host.X + (float)(step.X * far), host.Y + (float)(step.Y * far));
            host.UpdateCount++;
        }
    }

    internal static class LostLands
    {
        public const string RingKey = "LostLandsRing";

        public static List<Entity> Ring(Entity host)
        {
            object held;
            return host.StateStorage.TryGetValue(RingKey, out held) ? (List<Entity>)held : new List<Entity>();
        }

        public static Entity Bring(Entity host, ushort type, double angle, double radius)
        {
            Entity e = Entity.Resolve(host.Manager, type);
            e.Move(host.X + (float)(Math.Cos(angle) * radius), host.Y + (float)(Math.Sin(angle) * radius));
            var child = e as Enemy;
            var maker = host as Enemy;
            if (child != null && maker != null) child.Terrain = maker.Terrain;
            host.Owner.EnterWorld(e);
            return e;
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
