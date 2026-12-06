using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.behaviors
{

    internal class GuardianOrbit : Behavior
    {
        private readonly ushort target;
        private readonly double radius, degPerSec, wobble;
        private readonly int wobbleMs, wobblePeakMs;

        public GuardianOrbit(string target, double radius, double degPerSec, double wobble = 0, int wobbleMs = 1000, int wobblePeakMs = 0)
        {
            this.target = BehaviorDb.InitGameData.IdToObjectType[target];
            this.radius = radius;
            this.degPerSec = degPerSec;
            this.wobble = wobble;
            this.wobbleMs = wobbleMs;
            this.wobblePeakMs = wobblePeakMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0L;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            long ms = (state is long ? (long) state : 0) + time.thisTickTimes;
            state = ms;
            var c = host.GetNearestEntity(30, target);
            if (c == null) return;
            double angle = Math.Atan2(host.Y - c.Y, host.X - c.X) - degPerSec * Math.PI / 180 * time.thisTickTimes / 1000.0;
            double r = radius + wobble * Math.Cos(2 * Math.PI * (ms - wobblePeakMs) / wobbleMs);
            host.Move((float) (c.X + r * Math.Cos(angle)), (float) (c.Y + r * Math.Sin(angle)));
            host.UpdateCount++;
        }
    }

    internal class InvulnerableWindows : Behavior
    {
        private readonly int[] windows;

        public InvulnerableWindows(params int[] windows)
        {
            this.windows = windows;
        }

        private class Clock
        {
            public long Ms;
            public bool On;
        }

        private bool ShutAt(long ms)
        {
            for (int i = 0; i + 1 < windows.Length; i += 2)
                if (ms >= windows[i] && ms < windows[i + 1]) return false;
            return true;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var c = new Clock { On = ShutAt(0) };
            state = c;
            Set(host, c.On);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var c = state as Clock;
            if (c == null) return;
            c.Ms += time.thisTickTimes;
            bool on = ShutAt(c.Ms);
            if (on == c.On) return;
            c.On = on;
            Set(host, on);
        }

        protected override void OnStateExit(Entity host, RealmTime time, ref object state)
        {
            Set(host, false);
        }

        private static void Set(Entity host, bool on)
        {
            host.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Invulnerable, DurationMS = on ? -1 : 0 });
        }
    }

    internal class SplitCross : Behavior, IShootsProjectiles
    {
        private readonly int projectileIndex, count, coolDownOffset;
        private readonly double startAngle, turn;
        private readonly ushort child;
        private readonly Cooldown coolDown;

        private class CrossState
        {
            public int Cool;
            public double Angle;
        }

        public SplitCross(string child, int projectileIndex, int count, double startAngle, double turn, Cooldown coolDown, int coolDownOffset = 0)
        {
            this.child = BehaviorDb.InitGameData.IdToObjectType[child];
            this.projectileIndex = projectileIndex;
            this.count = count;
            this.startAngle = startAngle;
            this.turn = turn;
            this.coolDown = coolDown.Normalize();
            this.coolDownOffset = coolDownOffset;
        }

        public IEnumerable<int> ProjectileIds { get { yield return projectileIndex; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new CrossState { Cool = Cooldown.OnEntry(coolDownOffset, time), Angle = startAngle };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as CrossState;
            if (s == null || !Cooldown.Elapse(ref s.Cool, time)) return;
            s.Cool = Cooldown.Rearm(s.Cool, coolDown.Next(Random), time);
            if (host.Owner == null || host.HasConditionEffect(ConditionEffects.Stunned) || host.GetNearestEntity(25, null) == null) return;
            ProjectileDesc desc = host.ObjectDesc.ProjectileById(projectileIndex);
            if (desc == null) return;
            int dmg = Enemy.ScaleShot(host, Random.Next(desc.MinDamage, desc.MaxDamage));
            double first = s.Angle * Math.PI / 180, step = 2 * Math.PI / count;
            s.Angle += turn;
            ShotStart.Fire(host, desc, pos =>
            {
                double reach = desc.Speed / 10.0 * desc.LifetimeMS / 1000.0;
                byte prjId = 0;
                var ends = new List<Position>();
                for (int i = 0; i < count; i++)
                {
                    double a = first + step * i;
                    Projectile prj = host.CreateProjectile(desc, host.ObjectType, dmg, time.tickTimes, pos, (float) a);
                    host.Owner.EnterWorld(prj);
                    if (i == 0) prjId = prj.ProjectileId;
                    ends.Add(new Position { X = pos.X + (float) (reach * Math.Cos(a)), Y = pos.Y + (float) (reach * Math.Sin(a)) });
                }
                host.Owner.BroadcastPacket(new MultiShootPacket
                {
                    BulletId = prjId, OwnerId = host.Id, Position = pos, Angle = (float) first, Damage = (short) dmg,
                    BulletType = (byte) desc.BulletType, AngleIncrement = (float) step, NumShots = (byte) count,
                }, null);
                ushort type = child;
                host.Owner.Timers.Add(new WorldTimer(desc.LifetimeMS, (w, t) =>
                {
                    if (w == null || w.Players == null || w.Enemies == null) return;
                    foreach (var at in ends)
                    {
                        if (at.X < 0 || at.Y < 0 || at.X >= w.Map.Width || at.Y >= w.Map.Height) continue;
                        var e = new Enemy(w.Manager, type);
                        e.Move(at.X, at.Y);
                        w.EnterWorld(e);
                    }
                }));
            });
        }
    }

    internal class RandomRing : Behavior, IShootsProjectiles
    {
        private readonly int projectileIndex, count;

        public RandomRing(int projectileIndex, int count)
        {
            this.projectileIndex = projectileIndex;
            this.count = count;
        }

        public IEnumerable<int> ProjectileIds { get { yield return projectileIndex; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = false;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (state is bool && (bool) state || host.Owner == null) return;
            state = true;
            ProjectileDesc desc = host.ObjectDesc.ProjectileById(projectileIndex);
            if (desc == null) return;
            int dmg = Enemy.ScaleShot(host, Random.Next(desc.MinDamage, desc.MaxDamage));
            ShotStart.Fire(host, desc, pos =>
            {
                double first = Random.NextDouble() * 2 * Math.PI, step = 2 * Math.PI / count;
                byte prjId = 0;
                for (int i = 0; i < count; i++)
                {
                    Projectile prj = host.CreateProjectile(desc, host.ObjectType, dmg, time.tickTimes, pos, (float) (first + step * i));
                    host.Owner.EnterWorld(prj);
                    if (i == 0) prjId = prj.ProjectileId;
                }
                host.Owner.BroadcastPacket(new MultiShootPacket
                {
                    BulletId = prjId, OwnerId = host.Id, Position = pos, Angle = (float) first, Damage = (short) dmg,
                    BulletType = (byte) desc.BulletType, AngleIncrement = (float) step, NumShots = (byte) count,
                }, null);
            });
        }
    }

    internal class HealSteps : Behavior
    {
        private readonly double share;
        private readonly int count, coolDownOffset, amount;
        private readonly Cooldown coolDown;

        private class StepState
        {
            public int Cool, Done;
        }

        public HealSteps(double share, int count, Cooldown coolDown, int coolDownOffset = 0, int amount = 0)
        {
            this.share = share;
            this.amount = amount;
            this.count = count;
            this.coolDown = coolDown.Normalize();
            this.coolDownOffset = coolDownOffset;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new StepState { Cool = Cooldown.OnEntry(coolDownOffset, time) };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as StepState;
            var e = host as Enemy;
            if (s == null || e == null || e.Owner == null || s.Done >= count || !Cooldown.Elapse(ref s.Cool, time)) return;
            s.Cool = Cooldown.Rearm(s.Cool, coolDown.Next(Random), time);
            s.Done++;
            if (e.HP >= e.MaxHP) return;
            e.HP = Math.Min(e.HP + (amount > 0 ? amount : Math.Max(1, (int) Math.Round(share * e.MaxHP))), e.MaxHP);
            e.UpdateCount++;
            e.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Trail, TargetId = e.Id, PosA = new Position { X = e.X, Y = e.Y }, Color = new ARGB(0xffffffff)
            }, null);
            e.Owner.BroadcastPacket(new ShowEffectPacket { EffectType = EffectType.Potion, TargetId = e.Id, Color = new ARGB(0xffffffff) }, null);
        }
    }

    internal class HpFloor : Behavior
    {
        private readonly double share;
        private readonly string until, key;

        public HpFloor(double share, string until)
        {
            this.share = share;
            this.until = until;
            key = "HpFloor:" + until;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var e = host as Enemy;
            if (e == null) return;
            if (!host.StateStorage.ContainsKey(key))
                for (var s = host.CurrentState; s != null; s = s.Parent)
                    if (s.Name == until) { host.StateStorage[key] = true; break; }
            e.HpFloor = host.StateStorage.ContainsKey(key) ? 0 : (int) (share * e.MaxHP);
        }
    }

    internal class ThrowMark : Behavior
    {
        private readonly double range, angle;
        private readonly int delayMs;

        public ThrowMark(double range, double angle, int delayMs)
        {
            this.range = range;
            this.angle = angle * Math.PI / 180;
            this.delayMs = delayMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = delayMs;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int left = state is int ? (int) state : -1;
            if (left < 0) return;
            left -= time.thisTickTimes;
            if (left > 0) { state = left; return; }
            state = -1;
            host.Owner?.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Throw, Color = new ARGB(0xffffc600), TargetId = host.Id,
                PosA = new Position { X = host.X + (float) (range * Math.Cos(angle)), Y = host.Y + (float) (range * Math.Sin(angle)) }
            }, null);
        }
    }

    internal class RandomVolleys : Behavior, IShootsProjectiles
    {
        private readonly int projectileIndex, count, coolDownOffset;
        private readonly double step;
        private readonly bool opposite;
        private readonly Cooldown coolDown;

        private class VolleyState
        {
            public int Cool, Done;
            public double Last;
        }

        public RandomVolleys(int projectileIndex, int count, double step, Cooldown coolDown, int coolDownOffset = 0, bool opposite = false)
        {
            this.projectileIndex = projectileIndex;
            this.count = count;
            this.step = step;
            this.opposite = opposite;
            this.coolDown = coolDown.Normalize();
            this.coolDownOffset = coolDownOffset;
        }

        public IEnumerable<int> ProjectileIds { get { yield return projectileIndex; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new VolleyState { Cool = Cooldown.OnEntry(coolDownOffset, time) };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as VolleyState;
            if (s == null || !Cooldown.Elapse(ref s.Cool, time)) return;
            s.Cool = Cooldown.Rearm(s.Cool, coolDown.Next(Random), time);
            if (host.Owner == null || host.HasConditionEffect(ConditionEffects.Stunned) || host.GetNearestEntity(25, null) == null) return;
            ProjectileDesc desc = host.ObjectDesc.ProjectileById(projectileIndex);
            if (desc == null) return;
            double deg = opposite && s.Done % 2 == 1 ? s.Last + 180 : Random.Next((int) Math.Round(360 / step)) * step;
            s.Last = deg;
            s.Done++;
            int dmg = Enemy.ScaleShot(host, Random.Next(desc.MinDamage, desc.MaxDamage));
            ShotStart.Fire(host, desc, pos =>
            {
                double first = deg * Math.PI / 180, inc = 2 * Math.PI / count;
                byte prjId = 0;
                for (int i = 0; i < count; i++)
                {
                    Projectile prj = host.CreateProjectile(desc, host.ObjectType, dmg, time.tickTimes, pos, (float) (first + inc * i));
                    host.Owner.EnterWorld(prj);
                    if (i == 0) prjId = prj.ProjectileId;
                }
                host.Owner.BroadcastPacket(new MultiShootPacket
                {
                    BulletId = prjId, OwnerId = host.Id, Position = pos, Angle = (float) first, Damage = (short) dmg,
                    BulletType = (byte) desc.BulletType, AngleIncrement = (float) inc, NumShots = (byte) count,
                }, null);
            });
        }
    }

    internal class SetMark : Behavior
    {
        private readonly string key;

        public SetMark(string key)
        {
            this.key = key;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            host.StateStorage[key] = true;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }
}

namespace wServer.logic.transitions
{
    internal class HpLessOpenTransition : Transition
    {
        private readonly double threshold;

        public HpLessOpenTransition(double threshold, string targetState)
            : base(targetState)
        {
            this.threshold = threshold;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            var enemy = host as Enemy;
            return enemy != null && enemy.MaxHP > 0 && (double) enemy.HP / enemy.MaxHP < threshold
                && !enemy.HasConditionEffect(ConditionEffects.Invulnerable);
        }
    }

    internal class SkipTransition : Transition
    {
        private readonly string key;

        public SkipTransition(string key, string targetState)
            : base(targetState)
        {
            this.key = key;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            return host.StateStorage.Remove(key);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
