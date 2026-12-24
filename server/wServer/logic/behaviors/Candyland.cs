using System;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

namespace wServer.logic.behaviors
{
    internal class CandylandKill : Behavior
    {
        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var world = e.Host.Owner as Candyland;
                if (world != null) world.Killed(e.Host);
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var e = host as Enemy;
            if (e != null && e.Owner != null && e.ObjectDesc.AlwaysPositiveHealth && e.HP <= 1) e.Death(time);
        }
    }

    internal class CandyWobble : Behavior
    {
        private readonly int id, count, coolDown;
        private readonly double radius, sigma, gap;

        public CandyWobble(int projectileId, double radius, double sigma, int coolDown, int count = 1, double gap = 0)
        {
            id = projectileId;
            this.radius = radius;
            this.sigma = sigma;
            this.coolDown = coolDown;
            this.count = count;
            this.gap = gap;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (state as int? ?? 0) - time.thisTickTimes;
            if (cool <= 0 && !host.HasConditionEffect(ConditionEffects.Stunned))
            {
                Entity player = host.GetNearestEntity(radius, null);
                if (player != null)
                {
                    double u = 1 - Random.NextDouble(), v = Random.NextDouble();
                    double off = sigma * Math.Sqrt(-2 * Math.Log(u)) * Math.Cos(2 * Math.PI * v);
                    double aim = Math.Atan2(player.Y - host.Y, player.X - host.X) * 180 / Math.PI;
                    LibraryShots.Fire(host, id, host.X, host.Y, aim + off, time, count, gap);
                    cool += coolDown;
                    if (cool <= 0) cool = coolDown;
                }
                else cool = 0;
            }
            state = cool;
        }
    }

    internal class CandyBomb : DeadwaterBlast
    {
        private readonly int first;

        public CandyBomb(double radius, int damage, int coolDown, int firstMs, double range, int flightMs, uint color)
            : base(radius, damage, new Cooldown(coolDown, 0), range, flightMs, color)
        {
            first = firstMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = first + time.thisTickTimes;
        }
    }

    internal class CandyArms : Behavior
    {
        private readonly int idOn, idBetween, arms, count, coolDown, first;
        private readonly double gap, radius;

        public CandyArms(int idOn, int idBetween, int arms, int count, double gap, double radius, int coolDown, int firstMs)
        {
            this.idOn = idOn;
            this.idBetween = idBetween;
            this.arms = arms;
            this.count = count;
            this.gap = gap;
            this.radius = radius;
            this.coolDown = coolDown;
            first = firstMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = first + time.thisTickTimes;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (state as int? ?? 0) - time.thisTickTimes;
            if (cool <= 0 && !host.HasConditionEffect(ConditionEffects.Stunned))
            {
                Entity player = host.GetNearestEntity(radius, null);
                if (player != null)
                {
                    double aim = Math.Atan2(player.Y - host.Y, player.X - host.X) * 180 / Math.PI, step = 360.0 / arms;
                    for (int i = 0; i < arms; i++)
                    {
                        LibraryShots.Fire(host, idOn, host.X, host.Y, aim + step * i, time, count, gap);
                        LibraryShots.Fire(host, idBetween, host.X, host.Y, aim + step * i + step / 2, time, count, gap);
                    }
                    cool += coolDown;
                    if (cool <= 0) cool = coolDown;
                }
                else cool = 0;
            }
            state = cool;
        }
    }

    internal class CandyKeepOne : Behavior
    {
        private readonly string child;
        private readonly int min, max;

        private sealed class KeepState
        {
            public Entity Child;
            public int Left = -1;
        }

        public CandyKeepOne(string child, int minMs, int maxMs)
        {
            this.child = child;
            min = minMs;
            max = maxMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new KeepState();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as KeepState;
            if (s == null || host.Owner == null) return;
            if (s.Child != null && s.Child.Owner == host.Owner) return;
            s.Child = null;
            if (s.Left < 0) s.Left = min + Random.Next(max - min + 1);
            s.Left -= time.thisTickTimes;
            if (s.Left > 0) return;
            s.Left = -1;
            Entity e = Entity.Resolve(host.Manager, child);
            e.Move(host.X, host.Y);
            host.Owner.EnterWorld(e);
            s.Child = e;
        }
    }
}

namespace wServer.logic.transitions
{
    internal class CandyArrival : Transition
    {
        public CandyArrival(string targetState) : base(targetState) { }

        protected internal override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = null;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            var world = host.Owner as Candyland;
            long at = world == null ? -1 : world.FightAt(host);
            if (at >= 0) return world.Clock + host.Manager.Logic.MsPT >= at;
            int left = (state as int? ?? Candyland.CallToFightMs) - time.thisTickTimes;
            state = left;
            return left <= host.Manager.Logic.MsPT;
        }
    }

    internal class CandyRun : Transition
    {
        private readonly int min, max;

        public CandyRun(int minMs, int maxMs, string targetState) : base(targetState)
        {
            min = minMs;
            max = maxMs;
        }

        protected internal override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = null;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            int tick = LogicTicker.ExaltTickMs;
            int left = state == null ? (min / tick + Random.Next((max - min) / tick + 1)) * tick : (int) state - time.thisTickTimes;
            state = left;
            bool ret = left <= host.Manager.Logic.MsPT;
            if (ret) state = null;
            return ret;
        }
    }

    internal class CandyWalk : CycleBehavior
    {
        private const double Sight = 15;
        private readonly float walk, lunge;
        private readonly double chase, aimed, start;
        private readonly int maxTicks;

        private sealed class Pick { public long At = -1000000; public float Vx, Vy; public int Lunging; public bool Cell; public float FromX, FromY; }

        public CandyWalk(double tilesPerSecond, double chase, double perMinute = 0, double aimed = 0, double lungeSpeed = 7, int maxTicks = 3)
        {
            walk = (float) tilesPerSecond;
            lunge = (float) lungeSpeed;
            this.chase = chase;
            this.aimed = aimed;
            this.maxTicks = maxTicks;
            double q = perMinute * LogicTicker.ExaltTickMs / 60000.0, mean = (1 + maxTicks) / 2.0;
            start = q <= 0 ? 0 : q / (1 - (mean - 1) * q);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            Status = CycleStatus.NotStarted;
            if (host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            var p = state as Pick ?? new Pick();
            state = p;
            Status = CycleStatus.Completed;
            if (BehaviorMath.Repick(time.tickTimes, p.At, LogicTicker.ExaltTickMs))
                Choose(host, time, p);
            if (p.Vx == 0 && p.Vy == 0) return;
            if (p.Lunging > 0) Status = CycleStatus.InProgress;
            float dt = time.thisTickTimes / 1000f;
            if (p.Cell)
            {
                var enemies = host.Owner.EnemiesCollision;
                float full = LogicTicker.ExaltTickMs / 1000f;
                if (enemies != null && enemies.AnyWithin(p.FromX + p.Vx * full, p.FromY + p.Vy * full, behaviors.Wander.Crowd, host)) return;
            }
            host.ValidateAndMove(host.X + p.Vx * dt, host.Y + p.Vy * dt);
            host.UpdateCount++;
        }

        private void Choose(Entity host, RealmTime time, Pick p)
        {
            p.At = time.tickTimes;
            p.FromX = host.X; p.FromY = host.Y;
            p.Cell = false;
            if (p.Lunging > 0 && --p.Lunging > 0) return;
            var player = host.GetNearestEntity(Sight, null);
            if (start > 0 && Random.NextDouble() < start)
            {
                p.Lunging = 1 + Random.Next(maxTicks);
                Aim(host, player != null && Random.NextDouble() < aimed ? player : null, lunge, p);
                return;
            }
            p.Lunging = 0;
            if (player != null && Random.NextDouble() < chase)
            {
                Aim(host, player, walk, p);
                return;
            }
            p.Cell = true;
            p.Vx = Random.Next(-1, 2) * walk;
            p.Vy = Random.Next(-1, 2) * walk;
        }

        private static void Aim(Entity host, Entity target, float speed, Pick p)
        {
            double angle = target == null ? Random.NextDouble() * 2 * Math.PI : Math.Atan2(target.Y - host.Y, target.X - host.X);
            if (target != null && Math.Abs(target.X - host.X) < 0.01 && Math.Abs(target.Y - host.Y) < 0.01) angle = Random.NextDouble() * 2 * Math.PI;
            p.Vx = (float) Math.Cos(angle) * speed;
            p.Vy = (float) Math.Sin(angle) * speed;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
