using System;
using System.Collections.Generic;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.terrain;

namespace wServer.logic.behaviors
{
    internal class LanternWard : Behavior
    {
        private static readonly string[] Styles = { "UnLit", "LowLit", "HalfLit", "FullLit" };
        private const int HoldMs = 500;

        private readonly ushort boss;
        private readonly float radius, bossRange;
        private readonly int stepMs, firstStepMs;

        private class WardState
        {
            public int Level, Ms;
            public bool Stepped, Cursed, Broken;
            public Entity Shrine;
        }

        public LanternWard(string boss, double radius, int stepMs, double bossRange = 30, int firstStepMs = 0)
        {
            this.boss = BehaviorDb.InitGameData.IdToObjectType[boss];
            this.radius = (float) radius;
            this.stepMs = stepMs;
            this.firstStepMs = firstStepMs > 0 ? firstStepMs : stepMs;
            this.bossRange = (float) bossRange;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new WardState();
            host.SetPresentationStyle(Styles[0], time);
        }

        protected override void OnStateExit(Entity host, RealmTime time, ref object state)
        {
            var s = state as WardState;
            if (s != null) Hold(s, false, false);
        }

        private static void Hold(WardState s, bool curse, bool broken)
        {
            if (s.Shrine == null || s.Shrine.Owner == null) return;
            if (s.Cursed != curse) s.Shrine.ForceConditionEffect(ConditionEffectIndex.Curse, s.Cursed = curse);
            if (s.Broken != broken) s.Shrine.ForceConditionEffect(ConditionEffectIndex.ArmorBroken, s.Broken = broken);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as WardState;
            var world = host.Owner;
            if (s == null || world == null) return;

            bool near = false;
            foreach (var p in world.Players.Values)
            {
                if (p.Dist(host) > radius) continue;
                near = true;
                p.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Healing, DurationMS = HoldMs });
                if (p.HasConditionEffect(ConditionEffects.Bleeding))
                    p.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Bleeding, DurationMS = 0 });
            }

            int want = near ? Math.Min(3, s.Level + 1) : Math.Max(0, s.Level - 1);
            if (want == s.Level) s.Ms = 0;
            else if ((s.Ms += time.thisTickTimes) >= (s.Stepped ? stepMs : firstStepMs))
            {
                s.Level = want;
                s.Ms = 0;
                s.Stepped = true;
                host.SetPresentationStyle(Styles[s.Level], time);
            }

            if (s.Shrine == null || s.Shrine.Owner == null) s.Shrine = host.GetNearestEntity(bossRange, boss);
            if (s.Shrine == null) return;
            if (s.Level == 0) s.Shrine.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Armored, DurationMS = HoldMs });
            Hold(s, s.Level == 2, s.Level == 3);
        }
    }

    internal class ShootRingInward : Behavior, IShootsProjectiles
    {
        private readonly double radius, ringRadius, startAngle;
        private readonly int count, projectileIndex, coolDownOffset;
        private readonly Cooldown coolDown;

        public ShootRingInward(double radius, int count, int projectileIndex, double ringRadius, double startAngle = 0,
            Cooldown coolDown = new Cooldown(), int coolDownOffset = 0)
        {
            this.radius = radius;
            this.count = Math.Max(1, count);
            this.projectileIndex = projectileIndex;
            this.ringRadius = ringRadius;
            this.startAngle = startAngle * Math.PI / 180;
            this.coolDown = coolDown.Normalize();
            this.coolDownOffset = coolDownOffset;
        }

        public IEnumerable<int> ProjectileIds { get { yield return projectileIndex; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = Cooldown.OnEntry(coolDownOffset, time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int) state;
            if (!Cooldown.Elapse(ref cool, time))
            {
                state = cool;
                return;
            }
            if (host.HasConditionEffect(ConditionEffects.Stunned) || host.GetNearestEntity(radius, null) == null)
            {
                state = LogicTicker.ExaltTickMs;
                return;
            }
            ProjectileDesc desc = host.ObjectDesc.ProjectileById(projectileIndex);
            if (desc != null)
            {
                int dmg = Enemy.ScaleShot(host, Random.Next(desc.MinDamage, desc.MaxDamage));
                for (int i = 0; i < count; i++)
                {
                    double a = startAngle + 2 * Math.PI * i / count;
                    var pos = new Position { X = host.X + (float) (ringRadius * Math.Cos(a)), Y = host.Y + (float) (ringRadius * Math.Sin(a)) };
                    float back = (float) (a + Math.PI);
                    Projectile prj = host.CreateProjectile(desc, host.ObjectType, dmg, time.tickTimes, pos, back);
                    host.Owner.EnterWorld(prj);
                    host.Owner.BroadcastPacket(new MultiShootPacket
                    {
                        BulletId = prj.ProjectileId, OwnerId = host.Id, Position = pos, Angle = back, Damage = (short) dmg,
                        BulletType = (byte) desc.BulletType, AngleIncrement = 0, NumShots = 1,
                    }, null);
                }
            }
            state = Cooldown.Rearm(cool, coolDown.Next(Random), time);
        }
    }

    internal class WhileExists : Behavior
    {
        private readonly ushort target;
        private readonly double dist;
        private readonly Behavior[] behaviors;

        public WhileExists(string target, double dist, params Behavior[] behaviors)
        {
            this.target = BehaviorDb.InitGameData.IdToObjectType[target];
            this.dist = dist;
            this.behaviors = behaviors;
        }

        protected internal override void Resolve(State parent)
        {
            foreach (var b in behaviors) b.Resolve(parent);
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = false;
        }

        protected override void OnStateExit(Entity host, RealmTime time, ref object state)
        {
            if (state is bool && (bool) state)
                foreach (var b in behaviors) b.OnStateExit(host, time);
            state = false;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            bool was = state is bool && (bool) state;
            bool now = host.GetNearestEntity(dist, target) != null;
            if (now && !was)
                foreach (var b in behaviors) b.OnStateEntry(host, time);
            else if (!now && was)
                foreach (var b in behaviors) b.OnStateExit(host, time);
            state = now;
            if (now)
                foreach (var b in behaviors) b.Tick(host, time);
        }
    }

    internal class RingRide : Behavior
    {
        private readonly ushort target;
        private readonly double split, nearRate, farRate, acquire;

        private class Ride
        {
            public double Radius, Angle, Rate;
        }

        public RingRide(string target, double split, double nearDegPerSec, double farDegPerSec, double acquire = 20)
        {
            this.target = BehaviorDb.InitGameData.IdToObjectType[target];
            this.split = split;
            nearRate = nearDegPerSec * Math.PI / 180;
            farRate = farDegPerSec * Math.PI / 180;
            this.acquire = acquire;
        }

        private Ride Start(Entity host, Entity centre)
        {
            double r = Math.Sqrt((host.X - centre.X) * (host.X - centre.X) + (host.Y - centre.Y) * (host.Y - centre.Y));
            return new Ride { Radius = r, Angle = Math.Atan2(host.Y - centre.Y, host.X - centre.X), Rate = r < split ? nearRate : farRate };
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            Entity centre = host.GetNearestEntity(acquire, target);
            state = centre == null ? null : Start(host, centre);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            Entity centre = host.GetNearestEntity(acquire, target);
            if (centre == null) return;
            var ride = state as Ride ?? Start(host, centre);
            ride.Angle += ride.Rate * time.thisTickTimes / 1000.0;
            host.Move((float) (centre.X + ride.Radius * Math.Cos(ride.Angle)), (float) (centre.Y + ride.Radius * Math.Sin(ride.Angle)));
            host.UpdateCount++;
            state = ride;
        }
    }

    internal class ShootAtMarker : Behavior, IShootsProjectiles
    {
        private readonly ushort? marker;
        private readonly double radius, markerRange, spread, fixedAngle;
        private readonly int spokes, coolDownOffset;
        private readonly ShootVolleys.Volley[] volleys;
        private readonly Cooldown coolDown;

        public ShootAtMarker(string marker, double radius, ShootVolleys.Volley[] volleys, Cooldown coolDown, int coolDownOffset = 0,
            int spokes = 1, double spread = 0, double fixedAngle = 0, double markerRange = 30)
        {
            this.marker = marker == null ? null : (ushort?) BehaviorDb.InitGameData.IdToObjectType[marker];
            this.radius = radius;
            this.volleys = volleys;
            this.coolDown = coolDown.Normalize();
            this.coolDownOffset = coolDownOffset;
            this.spokes = Math.Max(1, spokes);
            this.spread = spread * Math.PI / 180;
            this.fixedAngle = fixedAngle * Math.PI / 180;
            this.markerRange = markerRange;
        }

        public IEnumerable<int> ProjectileIds
        {
            get { foreach (var v in volleys) yield return v.Projectile; }
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = Cooldown.OnEntry(coolDownOffset, time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int) state - time.thisTickTimes;
            if (cool > 0)
            {
                state = cool;
                return;
            }
            Entity mark = marker == null ? null : host.GetNearestEntity(markerRange, marker);
            if (host.HasConditionEffect(ConditionEffects.Stunned) || host.GetNearestEntity(radius, null) == null || marker != null && mark == null)
            {
                state = 0;
                return;
            }
            double turn = spread > 0 ? (Random.NextDouble() * 2 - 1) * spread : 0;
            for (int k = 0; k < spokes; k++)
            {
                double spoke = turn + 2 * Math.PI * k / spokes;
                foreach (var v in volleys)
                {
                    double offset = spoke + v.AngleOffset * Math.PI / 180;
                    if (mark == null) ShootVolleys.Fire(host, time, p => fixedAngle + offset, v.Projectile, v.Count, v.Gap, aimed: false);
                    else ShootVolleys.Fire(host, time, p => Math.Atan2(mark.Y - p.Y, mark.X - p.X) + offset, v.Projectile, v.Count, v.Gap);
                }
            }
            state = cool + coolDown.Next(Random);
        }
    }

    internal class WispRelease : Behavior
    {
        private readonly ushort child;
        private readonly int periodMs, max;
        private readonly double minRange, maxRange;

        public WispRelease(string child, int periodMs, int max, double minRange, double maxRange)
        {
            this.child = BehaviorDb.InitGameData.IdToObjectType[child];
            this.periodMs = periodMs;
            this.max = max;
            this.minRange = minRange;
            this.maxRange = maxRange;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = Cooldown.OnEntry(0, time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int) state;
            if (!Cooldown.Elapse(ref cool, time))
            {
                state = cool;
                return;
            }
            World world = host.Owner;
            int outNow = 0;
            foreach (var e in world.Enemies.Values)
                if (e.ObjectType == child) outNow++;
            for (int tries = 0; outNow < max && tries < 10; tries++)
            {
                double a = Random.NextDouble() * 2 * Math.PI, d = minRange + Random.NextDouble() * (maxRange - minRange);
                int x = (int) (host.X + d * Math.Cos(a)), y = (int) (host.Y + d * Math.Sin(a));
                if (x < 0 || y < 0 || x >= world.Map.Width || y >= world.Map.Height) continue;
                var terrain = world.Map[x, y].Terrain;
                if (terrain == WmapTerrain.None || terrain == WmapTerrain.RealmBeach || !world.IsPassable(x, y)) continue;
                Entity wisp = Entity.Resolve(host.Manager, child);
                wisp.Move(x + 0.5f, y + 0.5f);
                world.EnterWorld(wisp);
                break;
            }
            state = Cooldown.Rearm(cool, periodMs, time);
        }
    }

    internal class DriftToward : Behavior
    {
        private readonly ushort target;
        private readonly double tilesPerSec, acquire;

        private class Held
        {
            public Entity Target;
        }

        public DriftToward(string target, double tilesPerSec, double acquire = 600)
        {
            this.target = BehaviorDb.InitGameData.IdToObjectType[target];
            this.tilesPerSec = tilesPerSec;
            this.acquire = acquire;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Held { Target = host.GetNearestEntity(acquire, target) };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var held = state as Held;
            if (held == null || held.Target == null || held.Target.Owner == null || host.Owner.GetEntity(held.Target.Id) != held.Target)
            {
                host.Owner.LeaveWorld(host);
                return;
            }
            double dx = held.Target.X - host.X, dy = held.Target.Y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (d < 0.01) return;
            double step = Math.Min(d, tilesPerSec * time.thisTickTimes / 1000.0);
            host.Move((float) (host.X + dx / d * step), (float) (host.Y + dy / d * step));
            host.UpdateCount++;
        }
    }

    internal class WispWakeTransition : Transition
    {
        private readonly ushort counter;
        private readonly int baseMs, perCounterMs;

        private class Wait
        {
            public int Ms, Next, Counters;
        }

        public WispWakeTransition(string counter, int baseMs, int perCounterMs, string targetState)
            : base(targetState)
        {
            this.counter = BehaviorDb.InitGameData.IdToObjectType[counter];
            this.baseMs = baseMs;
            this.perCounterMs = perCounterMs;
        }

        protected internal override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Wait();
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            var w = state as Wait ?? new Wait();
            w.Ms += time.thisTickTimes;
            if ((w.Next -= time.thisTickTimes) <= 0)
            {
                w.Counters = 0;
                foreach (var e in host.Owner.Enemies.Values)
                    if (e.ObjectType == counter) w.Counters++;
                w.Next = 1000;
            }
            bool woke = w.Ms >= baseMs - (long) w.Counters * perCounterMs;
            state = woke ? null : w;
            return woke;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
