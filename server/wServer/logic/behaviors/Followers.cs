using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{

    internal class FollowerOrbit : Behavior
    {
        private readonly float radius, rate, start;

        public FollowerOrbit(float radius, float degreesPerSecond, float startDegrees = float.NaN)
        {
            this.radius = radius;
            rate = degreesPerSecond;
            start = startDegrees;
        }

        private sealed class Angle
        {
            public double Value;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var creep = host as Creep;
            if (creep == null || creep.Master.Owner != creep.Owner) return;
            var a = state as Angle;
            if (a == null) state = a = new Angle { Value = (float.IsNaN(start) ? Random.NextDouble() * 360 : start) * Math.PI / 180 };
            else a.Value -= rate * Math.PI / 180 * time.thisTickTimes / 1000.0;
            creep.Move(creep.Master.X + (float)(Math.Cos(a.Value) * radius), creep.Master.Y + (float)(Math.Sin(a.Value) * radius));
            creep.UpdateCount++;
        }
    }

    internal class FollowerHover : Behavior
    {
        private static readonly int[] StepX = { 1, 1, 0, -1, -1, -1, 0, 1 }, StepY = { 0, 1, 1, 1, 0, -1, -1, -1 };
        private readonly float step;
        private readonly bool aroundMaster;

        public FollowerHover(float step, bool aroundMaster = false)
        {
            this.step = step;
            this.aroundMaster = aroundMaster;
        }

        private sealed class Hop
        {
            public int Into;
            public float Done;
            public float FromX, FromY, ToX, ToY;
            public bool Picked;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var creep = host as Creep;
            if (creep == null || creep.Master.Owner != creep.Owner) return;
            var h = state as Hop;
            float x = creep.X, y = creep.Y;
            if (h == null) state = h = Pick(creep, new Hop());
            else if ((h.Into += time.thisTickTimes) > LogicTicker.ExaltTickMs)
            {
                if (!aroundMaster) { x += h.ToX * (1 - h.Done); y += h.ToY * (1 - h.Done); }
                h.Into -= LogicTicker.ExaltTickMs;
                Pick(creep, h);
                h.FromX = x; h.FromY = y;
            }
            float f = Math.Min(1f, h.Into / (float)LogicTicker.ExaltTickMs);
            if (aroundMaster)
            {
                x = h.FromX + (creep.Master.X + h.ToX - h.FromX) * f;
                y = h.FromY + (creep.Master.Y + h.ToY - h.FromY) * f;
            }
            else
            {
                x += h.ToX * (f - h.Done);
                y += h.ToY * (f - h.Done);
            }
            h.Done = f;
            if (x.CompareTo(creep.X) == 0 && y.CompareTo(creep.Y) == 0) return;
            creep.Move(x, y);
            creep.UpdateCount++;
        }

        private Hop Pick(Creep creep, Hop h)
        {
            h.FromX = creep.X; h.FromY = creep.Y;
            h.Done = 0;
            if (aroundMaster)
            {
                if (!h.Picked) { h.ToX = creep.X - creep.Master.X; h.ToY = creep.Y - creep.Master.Y; h.Picked = true; }
                bool near = h.ToX * h.ToX + h.ToY * h.ToY <= 1.25f * 1.25f * step * step;
                h.ToX = (near ? h.ToX : 0) + step * Random.Next(-1, 2);
                h.ToY = (near ? h.ToY : 0) + step * Random.Next(-1, 2);
            }
            else
            {
                int dir = Random.Next(8);
                h.ToX = step * StepX[dir]; h.ToY = step * StepY[dir];
            }
            return h;
        }
    }

    internal class FollowerStrike : AllyAttack
    {
        private readonly int damage, coolMS, delayMS, condMS;
        private readonly float range;
        private readonly uint color;
        private readonly ConditionEffectIndex? cond;

        public FollowerStrike(int damage, float range, int coolMS, int delayMS, uint color, ConditionEffectIndex? cond = null, int condMS = 0)
        {
            this.damage = damage;
            this.range = range;
            this.coolMS = coolMS;
            this.delayMS = delayMS;
            this.color = color;
            this.cond = cond;
            this.condMS = condMS;
        }

        protected override void Act(Creep creep, RealmTime time, ref object state)
        {
            var t = state as Timer;
            if (t == null) state = t = new Timer { Next = delayMS };
            t.Next -= time.thisTickTimes;
            if (t.Next > 0) return;
            var target = creep.GetNearestEntity(range, false, Hittable) as Enemy;
            if (target == null) return;
            t.Next = AllyWaits.Wait(coolMS);
            creep.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Trail,
                TargetId = target.Id,
                Color = new ARGB(0xff000000 | color),
                PosA = new Position { X = creep.X, Y = creep.Y }
            }, null);
            if (damage > 0) target.Damage(creep.Master, time, damage + creep.BonusFor(0), false, false, null);
            Condition(target, cond, condMS);
        }
    }

    internal class FollowerSoul : AllyAttack
    {
        private const float Reach = 8, DriftSpeed = 6, FollowSpeed = 8;

        private readonly int damage, followMS, curseMS;
        private readonly float radius;
        private readonly uint color;

        public FollowerSoul(int damage, int followMS, float radius, int curseMS, uint color)
        {
            this.damage = damage;
            this.followMS = followMS;
            this.radius = radius;
            this.curseMS = curseMS;
            this.color = color;
        }

        protected override void Act(Creep creep, RealmTime time, ref object state)
        {
            var t = state as Timer;
            if (t == null)
            {
                state = t = new Timer();
                creep.Expiring = last => Burst(creep, last);
            }
            t.Done += time.thisTickTimes;
            if (t.Done < followMS)
            {
                Toward(creep, creep.Master, 1, FollowSpeed, time);
                return;
            }
            var target = creep.GetNearestEntity(Reach, false, Hittable);
            if (target == null || creep.Dist(target) <= radius)
            {
                creep.Expire(time);
                return;
            }
            Toward(creep, target, 0, DriftSpeed, time);
        }

        private static void Toward(Creep creep, Entity to, float stop, float speed, RealmTime time)
        {
            float dx = to.X - creep.X, dy = to.Y - creep.Y, dist = (float)Math.Sqrt(dx * dx + dy * dy);
            if (dist <= stop) return;
            float step = Math.Min(dist - stop, speed * time.thisTickTimes / 1000f);
            creep.Move(creep.X + dx / dist * step, creep.Y + dy / dist * step);
            creep.UpdateCount++;
        }

        private void Burst(Creep creep, RealmTime time)
        {
            if (creep.Owner == null || creep.Master.Owner != creep.Owner) return;
            var hit = new List<Enemy>();
            creep.AOE(radius, false, e => { if (Hittable(e)) hit.Add((Enemy)e); });
            creep.Owner.BroadcastPacket(Nova(creep, radius, color), null);
            foreach (var e in hit)
            {
                e.Damage(creep.Master, time, damage + creep.BonusFor(0), false, false, null);
                Condition(e, ConditionEffectIndex.Curse, curseMS);
            }
        }
    }

    internal class FollowerOneOf : Behavior
    {
        private readonly string[] styles;
        private readonly Behavior[][] acts;

        public FollowerOneOf(string[] styles, params Behavior[][] acts)
        {
            this.styles = styles;
            this.acts = acts;
        }

        private sealed class Pick
        {
            public int Index;
            public bool Entered;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var p = state as Pick;
            if (p == null) state = p = new Pick { Index = Random.Next(styles.Length) };
            if (!p.Entered)
            {
                p.Entered = true;
                host.SetPresentationStyle(styles[p.Index], time);
                foreach (var b in acts[p.Index]) b.OnStateEntry(host, time);
            }
            foreach (var b in acts[p.Index])
            {
                b.Tick(host, time);
                if (host.Owner == null) return;
            }
        }
    }

    internal class FollowerLook : Behavior
    {
        private readonly string style;

        public FollowerLook(string style)
        {
            this.style = style;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            host.SetPresentationStyle(style, time);
        }
    }

    internal class FollowerEndRing : Behavior
    {
        private readonly float radius;
        private readonly uint color;

        public FollowerEndRing(float radius, uint color)
        {
            this.radius = radius;
            this.color = color;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var creep = host as Creep;
            if (creep == null) return;
            var before = creep.Expiring;
            creep.Expiring = t =>
            {
                before?.Invoke(t);
                if (creep.Owner != null)
                    creep.Owner.BroadcastPacket(new ShowEffectPacket
                    {
                        EffectType = EffectType.NovaNoAoe,
                        TargetId = creep.Id,
                        Color = new ARGB(0xff000000 | color),
                        PosA = new Position { X = radius }
                    }, null);
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
