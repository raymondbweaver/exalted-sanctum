using System;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;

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

        private class KeepState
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
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
