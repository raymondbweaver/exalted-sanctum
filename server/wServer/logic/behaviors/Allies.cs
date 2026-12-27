using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using static wServer.logic.behaviors.AllyWaits;
using db;

namespace wServer.logic.behaviors
{
    internal static class AllyWaits
    {
        internal static int Wait(int ms) { return Math.Max(ms, wServer.realm.LogicTicker.ExaltTickMs); }
    }

    internal class AllyLife : Behavior
    {
        private readonly int lifeMS;

        public AllyLife(int lifeMS)
        {
            this.lifeMS = lifeMS;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var creep = host as Creep;
            if (creep != null && !creep.LifeGiven) creep.HP = lifeMS;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal abstract class AllyAttack : Behavior
    {
        protected sealed override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var creep = host as Creep;
            if (creep == null || creep.Owner == null || creep.Master.Owner != creep.Owner) return;
            creep.HasOwnAttack = true;
            Act(creep, time, ref state);
        }

        protected abstract void Act(Creep creep, RealmTime time, ref object state);

        protected static bool Hittable(Entity e)
        {
            return e is Enemy en && e.Owner != null && !en.CannotBeHurt;
        }

        protected static int Roll(Creep creep, int min, int max, bool attackScaled)
        {
            int dmg = attackScaled ? creep.Master.SummonAttackDamage(min, max) : Random.Next(min, Math.Max(min, max) + 1);
            return dmg + creep.BonusFor(0);
        }

        protected static void Condition(Entity target, ConditionEffectIndex? cond, int ms)
        {
            if (cond != null && ms > 0) target.ApplyConditionEffect(new ConditionEffect { Effect = cond.Value, DurationMS = ms });
        }

        protected static ShowEffectPacket Nova(Entity host, float radius, uint color)
        {
            return new ShowEffectPacket
            {
                EffectType = EffectType.AreaBlast,
                TargetId = host.Id,
                Color = new ARGB(0xff000000 | color),
                PosA = new Position { X = radius }
            };
        }

        protected static ShowEffectPacket Zap(Entity host, Entity target, uint color)
        {
            return new ShowEffectPacket
            {
                EffectType = EffectType.Lightning,
                TargetId = host.Id,
                Color = new ARGB(0xff000000 | color),
                PosA = new Position { X = target.X, Y = target.Y },
                PosB = new Position { X = 100 }
            };
        }

        protected class Timer
        {
            public int Next, Done;
        }
    }

    internal class AllyStrike : AllyAttack
    {
        private readonly int minDamage, maxDamage, coolMS, condMS, condAfterMS;
        private readonly float range;
        private readonly ConditionEffectIndex? cond;
        private readonly bool attackScaled;

        public AllyStrike(int minDamage, int maxDamage, float range, int coolMS, ConditionEffectIndex? cond = null, int condMS = 0,
            bool attackScaled = false, int condAfterMS = 0)
        {
            this.minDamage = minDamage;
            this.maxDamage = maxDamage;
            this.range = range;
            this.coolMS = coolMS;
            this.cond = cond;
            this.condMS = condMS;
            this.attackScaled = attackScaled;
            this.condAfterMS = condAfterMS;
        }

        protected override void Act(Creep creep, RealmTime time, ref object state)
        {
            var t = state as Timer ?? new Timer();
            state = t;
            t.Done += time.thisTickTimes;
            t.Next -= time.thisTickTimes;
            if (t.Next > 0) return;
            var shot = creep.Shot;
            float reach = range > 0 ? range : shot != null ? shot.Speed * shot.LifetimeMS / 10000f : 4;
            var target = creep.GetNearestEntity(reach, false, Hittable) as Enemy;
            if (target == null) return;
            t.Next = Wait(coolMS);
            int dmg = minDamage > 0 ? Roll(creep, minDamage, maxDamage, attackScaled)
                : shot != null ? Random.Next(shot.MinDamage, Math.Max(shot.MinDamage, shot.MaxDamage) + 1) + creep.BonusFor(0) : 0;
            if (dmg <= 0) return;
            creep.Strike(time, target, dmg);
            if (t.Done >= condAfterMS) Condition(target, cond, condMS);
        }
    }

    internal class AllyShoot : AllyAttack
    {
        private readonly int coolMS, count, delayMS, volleys, growMS, activeMS;
        private readonly float arc, reach;
        private readonly int[][] sets;
        private readonly bool armorPierce, leave;

        public AllyShoot(int coolMS, int count = 1, float arcDegrees = 0, int kind = 0, int[] kinds = null, int[][] pick = null,
            float reach = 0, int delayMS = 0, int volleys = 0, int growMS = 0, int activeMS = 0, bool armorPierce = false, bool leave = true)
        {
            this.coolMS = coolMS;
            this.count = Math.Max(1, count);
            arc = arcDegrees * (float)Math.PI / 180;
            sets = pick ?? new[] { kinds ?? new[] { kind } };
            this.reach = reach;
            this.delayMS = delayMS;
            this.volleys = volleys;
            this.growMS = growMS;
            this.activeMS = activeMS;
            this.armorPierce = armorPierce;
            this.leave = leave;
        }

        private sealed class Shooting : Timer
        {
            public int[] Kinds;
            public int Cool, Active = -1;
        }

        protected override void Act(Creep creep, RealmTime time, ref object state)
        {
            var t = state as Shooting;
            if (t == null) state = t = new Shooting { Next = delayMS, Cool = coolMS, Kinds = sets[Random.Next(sets.Length)] };
            if (t.Active >= 0 && (t.Active -= time.thisTickTimes) <= 0)
            {
                creep.Owner.LeaveWorld(creep);
                return;
            }
            t.Next = Math.Max(0, t.Next - time.thisTickTimes);
            var shots = t.Kinds.Select(k => creep.Projectile(k)).Where(s => s != null).ToArray();
            if (t.Next > 0 || shots.Length == 0 || (volleys > 0 && t.Done >= volleys)) return;
            var target = creep.GetNearestEntity(reach > 0 ? reach : shots.Max(s => Creep.Range(s)), false, Hittable) as Enemy;
            if (target == null) return;
            t.Next = Wait(t.Cool);
            t.Cool += growMS;
            t.Done++;
            if (activeMS > 0 && t.Active < 0) t.Active = activeMS;
            float aim = (float)Math.Atan2(target.Y - creep.Y, target.X - creep.X);
            foreach (var shot in shots)
                for (int i = 0; i < count; i++)
                {
                    int dmg = Random.Next(shot.MinDamage, Math.Max(shot.MinDamage, shot.MaxDamage) + 1) + creep.BonusFor(shot.BulletType);
                    bool middle = count % 2 == 1 && i == count / 2;
                    creep.Fire(time, shot.BulletType, aim + (i - (count - 1) / 2f) * arc, dmg, middle ? target : null, reach,
                        armorPierce: armorPierce);
                }
            if (leave && volleys > 0 && t.Done >= volleys) creep.Owner.LeaveWorld(creep);
        }
    }

    internal class AllyRing : AllyAttack
    {
        private readonly int coolMS, delayMS, volleys;
        private readonly int[][] spec;
        private readonly float spin, scatter, need;
        private readonly bool pickOne, leave, armorPierce;

        public AllyRing(int coolMS, int[][] spec, int delayMS = 0, int volleys = 0, float spinDegrees = 0, float scatter = 0,
            bool pickOne = false, float need = 0, bool leave = true, bool armorPierce = false)
        {
            this.coolMS = coolMS;
            this.spec = spec;
            this.delayMS = delayMS;
            this.volleys = volleys;
            spin = spinDegrees;
            this.scatter = scatter;
            this.pickOne = pickOne;
            this.need = need;
            this.leave = leave;
            this.armorPierce = armorPierce;
        }

        protected override void Act(Creep creep, RealmTime time, ref object state)
        {
            var t = state as Timer;
            if (t == null) state = t = new Timer { Next = delayMS };
            if (volleys > 0 && t.Done >= volleys) return;
            t.Next -= time.thisTickTimes;
            if (t.Next > 0) return;
            if (need > 0 && creep.GetNearestEntity(need, false, Hittable) == null) return;
            t.Next = Math.Max(0, t.Next) + Wait(coolMS);
            float turn = t.Done++ * spin;
            Position? from = null;
            if (scatter > 0)
            {
                double a = Random.NextDouble() * Math.PI * 2, r = Random.NextDouble() * scatter;
                from = new Position { X = creep.X + (float)(Math.Cos(a) * r), Y = creep.Y + (float)(Math.Sin(a) * r) };
            }
            foreach (var row in pickOne ? new[] { spec[Random.Next(spec.Length)] } : spec)
            {
                var shot = creep.Projectile(row[0]);
                if (shot == null) continue;
                for (int i = 0; i < row[1]; i++)
                {
                    float deg = (row.Length > 2 ? row[2] : 0) + turn + 360f * i / row[1];
                    int dmg = Random.Next(shot.MinDamage, Math.Max(shot.MinDamage, shot.MaxDamage) + 1) + creep.BonusFor(shot.BulletType);
                    creep.Fire(time, shot.BulletType, deg * (float)Math.PI / 180, dmg, from: from, armorPierce: armorPierce);
                }
            }
            if (leave && volleys > 0 && t.Done >= volleys) creep.Owner.LeaveWorld(creep);
        }
    }

    internal class AllyIdle : AllyAttack
    {
        protected override void Act(Creep creep, RealmTime time, ref object state)
        {
        }
    }

    internal class AllyDecoy : Behavior
    {
        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var creep = host as Creep;
            if (creep != null) creep.Decoy = true;
        }

        protected override void OnStateExit(Entity host, RealmTime time, ref object state)
        {
            var creep = host as Creep;
            if (creep != null) creep.Decoy = false;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class AllyReflect : AllyAttack
    {
        protected override void Act(Creep creep, RealmTime time, ref object state)
        {
            creep.Reflects = true;
        }
    }

    internal class AllyLeave : Behavior
    {
        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner != null) host.Owner.LeaveWorld(host);
        }
    }

    internal class AllyNearTransition : Transition
    {
        private readonly float dist;

        public AllyNearTransition(float dist, string targetState)
            : base(targetState)
        {
            this.dist = dist;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            return host.GetNearestEntity(dist, false, e => e is Enemy en && !en.CannotBeHurt) != null;
        }
    }

    internal class AllyPulse : AllyAttack
    {
        private readonly int minDamage, maxDamage, coolMS, delayMS, count, condMS, centreMin, centreMax, fadePercent;
        private readonly float radius, trigger;
        private readonly ConditionEffectIndex? cond;
        private readonly bool armorPierce, zap, attackScaled;
        private readonly uint color;

        public AllyPulse(int minDamage, int maxDamage, float radius, int coolMS, int delayMS = 0, int count = 0,
            ConditionEffectIndex? cond = null, int condMS = 0, bool armorPierce = false, bool zap = false, bool attackScaled = false,
            uint color = 0xffffff, float trigger = 0, int centreMin = 0, int centreMax = 0, int fadePercent = 0)
        {
            this.fadePercent = fadePercent;
            this.minDamage = minDamage;
            this.maxDamage = maxDamage;
            this.radius = radius;
            this.coolMS = coolMS;
            this.delayMS = delayMS;
            this.count = count;
            this.cond = cond;
            this.condMS = condMS;
            this.armorPierce = armorPierce;
            this.zap = zap;
            this.attackScaled = attackScaled;
            this.color = color;
            this.trigger = trigger;
            this.centreMin = centreMin;
            this.centreMax = centreMax;
        }

        protected override void Act(Creep creep, RealmTime time, ref object state)
        {
            var t = state as Timer;
            if (t == null) state = t = new Timer { Next = delayMS };
            if (count > 0 && t.Done >= count)
            {
                if (!creep.Kept) creep.Owner.LeaveWorld(creep);
                return;
            }
            t.Next -= time.thisTickTimes;
            if (t.Next > 0) return;
            if (trigger > 0 && creep.GetNearestEntity(trigger, false, Hittable) == null) return;
            t.Next += Wait(coolMS);
            t.Done++;

            var hit = new List<Enemy>();
            creep.AOE(radius, false, e => { if (Hittable(e)) hit.Add((Enemy)e); });
            var pkts = new List<Packet>();
            if (!zap) pkts.Add(Nova(creep, radius, color));
            foreach (var e in hit)
            {
                int dmg = Roll(creep, minDamage, maxDamage, attackScaled);
                if (centreMax > 0)
                {
                    double near = 1 - Math.Min(1, e.Dist(creep) / radius);
                    dmg += (int)(near * (Roll(creep, centreMin, centreMax, false) - dmg));
                }
                if (fadePercent > 0) dmg = dmg * Math.Max(0, 100 - fadePercent * (t.Done - 1)) / 100;
                if (zap) pkts.Add(Zap(creep, e, color));
                e.Damage(creep.Master, time, dmg, armorPierce, false, null);
                Condition(e, cond, condMS);
            }
            creep.Owner.BroadcastNear(pkts, creep.X, creep.Y);
            if (count > 0 && t.Done >= count && !creep.Kept) creep.Owner.LeaveWorld(creep);
        }
    }

    internal class AllyAura : AllyAttack
    {
        private readonly ConditionEffectIndex cond;
        private readonly int condMS, coolMS, count;
        private readonly float radius;
        private readonly bool enemies;
        private readonly uint color;

        public AllyAura(ConditionEffectIndex cond, int condMS, float radius, int coolMS, bool enemies, int count = 0, uint color = 0xffffff)
        {
            this.cond = cond;
            this.condMS = condMS;
            this.radius = radius;
            this.coolMS = coolMS;
            this.enemies = enemies;
            this.count = count;
            this.color = color;
        }

        protected override void Act(Creep creep, RealmTime time, ref object state)
        {
            var t = state as Timer ?? new Timer();
            state = t;
            t.Next -= time.thisTickTimes;
            if (t.Next > 0) return;
            t.Next += Wait(coolMS);
            t.Done++;
            creep.AOE(radius, !enemies, e =>
            {
                if (enemies ? Hittable(e) : e is Player) Condition(e, cond, condMS);
            });
            if (coolMS >= 1000 || count > 0)
                creep.Owner.BroadcastNear(Nova(creep, radius, color), creep.X, creep.Y);
            if (count > 0 && t.Done >= count) creep.Owner.LeaveWorld(creep);
        }
    }

    internal class AllyHeal : AllyAttack
    {
        private readonly int amount, coolMS, maxTargets, count;
        private readonly float radius;

        public AllyHeal(int amount, float radius, int coolMS, int maxTargets, int count = 0)
        {
            this.amount = amount;
            this.radius = radius;
            this.coolMS = coolMS;
            this.maxTargets = maxTargets;
            this.count = count;
        }

        protected override void Act(Creep creep, RealmTime time, ref object state)
        {
            var t = state as Timer ?? new Timer();
            state = t;
            t.Next -= time.thisTickTimes;
            if (t.Next > 0 || (count > 0 && t.Done >= count)) return;
            t.Next += Wait(coolMS);
            t.Done++;
            var near = new List<Player>();
            creep.AOE(radius, true, e => { if (e is Player) near.Add((Player)e); });
            foreach (var p in near.OrderBy(p => p.Dist(creep)).Take(maxTargets))
                p.HealFromSummon(creep.Master, amount);
        }
    }

    internal class AllyFollow : Behavior
    {
        private readonly float speed;

        public AllyFollow(float speed)
        {
            this.speed = speed;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var creep = host as Creep;
            if (creep == null || creep.Master.Owner != creep.Owner || creep.Steered) return;
            float dx = creep.Master.X - creep.X, dy = creep.Master.Y - creep.Y;
            float dist = (float)Math.Sqrt(dx * dx + dy * dy);
            if (speed <= 0) creep.Move(creep.Master.X, creep.Master.Y);
            else if (dist > 1)
            {
                float step = Math.Min(dist - 1, speed * time.thisTickTimes / 1000f);
                creep.Move(creep.X + dx / dist * step, creep.Y + dy / dist * step);
            }
            else return;
            creep.UpdateCount++;
        }
    }

    internal class AllyChase : Behavior
    {
        private readonly float speed, range, stopAt;

        public AllyChase(float speed, float range, float stopAt = 0)
        {
            this.speed = speed;
            this.range = range;
            this.stopAt = Math.Max(0.1f, stopAt);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if ((host as Creep)?.Steered == true) return;
            var target = host.GetNearestEntity(range, false, e => e is Enemy en && !en.CannotBeHurt);
            if (target == null) return;
            float dx = target.X - host.X, dy = target.Y - host.Y;
            float dist = (float)Math.Sqrt(dx * dx + dy * dy);
            if (dist <= stopAt) return;
            float step = Math.Min(dist - stopAt, speed * time.thisTickTimes / 1000f);
            host.Move(host.X + dx / dist * step, host.Y + dy / dist * step);
            host.UpdateCount++;
        }
    }

    internal class AllyWander : Behavior
    {
        private readonly float speed, range, stopAt;

        public AllyWander(float speed, float range, float stopAt)
        {
            this.speed = speed;
            this.range = range;
            this.stopAt = Math.Max(0.1f, stopAt);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var creep = host as Creep;
            if (creep == null || creep.Master.Owner != creep.Owner || creep.Steered || creep.HeldStill) return;
            Entity to = creep.GetNearestEntity(range, false, e => e is Enemy en && !en.CannotBeHurt);
            float stop = stopAt;
            if (to == null)
            {
                if (creep.FollowsMouse) { creep.Wander(time); return; }
                to = creep.Master;
                stop = 2;
            }
            float dx = to.X - creep.X, dy = to.Y - creep.Y;
            float dist = (float)Math.Sqrt(dx * dx + dy * dy);
            if (dist <= stop) return;
            float step = Math.Min(dist - stop, speed * time.thisTickTimes / 1000f);
            creep.Move(creep.X + dx / dist * step, creep.Y + dy / dist * step);
            creep.UpdateCount++;
        }
    }

    internal class AllyCircle : Behavior
    {
        private readonly float radius, speed;

        public AllyCircle(float radius, float speed)
        {
            this.radius = radius;
            this.speed = speed;
        }

        private sealed class Spot
        {
            public float X, Y;
            public double Angle;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as Spot;
            if (s == null) state = s = new Spot { X = host.X, Y = host.Y, Angle = Random.NextDouble() * Math.PI * 2 };
            s.Angle += speed / radius * time.thisTickTimes / 1000.0;
            host.Move(s.X + (float)(Math.Cos(s.Angle) * radius), s.Y + (float)(Math.Sin(s.Angle) * radius));
            host.UpdateCount++;
        }
    }

    internal class AllyLoop : Behavior
    {
        private readonly float speed, turn;
        private readonly int rampMS;

        public AllyLoop(float speed, float degreesPerSecond, int rampMS)
        {
            this.speed = speed;
            turn = degreesPerSecond;
            this.rampMS = rampMS;
        }

        private sealed class Flight
        {
            public int Ms = -1;
            public int Ticks;
            public float X, Y;
        }

        private void Step(int n, out float dx, out float dy)
        {
            const float tick = LogicTicker.ExaltTickMs / 1000f;
            float len = n < 1 ? 0 : speed * Math.Min(1f, n * LogicTicker.ExaltTickMs / (float)rampMS) * tick;
            double a = turn * n * tick * Math.PI / 180;
            dx = len * (float)Math.Cos(a);
            dy = len * (float)Math.Sin(a);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = state as Flight;
            if (f == null) state = f = new Flight { X = host.X, Y = host.Y };
            f.Ms = f.Ms < 0 ? 0 : f.Ms + time.thisTickTimes;
            float dx, dy;
            while (f.Ms >= (f.Ticks + 1) * LogicTicker.ExaltTickMs)
            {
                Step(f.Ticks, out dx, out dy);
                f.X += dx; f.Y += dy;
                f.Ticks++;
            }
            Step(f.Ticks, out dx, out dy);
            float part = (f.Ms - f.Ticks * LogicTicker.ExaltTickMs) / (float)LogicTicker.ExaltTickMs;
            float x = f.X + dx * part, y = f.Y + dy * part;
            if (x.CompareTo(host.X) == 0 && y.CompareTo(host.Y) == 0) return;
            host.Move(x, y);
            host.UpdateCount++;
        }
    }

    internal class AllyOffset : Behavior
    {
        private readonly float dist;
        private readonly double angle;

        public AllyOffset(float dist, float angleDegrees)
        {
            this.dist = dist;
            angle = angleDegrees * Math.PI / 180;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (state != null) return;
            state = true;
            host.Move(host.X + (float)(Math.Cos(angle) * dist), host.Y + (float)(Math.Sin(angle) * dist));
            host.UpdateCount++;
        }
    }

    internal class AllyBurst : Behavior
    {
        private readonly int minDamage, maxDamage, heal;
        private readonly float radius, healRadius;
        private readonly uint color;

        public AllyBurst(int heal = 0, float healRadius = 0, int minDamage = 0, int maxDamage = 0, float radius = 0, uint color = 0x66ff66)
        {
            this.heal = heal;
            this.healRadius = healRadius;
            this.minDamage = minDamage;
            this.maxDamage = maxDamage;
            this.radius = radius;
            this.color = color;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var creep = host as Creep;
            if (creep != null) creep.Expiring = t => Go(creep, t);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }

        private void Go(Creep creep, RealmTime time)
        {
            if (creep.Master.Owner != creep.Owner) return;
            var pkts = new List<Packet>();
            pkts.Add(new ShowEffectPacket
            {
                EffectType = EffectType.AreaBlast,
                TargetId = creep.Id,
                Color = new ARGB(0xff000000 | color),
                PosA = new Position { X = Math.Max(radius, healRadius) }
            });
            creep.Owner.BroadcastNear(pkts, creep.X, creep.Y);
            if (maxDamage > 0)
            {
                var hit = new List<Enemy>();
                creep.AOE(radius, false, e => { if (e is Enemy en && !en.CannotBeHurt) hit.Add((Enemy)e); });
                foreach (var e in hit)
                    e.Damage(creep.Master, time, Random.Next(minDamage, maxDamage + 1) + creep.BonusFor(0), false, false, null);
            }
            if (heal > 0)
            {
                var near = new List<Player>();
                creep.AOE(healRadius, true, e => { if (e is Player) near.Add((Player)e); });
                foreach (var p in near) p.HealFromSummon(creep.Master, heal);
            }
        }
    }

    internal class AllyMana : Behavior
    {
        private readonly int amount;

        public AllyMana(int amount)
        {
            this.amount = amount;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var creep = host as Creep;
            if (creep != null && creep.Master.Owner != null) creep.Master.ManaFromSummon(creep.Master, amount);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class AllyDrain : AllyAttack
    {
        private readonly int dmg, coolMS;
        private readonly float range, healZap;
        private readonly uint color;

        public AllyDrain(int dmg, float range, int coolMS, float healZap = 0, uint color = 0x9a1b1b)
        {
            this.dmg = dmg;
            this.range = range;
            this.coolMS = coolMS;
            this.healZap = healZap;
            this.color = color;
        }

        protected override void Act(Creep creep, RealmTime time, ref object state)
        {
            var t = state as Timer ?? new Timer();
            state = t;
            t.Next -= time.thisTickTimes;
            if (t.Next > 0) return;
            var target = creep.GetNearestEntity(range, false, Hittable) as Enemy;
            if (target == null) return;
            t.Next = Wait(coolMS);
            creep.Owner.BroadcastNear(Zap(creep, target, color), creep.X, creep.Y);
            int took = target.Damage(creep.Master, time, dmg + creep.BonusFor(0), false, false, null);
            if (took <= 0) return;
            if (healZap <= 0)
            {
                creep.Master.HealFromSummon(creep.Master, took);
                return;
            }
            var near = new List<Player>();
            creep.AOE(healZap, true, e => { if (e is Player) near.Add((Player)e); });
            foreach (var p in near) p.HealFromSummon(creep.Master, took);
        }
    }

    internal class AllyDetonate : AllyAttack
    {
        private readonly string match;

        public AllyDetonate(string match)
        {
            this.match = match;
        }

        protected override void Act(Creep creep, RealmTime time, ref object state)
        {
            foreach (var c in creep.Master.Summons)
                if (c != creep && c.ObjectDesc != null && c.ObjectDesc.ObjectId.Contains(match))
                    c.Expire(time);
            if (creep.Owner != null) creep.Owner.LeaveWorld(creep);
        }
    }

    internal class AllyPickup : AllyAttack
    {
        private const float Reach = 0.8f;
        private static readonly ConditionEffectIndex[] Conds = { ConditionEffectIndex.Healing, ConditionEffectIndex.Energized, ConditionEffectIndex.Damaging };
        private static readonly int[] Heals = { 50, 25, 25 };

        protected override void Act(Creep creep, RealmTime time, ref object state)
        {
            if (state == null)
            {
                int pick = Random.Next(3);
                state = pick;
                creep.SetPresentationStyle("SetAlt" + (pick + 1), time);
            }
            int food = (int)state;
            var eater = creep.Owner.PlayersCollision.HitTest(creep.X, creep.Y, Reach)
                .OfType<Player>().FirstOrDefault(p => p.Owner == creep.Owner && p.Dist(creep) < Reach);
            if (eater == null) return;
            eater.ApplyConditionEffect(new ConditionEffect { Effect = Conds[food], DurationMS = 3000 });
            eater.HealFromSummon(creep.Master, Heals[food]);
            creep.Owner.LeaveWorld(creep);
        }
    }

    internal class AllyCoin : AllyAttack
    {
        private sealed class Coin : Timer
        {
            public bool Silver;
        }

        protected override void Act(Creep creep, RealmTime time, ref object state)
        {
            var c = state as Coin;
            if (c == null)
            {
                state = c = new Coin { Next = 1000 };
                creep.Decoy = true;
            }
            c.Next -= time.thisTickTimes;
            if (c.Next > 0) return;
            c.Next += 1000;
            if (Random.Next(2) == 0) return;
            if (c.Silver)
            {
                creep.Owner.LeaveWorld(creep);
                return;
            }
            c.Silver = true;
            creep.SetPresentationStyle("SetAnimsilver", time);
        }
    }

    internal class AllyBeam : AllyAttack
    {
        private const float HalfWidth = 0.5f;
        private readonly int coolMS;
        private readonly float length;

        public AllyBeam(int coolMS, float length)
        {
            this.coolMS = coolMS;
            this.length = length;
        }

        protected override void Act(Creep creep, RealmTime time, ref object state)
        {
            var t = state as Timer ?? new Timer();
            state = t;
            t.Next -= time.thisTickTimes;
            if (t.Next > 0) return;
            var target = creep.GetNearestEntity(length, false, Hittable) as Enemy;
            var shot = creep.Projectile(0);
            if (target == null || shot == null) return;
            t.Next = Wait(coolMS);
            float aim = (float)Math.Atan2(target.Y - creep.Y, target.X - creep.X), c = (float)Math.Cos(aim), s = (float)Math.Sin(aim);
            int dmg = Random.Next(shot.MinDamage, Math.Max(shot.MinDamage, shot.MaxDamage) + 1) + creep.BonusFor(0);
            int pieces = Math.Max(2, (int)Math.Round(length)) + 1;
            byte id = 0;
            for (int i = 0; i < pieces; i++)
            {
                int kind = i == 0 ? 0 : i == pieces - 1 ? 2 : 1;
                float along = length * i / (pieces - 1);
                byte b = creep.Fire(time, kind, aim, dmg, from: new Position { X = creep.X + c * along, Y = creep.Y + s * along }, dealHits: false);
                if (i == 0) id = b;
            }
            var hit = new List<Enemy>();
            creep.AOE(length + HalfWidth, false, e =>
            {
                if (!Hittable(e)) return;
                float dx = e.X - creep.X, dy = e.Y - creep.Y, along = dx * c + dy * s;
                if (along >= -HalfWidth && along <= length + HalfWidth && Math.Abs(dy * c - dx * s) <= HalfWidth) hit.Add((Enemy)e);
            });
            foreach (var e in hit)
                e.Damage(creep.Master, time, dmg, shot.ArmorPiercing, shot, null, shot.Effects, by: creep, bulletId: id);
        }
    }

    internal class AllyMirror : AllyAttack
    {
        private readonly float radius, speed;
        private readonly double start;
        private readonly int coolMS;

        public AllyMirror(float radius, float speed, float startDegrees, int coolMS)
        {
            this.radius = radius;
            this.speed = speed;
            start = startDegrees * Math.PI / 180;
            this.coolMS = coolMS;
        }

        private sealed class Orbit : Timer
        {
            public float X, Y;
            public double Angle;
        }

        protected override void Act(Creep creep, RealmTime time, ref object state)
        {
            var o = state as Orbit;
            if (o == null) state = o = new Orbit { X = creep.X, Y = creep.Y, Angle = start };
            o.Angle += speed / radius * time.thisTickTimes / 1000.0;
            creep.Move(o.X + (float)(Math.Cos(o.Angle) * radius), o.Y + (float)(Math.Sin(o.Angle) * radius));
            creep.UpdateCount++;
            o.Next -= time.thisTickTimes;
            var shot = creep.Projectile(0);
            if (o.Next > 0 || shot == null) return;
            o.Next = Wait(coolMS);
            foreach (var a in new[] { o.Angle, o.Angle + Math.PI })
                creep.Fire(time, shot.BulletType, (float)a, Random.Next(shot.MinDamage, Math.Max(shot.MinDamage, shot.MaxDamage) + 1) + creep.BonusFor(0));
        }
    }

    internal class AllyBarnacle : AllyAttack
    {
        private const int StepMS = 1600, StepDamage = 40;
        private readonly int coolMS;

        public AllyBarnacle(int coolMS)
        {
            this.coolMS = coolMS;
        }

        private sealed class Still : Timer
        {
            public float X, Y;
            public int MS;
        }

        protected override void Act(Creep creep, RealmTime time, ref object state)
        {
            var s = state as Still;
            if (s == null) state = s = new Still { X = creep.X, Y = creep.Y };
            if (creep.X.CompareTo(s.X) != 0 || creep.Y.CompareTo(s.Y) != 0) { s.MS = 0; s.X = creep.X; s.Y = creep.Y; }
            else s.MS += time.thisTickTimes;
            s.Next -= time.thisTickTimes;
            if (s.Next > 0) return;
            int step = Math.Min(4, s.MS / StepMS);
            var shot = creep.Projectile(step);
            if (shot == null) return;
            var target = creep.GetNearestEntity(Creep.Range(shot), false, Hittable) as Enemy;
            if (target == null) return;
            s.Next = Wait(coolMS);
            int dmg = Random.Next(shot.MinDamage, Math.Max(shot.MinDamage, shot.MaxDamage) + 1) + creep.BonusFor(step) + step * StepDamage;
            creep.Fire(time, shot.BulletType, (float)Math.Atan2(target.Y - creep.Y, target.X - creep.X), dmg, target, (float)creep.Dist(target));
        }
    }

    internal class AllySapling : AllyAttack
    {
        private const float Near = 6;

        protected override void Act(Creep creep, RealmTime time, ref object state)
        {
            var t = state as Timer ?? new Timer { Done = -1 };
            state = t;
            int others = 0;
            foreach (var e in creep.Owner.PlayersCollision.HitTest(creep.X, creep.Y, Near))
                if (e != creep && e is Creep && e.ObjectType == creep.ObjectType && e.Dist(creep) < Near) others++;
            int level = others >= 5 ? 2 : others >= 3 ? 1 : 0;
            if (level != t.Done)
            {
                t.Done = level;
                creep.SetPresentationStyle("SetAlt" + level, time);
            }
            t.Next -= time.thisTickTimes;
            if (t.Next > 0) return;
            var leaf = creep.Projectile(0);
            if (leaf == null) return;
            var target = creep.GetNearestEntity(Creep.Range(leaf), false, Hittable) as Enemy;
            if (target == null) return;
            t.Next = others >= 7 ? 500 : others >= 3 ? 800 : 1200;
            float aim = (float)Math.Atan2(target.Y - creep.Y, target.X - creep.X);
            Shoot(creep, time, 0, aim, target);
            if (others >= 5)
                for (int i = -1; i <= 1; i++) Shoot(creep, time, 1, aim + i * 0.26f, null);
            if (others >= 7) Shoot(creep, time, 2, aim, null);
        }

        private static void Shoot(Creep creep, RealmTime time, int kind, float aim, Enemy target)
        {
            var shot = creep.Projectile(kind);
            if (shot == null) return;
            creep.Fire(time, shot.BulletType, aim, Random.Next(shot.MinDamage, Math.Max(shot.MinDamage, shot.MaxDamage) + 1) + creep.BonusFor(kind),
                target, target != null ? (float)creep.Dist(target) : 0);
        }
    }

    internal class AllySpirit : AllyAttack
    {
        private const float Near = 6;

        private sealed class Rates : Timer
        {
            public int Nova;
        }

        protected override void Act(Creep creep, RealmTime time, ref object state)
        {
            var t = state as Rates ?? new Rates();
            state = t;
            int friends = 0;
            foreach (var e in creep.Owner.PlayersCollision.HitTest(creep.X, creep.Y, Near))
            {
                var c = e as Creep;
                if (c == null || c == creep || c.ObjectDesc == null || c.Dist(creep) >= Near) continue;
                if (c.ObjectType == creep.ObjectType || (c.Master == creep.Master && c.ObjectDesc.ObjectId.StartsWith("Tezutsu Hanabi"))) friends++;
            }
            int level = 1 + Math.Min(2, friends);
            t.Next -= time.thisTickTimes;
            t.Nova -= time.thisTickTimes;
            var gun = creep.Projectile(2);
            if (gun == null) return;
            var target = creep.GetNearestEntity(Creep.Range(gun) + 2, false, Hittable) as Enemy;
            if (target == null) return;
            if (t.Next <= 0)
            {
                t.Next = 1000;
                float aim = (float)Math.Atan2(target.Y - creep.Y, target.X - creep.X);
                for (int i = -1; i <= 1; i++)
                    creep.Fire(time, gun.BulletType, aim + i * 0.26f, Random.Next(gun.MinDamage, gun.MaxDamage + 1) + creep.BonusFor(2),
                        i == 0 ? target : null, i == 0 ? (float)creep.Dist(target) : 0);
            }
            if (level >= 2 && t.Nova <= 0)
            {
                t.Nova = level >= 3 ? 1200 : 3000;
                for (int kind = 0; kind < 2; kind++)
                {
                    var nova = creep.Projectile(kind);
                    if (nova == null) continue;
                    for (int i = 0; i < 8; i++)
                        creep.Fire(time, nova.BulletType, (float)(Math.PI * 2 * (i + kind * 0.5) / 8),
                            Random.Next(nova.MinDamage, nova.MaxDamage + 1) + creep.BonusFor(kind));
                }
            }
        }
    }

    internal class AllySpriteTree : AllyAttack
    {
        private static readonly int[] Rate = { 1200, 250, 500, 800 };
        private readonly int growMS;

        public AllySpriteTree(int growMS)
        {
            this.growMS = growMS;
        }

        private sealed class Tree : Timer
        {
            public int Colour, Age;
            public bool Grown;
        }

        protected override void Act(Creep creep, RealmTime time, ref object state)
        {
            var t = state as Tree;
            if (t == null)
            {
                state = t = new Tree { Colour = Random.Next(4) };
                creep.SetPresentationStyle("SetAlt" + (1 + 3 * t.Colour), time);
            }
            t.Age += time.thisTickTimes;
            if (!t.Grown && t.Age >= growMS)
            {
                t.Grown = true;
                creep.SetPresentationStyle("SetAlt" + (3 + 3 * t.Colour), time);
            }
            t.Next -= time.thisTickTimes;
            if (t.Next > 0) return;
            int first = 3 * t.Colour + (t.Grown ? 1 : 0);
            var far = creep.Projectile(first + 1);
            if (far == null) return;
            var target = creep.GetNearestEntity(Creep.Range(far), false, Hittable) as Enemy;
            if (target == null) return;
            t.Next = Wait(Rate[t.Colour]);
            float aim = (float)Math.Atan2(target.Y - creep.Y, target.X - creep.X);
            for (int kind = first; kind <= first + 1; kind++)
            {
                var shot = creep.Projectile(kind);
                if (shot != null)
                    creep.Fire(time, shot.BulletType, aim, Random.Next(shot.MinDamage, shot.MaxDamage + 1) + creep.BonusFor(kind));
            }
        }
    }

    internal class AllyEyebawl : AllyAttack
    {
        private const float Targeting = 2, Radius = 6;
        private const int Damage = 1200, CoolMS = 800;
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Entity, System.Runtime.CompilerServices.StrongBox<long>> lastBlast =
            new System.Runtime.CompilerServices.ConditionalWeakTable<Entity, System.Runtime.CompilerServices.StrongBox<long>>();

        protected override void Act(Creep creep, RealmTime time, ref object state)
        {
            if (state != null) return;
            state = true;
            Creep old = creep.Master.Summons.Where(c => c != creep && c.ObjectType == creep.ObjectType && c.Dist(creep) <= Targeting)
                .OrderBy(c => c.Dist(creep)).FirstOrDefault();
            if (old == null) return;
            creep.Owner.LeaveWorld(creep);
            var last = lastBlast.GetValue(creep.Master, m => new System.Runtime.CompilerServices.StrongBox<long>(long.MinValue / 2));
            if (time.tickTimes - last.Value < CoolMS) return;
            last.Value = time.tickTimes;
            var hit = new List<Enemy>();
            old.AOE(Radius, false, e => { if (Hittable(e)) hit.Add((Enemy)e); });
            old.Owner.BroadcastNear(Nova(old, Radius, 0xff3030), old.X, old.Y);
            foreach (var e in hit) e.Damage(creep.Master, time, Damage, false, false, null);
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
