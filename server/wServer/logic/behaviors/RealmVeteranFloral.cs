using System;
using System.Collections.Generic;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{

    internal class ShootSpots : Behavior, IShootsProjectiles
    {
        private readonly double radius;
        private readonly int projectileIndex, coolDownOffset;
        private readonly double[][] spots;
        private readonly Cooldown coolDown;

        public ShootSpots(double radius, int projectileIndex, double[][] spots, Cooldown coolDown = new Cooldown(), int coolDownOffset = 0)
        {
            this.radius = radius;
            this.projectileIndex = projectileIndex;
            this.spots = spots;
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
            int cool = state is int ? (int)state : 0;
            if (!Cooldown.Elapse(ref cool, time)) { state = cool; return; }
            Entity player = host.GetNearestEntity(radius, null);
            ProjectileDesc desc = host.ObjectDesc.ProjectileById(projectileIndex);
            if (player == null || desc == null || host.HasConditionEffect(ConditionEffects.Stunned)) { state = LogicTicker.ExaltTickMs; return; }
            double a = Math.Atan2(player.Y - host.Y, player.X - host.X);
            int dmg = Enemy.ScaleShot(host, Random.Next(desc.MinDamage, desc.MaxDamage));
            foreach (var s in spots)
            {
                var pos = new Position
                {
                    X = host.X + (float)(Math.Cos(a) * s[0] - Math.Sin(a) * s[1]),
                    Y = host.Y + (float)(Math.Sin(a) * s[0] + Math.Cos(a) * s[1])
                };
                float angle = (float)(a + s[2] * Math.PI / 180);
                Projectile prj = host.CreateProjectile(desc, host.ObjectType, dmg, time.tickTimes, pos, angle);
                host.Owner.EnterWorld(prj);
                host.Owner.BroadcastPacket(new MultiShootPacket
                {
                    BulletId = prj.ProjectileId, OwnerId = host.Id, Position = pos, Angle = angle, Damage = (short)dmg,
                    BulletType = (byte)desc.BulletType, AngleIncrement = 0, NumShots = 1
                }, null);
            }
            state = Cooldown.Rearm(cool, coolDown.Next(Random), time);
        }
    }

    internal class ThrowBomb : Behavior
    {
        private readonly double range, pairChance;
        private readonly float radius;
        private readonly int damage, flightMs, pairGapMs, colour, thrown;
        private readonly Cooldown coolDown;
        private readonly bool keepBeat;

        private sealed class S { public int Cool; public int Pair = -1; public bool Beating; }

        public ThrowBomb(double range, double radius, int damage, int flightMs, int thrown, int colour, Cooldown coolDown,
            double pairChance = 0, int pairGapMs = 800, bool keepBeat = false)
        {
            this.range = range;
            this.radius = (float)radius;
            this.damage = damage;
            this.flightMs = flightMs;
            this.thrown = thrown;
            this.colour = colour;
            this.coolDown = coolDown.Normalize();
            this.pairChance = pairChance;
            this.pairGapMs = pairGapMs;
            this.keepBeat = keepBeat;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S { Cool = Cooldown.OnEntry(0, time) };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null || host.Owner == null) return;
            if (s.Pair > 0)
            {
                s.Pair -= time.thisTickTimes;
                if (s.Pair <= 0) { Throw(host); s.Pair = -1; }
            }
            if (!Cooldown.Elapse(ref s.Cool, time)) return;
            if (host.HasConditionEffect(ConditionEffects.Stunned) || !Throw(host))
            {
                s.Cool = keepBeat && s.Beating ? Cooldown.Rearm(s.Cool, coolDown.Next(Random), time) : 200;
                return;
            }
            s.Beating = true;
            if (pairChance > 0 && Random.NextDouble() < pairChance) s.Pair = pairGapMs;
            s.Cool = Cooldown.Rearm(s.Cool, coolDown.Next(Random), time);
        }

        private bool Throw(Entity host)
        {
            Entity player = host.GetNearestEntity(range, null);
            if (player == null) return false;
            var at = new Position { X = player.X, Y = player.Y };
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.BeachBall,
                TargetId = host.Id, PosA = at, PosB = new Position { X = host.X, Y = host.Y },
                Color = new ARGB((uint)thrown), Duration = flightMs / 1000f
            }, null);
            host.Owner.Timers.Add(new WorldTimer(flightMs, (w, t) =>
            {
                if (w == null || w.Players == null) return;
                SanctuaryBlast.Burst(w, at, radius, damage, ConditionEffectIndex.Nothing, 0, host, 0, Tuple.Create(colour, false));
            }));
            return true;
        }
    }

    internal class SlamAhead : Behavior
    {
        private readonly float radius, ahead;
        private readonly int damage, effectMs, colour;
        private readonly ConditionEffectIndex effect;

        public SlamAhead(double radius, int damage, ConditionEffectIndex effect, int effectMs, int colour, double ahead = 0)
        {
            this.radius = (float)radius;
            this.damage = damage;
            this.effect = effect;
            this.effectMs = effectMs;
            this.colour = colour;
            this.ahead = (float)ahead;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null) return;
            var at = new Position { X = host.X, Y = host.Y };
            Entity player = ahead > 0 ? host.GetNearestEntity(12, null) : null;
            if (player != null)
            {
                double a = Math.Atan2(player.Y - host.Y, player.X - host.X);
                at = new Position { X = host.X + (float)(Math.Cos(a) * ahead), Y = host.Y + (float)(Math.Sin(a) * ahead) };
            }
            SanctuaryBlast.Burst(host.Owner, at, radius, damage, effect, effectMs, host, 0, Tuple.Create(colour, false));
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
