using System;
using System.Collections.Generic;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{

    internal class OozePuddle : Behavior
    {
        private readonly float landRadius, radius;
        private readonly int landDamage, damage, periodMs, ticks, effectMs, lifeMs;
        private readonly ConditionEffectIndex effect;

        private sealed class Clock { public int Age, Next, Done; }

        public OozePuddle(double landRadius, int landDamage, double radius, int damage, int periodMs, int ticks,
            ConditionEffectIndex effect, int effectMs, int lifeMs)
        {
            this.landRadius = (float)landRadius;
            this.landDamage = landDamage;
            this.radius = (float)radius;
            this.damage = damage;
            this.periodMs = periodMs;
            this.ticks = ticks;
            this.effect = effect;
            this.effectMs = effectMs;
            this.lifeMs = lifeMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Clock();
            Blast(host, landRadius, landDamage, null, 0);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var c = state as Clock;
            if (c == null) return;
            c.Age += time.thisTickTimes;
            if (c.Age >= lifeMs)
            {
                host.Owner?.LeaveWorld(host);
                return;
            }
            if (c.Done >= ticks) return;
            c.Next -= time.thisTickTimes;
            if (c.Next > 0) return;
            c.Next += periodMs;
            c.Done++;
            Blast(host, radius, damage, effect, effectMs);
        }

        private static void Blast(Entity host, float radius, int damage, ConditionEffectIndex? effect, int effectMs)
        {
            World world = host.Owner;
            if (world == null) return;
            var at = new Position { X = host.X, Y = host.Y };
            world.BroadcastPacket(new AOEPacket
            {
                Position = at, Radius = radius, Damage = (ushort)damage, Effects = effect ?? 0, EffectDuration = effectMs / 1000f,
                OriginType = host.ObjectType, Color = -1, ArmorPierce = true
            }, null);
            world.FoesAOE(at, radius, p =>
            {
                p.Damage(damage, host as Character, true);
                if (effect != null) (p as Entity)?.ApplyConditionEffect(new ConditionEffect { Effect = effect.Value, DurationMS = effectMs });
            });
        }
    }

    internal class StepToss : Behavior
    {
        private const int TossMs = 1600;
        private readonly ushort child;
        private readonly double stepDeg, minRange, maxRange;
        private readonly Cooldown coolDown;
        private readonly int coolDownOffset;

        public StepToss(string child, double stepDeg, double minRange, double maxRange, Cooldown coolDown, int coolDownOffset = 0)
        {
            this.child = BehaviorDb.InitGameData.IdToObjectType[child];
            this.stepDeg = stepDeg;
            this.minRange = minRange;
            this.maxRange = maxRange;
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
            if (Cooldown.Elapse(ref cool, time) && !host.HasConditionEffect(ConditionEffects.Stunned))
            {
                int steps = Math.Max(1, (int)Math.Round(360 / stepDeg));
                double a = Random.Next(steps) * stepDeg * Math.PI / 180;
                double d = minRange + Random.NextDouble() * (maxRange - minRange);
                var target = new Position { X = host.X + (float)(d * Math.Cos(a)), Y = host.Y + (float)(d * Math.Sin(a)) };
                host.Owner.BroadcastPacket(new ShowEffectPacket
                {
                    EffectType = EffectType.Throw, Color = new ARGB(0xffffc600), TargetId = host.Id, PosB = new Position { X = host.X, Y = host.Y }, PosA = target, Duration = TossMs / 1000f
                }, null);
                var enemy = host as Enemy;
                host.Owner.Timers.Add(new WorldTimer(TossMs, (world, t) =>
                {
                    if (world.Enemies == null) return;
                    Entity e = Entity.Resolve(world.Manager, child);
                    e.Move(target.X, target.Y);
                    if (e is Enemy && enemy != null) (e as Enemy).Terrain = enemy.Terrain;
                    world.EnterWorld(e);
                }));
                cool = Cooldown.Rearm(cool, coolDown.Next(Random), time);
            }
            state = cool;
        }
    }

    internal class WeightedFan : Behavior, IShootsProjectiles
    {
        private readonly double radius;
        private readonly int[] ids, counts, weights;
        private readonly double[] gaps;
        private readonly Cooldown coolDown;
        private readonly int coolDownOffset;

        public WeightedFan(double radius, double[][] kinds, Cooldown coolDown, int coolDownOffset = 0)
        {
            this.radius = radius;
            ids = new int[kinds.Length]; counts = new int[kinds.Length]; gaps = new double[kinds.Length]; weights = new int[kinds.Length];
            for (int i = 0; i < kinds.Length; i++)
            {
                ids[i] = (int)kinds[i][0]; counts[i] = (int)kinds[i][1]; gaps[i] = kinds[i][2]; weights[i] = (int)kinds[i][3];
            }
            this.coolDown = coolDown.Normalize();
            this.coolDownOffset = coolDownOffset;
        }

        public IEnumerable<int> ProjectileIds { get { return ids; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = Cooldown.OnEntry(coolDownOffset, time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state;
            if (Cooldown.Elapse(ref cool, time))
            {
                Entity player = host.GetNearestEntity(radius, null);
                if (player == null || host.HasConditionEffect(ConditionEffects.Stunned)) { state = 200; return; }
                int total = 0;
                foreach (int w in weights) total += w;
                int roll = Random.Next(total), k = 0;
                while (roll >= weights[k]) { roll -= weights[k]; k++; }
                ShootVolleys.Fire(host, time, p => Math.Atan2(player.Y - p.Y, player.X - p.X), ids[k], counts[k], gaps[k]);
                cool = Cooldown.Rearm(cool, coolDown.Next(Random), time);
            }
            state = cool;
        }
    }

    internal class PairAround : Behavior, IShootsProjectiles
    {
        private readonly double radius, minSpread, maxSpread;
        private readonly int projectile, coolDownOffset;
        private readonly Cooldown coolDown;

        public PairAround(double radius, int projectile, double minSpread, double maxSpread, Cooldown coolDown, int coolDownOffset = 0)
        {
            this.radius = radius;
            this.projectile = projectile;
            this.minSpread = minSpread;
            this.maxSpread = maxSpread;
            this.coolDown = coolDown.Normalize();
            this.coolDownOffset = coolDownOffset;
        }

        public IEnumerable<int> ProjectileIds { get { yield return projectile; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = Cooldown.OnEntry(coolDownOffset, time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state;
            if (Cooldown.Elapse(ref cool, time))
            {
                Entity player = host.GetNearestEntity(radius, null);
                if (player == null || host.HasConditionEffect(ConditionEffects.Stunned)) { state = 200; return; }
                double half = (minSpread + Random.NextDouble() * (maxSpread - minSpread)) / 2 * Math.PI / 180;
                ShootVolleys.Fire(host, time, p => CaptureAim.Ahead(p, player, CaptureAim.LeadMs) - half, projectile, 1, 0);
                ShootVolleys.Fire(host, time, p => CaptureAim.Ahead(p, player, CaptureAim.LeadMs) + half, projectile, 1, 0);
                cool = Cooldown.Rearm(cool, coolDown.Next(Random), time);
            }
            state = cool;
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
