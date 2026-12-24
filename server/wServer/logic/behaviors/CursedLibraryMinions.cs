using System;
using System.Collections.Generic;
using wServer.networking.svrPackets;
using wServer.realm;
using db;

namespace wServer.logic.behaviors
{

    internal class LibraryDash : CycleBehavior
    {
        private readonly double tilesPerSec, range;
        private readonly int dashMs, restMs;
        private readonly bool toSpot;

        private sealed class S
        {
            public double Angle, Dist;
            public int Left, Rest;
            public bool Dashing;
        }

        public LibraryDash(double tilesPerSec, double range, int dashMs, int restMs, bool toSpot = false)
        {
            this.toSpot = toSpot;
            this.tilesPerSec = tilesPerSec;
            this.range = range;
            this.dashMs = dashMs;
            this.restMs = restMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S ?? (S) (state = new S());
            Status = CycleStatus.NotStarted;
            if (host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            if (!s.Dashing)
            {
                s.Rest -= time.thisTickTimes;
                if (s.Rest > 0) return;
                Entity player = host.GetNearestEntity(range, null);
                if (player == null) return;
                s.Angle = Math.Atan2(player.Y - host.Y, player.X - host.X);
                s.Dist = toSpot ? host.Dist(player) : double.MaxValue;
                s.Left = dashMs;
                s.Dashing = true;
            }
            float d = (float) System.Math.Min(tilesPerSec*time.thisTickTimes/1000.0, s.Dist);
            s.Dist -= d;
            host.ValidateAndMove(host.X + d*(float) Math.Cos(s.Angle), host.Y + d*(float) Math.Sin(s.Angle));
            host.UpdateCount++;
            s.Left -= time.thisTickTimes;
            Status = CycleStatus.InProgress;
            if (s.Left > 0 && s.Dist > 0) return;
            s.Dashing = false;
            s.Rest = restMs;
            Status = CycleStatus.Completed;
        }
    }

    internal class LibraryAimSweep : Behavior, IShootsProjectiles
    {
        private readonly int projectile, coolDown;
        private readonly double radius;
        private readonly double[] offsets;

        private sealed class S
        {
            public int Cool, Fired;
        }

        public LibraryAimSweep(int projectile, double radius, int coolDown, params double[] offsets)
        {
            this.projectile = projectile;
            this.radius = radius;
            this.coolDown = coolDown;
            this.offsets = offsets;
        }

        public IEnumerable<int> ProjectileIds { get { yield return projectile; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S ?? (S) (state = new S());
            s.Cool -= time.thisTickTimes;
            if (s.Cool > 0) return;
            Entity player = host.GetNearestEntity(radius, null);
            if (player == null || host.HasConditionEffect(ConditionEffects.Stunned))
            {
                s.Cool = 0;
                return;
            }
            double offset = offsets[s.Fired%offsets.Length]*Math.PI/180;
            ShootVolleys.Fire(host, time, p => Math.Atan2(player.Y - p.Y, player.X - p.X) + offset, projectile, 1, 0);
            s.Fired++;
            s.Cool += coolDown;
        }
    }

    internal class LibraryThrowSelf : Behavior
    {
        private readonly float radius;
        private readonly int damage, flightMs, coolDown;
        private readonly double range;

        public LibraryThrowSelf(double radius, int damage, int flightMs, double range, int coolDown)
        {
            this.radius = (float) radius;
            this.damage = damage;
            this.flightMs = flightMs;
            this.range = range;
            this.coolDown = coolDown;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int) state - time.thisTickTimes;
            if (cool > 0)
            {
                state = cool;
                return;
            }
            World w = host.Owner;
            Entity player = host.GetNearestEntity(range, null);
            if (w == null || player == null || host.HasConditionEffect(ConditionEffects.Stunned))
            {
                state = 0;
                return;
            }
            var target = new Position {X = player.X, Y = player.Y};
            w.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.BeachBall,
                Color = new ARGB(host.ObjectType),
                TargetId = host.Id,
                PosA = target,
                PosB = new Position {X = host.X, Y = host.Y},
                Duration = flightMs/1000f
            }, null);
            ushort origin = host.ObjectType;
            Entity thrower = host;
            w.Timers.Add(new WorldTimer(flightMs, (world, t) => Lob.Blast(world, thrower, target, radius, damage, origin)));
            state = cool + coolDown;
        }
    }

    internal class LibraryPuff : Behavior
    {
        private readonly float radius;

        public LibraryPuff(double radius)
        {
            this.radius = (float) radius;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            host.Owner?.BroadcastPacket(new AOEPacket
            {
                Position = new Position {X = host.X, Y = host.Y},
                Radius = radius,
                Damage = 0,
                EffectDuration = 0,
                Effects = 0,
                OriginType = host.ObjectType
            }, null);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
