using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{

    internal class ShareHealth : Behavior
    {

        private readonly ushort target;
        private readonly double dist;

        public ShareHealth(string target, double dist = 40)
        {
            this.target = BehaviorDb.InitGameData.IdToObjectType[target];
            this.dist = dist;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var me = host as Enemy;
            if (me == null || me.Owner == null) return;
            int lost = me.MaxHP - me.HP;
            if (lost <= 0) return;
            me.HP = me.MaxHP;
            me.UpdateCount++;
            var to = host.GetNearestEntity(dist, target) as Enemy;
            if (to == null || to.Owner == null) return;
            me.DamageCounter.TransferTo(to.DamageCounter);
            to.HP -= lost;
            to.UpdateCount++;
            if (to.HP <= 0) to.Death(time);
        }
    }

    internal static class AxisHeading
    {
        private static readonly ConditionalWeakTable<Entity, StrongBox<double>> ways = new ConditionalWeakTable<Entity, StrongBox<double>>();

        public static void Set(Entity host, double way) { ways.GetOrCreateValue(host).Value = way; }

        public static double? Get(Entity host)
        {
            StrongBox<double> way;
            return ways.TryGetValue(host, out way) ? way.Value : (double?)null;
        }
    }

    internal class ChargeAxis : Behavior
    {

        private readonly float speed, range, leash;
        private readonly int legMs;

        private sealed class Leg { public int Left; public bool AlongX; }

        public ChargeAxis(double speed, double range, int legMs = 1000, double leash = 11)
        {
            this.speed = (float)speed;
            this.range = (float)range;
            this.legMs = legMs;
            this.leash = (float)leash;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Leg();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var leg = state as Leg ?? new Leg();
            state = leg;
            leg.Left -= time.thisTickTimes;
            if (host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            Entity player = host.GetNearestEntity(range, null);
            if (player == null)
            {
                leg.Left = 0;
                return;
            }
            if (leg.Left <= 0)
            {
                leg.AlongX = Math.Abs(player.X - host.X) >= Math.Abs(player.Y - host.Y);
                leg.Left = legMs;
            }
            var enemy = host as Enemy;
            float home = enemy == null ? (leg.AlongX ? host.X : host.Y) : (leg.AlongX ? enemy.SpawnPoint.X : enemy.SpawnPoint.Y);
            float at = leg.AlongX ? host.X : host.Y;
            float to = Math.Max(home - leash, Math.Min(home + leash, leg.AlongX ? player.X : player.Y));
            float d = to - at, step = host.GetSpeed(speed) * time.thisTickTimes / 1000f;
            if (Math.Abs(d) < 1e-3f) return;
            float move = Math.Sign(d) * Math.Min(Math.Abs(d), step);
            if (leg.AlongX) host.ValidateAndMove(host.X + move, host.Y);
            else host.ValidateAndMove(host.X, host.Y + move);
            host.UpdateCount++;
            AxisHeading.Set(host, leg.AlongX ? (move > 0 ? 0 : Math.PI) : (move > 0 ? Math.PI / 2 : -Math.PI / 2));
        }
    }

    internal class TowerFirstCharge : Behavior
    {

        public const int OutMs = 1630, BackMs = 1200, TotalMs = OutMs + BackMs;
        private const double OutTps = 7, BackTps = 5;

        private sealed class Progress { public int Ms; public bool West; }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Progress { West = Random.Next(7) >= 5 };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var p = state as Progress;
            if (p == null || p.Ms >= TotalMs) return;
            int from = p.Ms, to = Math.Min(TotalMs, p.Ms + time.thisTickTimes);
            p.Ms = to;
            if (host.HasConditionEffect(ConditionEffects.Paralyzed)) return;
            double d = (At(to) - At(from));
            if (p.West) host.ValidateAndMove(host.X - (float) d, host.Y);
            else host.ValidateAndMove(host.X, host.Y - (float) d);
            host.UpdateCount++;
            AxisHeading.Set(host, (p.West ? Math.PI : -Math.PI / 2) + (d < 0 ? Math.PI : 0));
        }

        private static double At(int ms)
        {
            return ms <= OutMs ? OutTps * ms / 1000 : OutTps * OutMs / 1000 - BackTps * (ms - OutMs) / 1000;
        }
    }

    internal class TossAlongHeading : Behavior
    {

        private const int TossMs = 1600;

        private readonly ushort child;
        private readonly double range, angle;

        public TossAlongHeading(string child, double range, double angle = 0)
        {
            this.child = BehaviorDb.InitGameData.IdToObjectType[child];
            this.range = range;
            this.angle = angle * Math.PI / 180;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null) return;
            double way = (AxisHeading.Get(host) ?? Random.Next(4) * Math.PI / 2) + angle;
            var target = new Position { X = host.X + (float)(range * Math.Cos(way)), Y = host.Y + (float)(range * Math.Sin(way)) };
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.BeachBall,
                Color = new ARGB(child),
                TargetId = host.Id,
                PosA = target,
                PosB = new Position { X = host.X, Y = host.Y },
                Duration = TossMs / 1000f
            }, null);
            host.Owner.Timers.Add(new WorldTimer(TossMs, (world, t) =>
            {
                Entity entity = Entity.Resolve(world.Manager, child);
                entity.Move(target.X, target.Y);
                if (entity is Enemy && host is Enemy) (entity as Enemy).Terrain = (host as Enemy).Terrain;
                world.EnterWorld(entity);
            }));
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class PlaceOnPlayer : Behavior
    {

        private readonly ushort child;
        private readonly double range;
        private readonly int coolDownOffset;
        private Cooldown coolDown;

        public PlaceOnPlayer(string child, double range, Cooldown coolDown = new Cooldown(), int coolDownOffset = 0)
        {
            this.child = BehaviorDb.InitGameData.IdToObjectType[child];
            this.range = range;
            this.coolDown = coolDown.Normalize();
            this.coolDownOffset = coolDownOffset;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = Cooldown.OnEntry(coolDownOffset, time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state;
            if (Cooldown.Elapse(ref cool, time))
            {
                if (host.HasConditionEffect(ConditionEffects.Stunned)) return;
                Entity en = host.GetNearestEntity(range, null);
                if (en == null) return;
                var target = new Position { X = en.X, Y = en.Y };
                host.Owner.Timers.Add(new WorldTimer(0, (world, t) =>
                {
                    Entity entity = Entity.Resolve(world.Manager, child);
                    entity.Move(target.X, target.Y);
                    if (entity is Enemy && host is Enemy) (entity as Enemy).Terrain = (host as Enemy).Terrain;
                    world.EnterWorld(entity);
                }));
                cool = Cooldown.Rearm(cool, coolDown.Next(Random), time);
            }
            state = cool;
        }
    }

    internal class ShootFromSquare : Behavior, IShootsProjectiles
    {
        private readonly double radius, gap, angleOffset;
        private readonly int count, projectileIndex, coolDownOffset;
        private readonly bool ring;
        private readonly Cooldown coolDown;

        private sealed class S { public int Cool; public float X, Y; public double Heading; }

        public ShootFromSquare(double radius, int count, double gap, int projectileIndex, double angleOffset, Cooldown coolDown, bool ring = false,
            int coolDownOffset = 0)
        {
            this.radius = radius;
            this.count = count;
            this.gap = gap;
            this.projectileIndex = projectileIndex;
            this.angleOffset = angleOffset * Math.PI / 180;
            this.coolDown = coolDown.Normalize();
            this.ring = ring;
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
            ProjectileDesc desc = host.ObjectDesc.ProjectileById(projectileIndex);
            if (desc != null)
            {
                double centre = s.Heading + angleOffset;
                ShotStart.Fire(host, desc, p =>
                {
                    for (int k = 0; k < (ring ? 8 : 4); k++)
                    {
                        double a = centre + (k < 4 ? Math.PI / 4 : 0) + (k % 4) * Math.PI / 2, r = k < 4 ? Math.Sqrt(2) : 1;
                        var from = new Position { X = p.X + (float)(r * Math.Cos(a)), Y = p.Y + (float)(r * Math.Sin(a)) };
                        ShootVolleys.Fire(host, time, from, centre, projectileIndex, count, gap);
                    }
                });
            }
            s.Cool = Cooldown.Rearm(s.Cool, coolDown.Next(Random), time);
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
