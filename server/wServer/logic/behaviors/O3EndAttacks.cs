using System;
using System.Collections.Generic;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.logic.behaviors
{

    internal class SplendorBombs : Behavior, IShootsProjectiles
    {
        private static readonly double[] Spots =
        {
            10, 0, 8, 4, 6, -4, -10, 0, -6.5, -2, -6, -6, -5, 3, -2, 7, -2, -2, 0, 10, 0, 2.5, 0, -10, 2, -4, 4, -8, 5, 4
        };
        private static readonly string[] Rocks = { "O3 Rock Red", "O3 Rock Blue", "O3 Rock Orange", "O3 Rock Green" };
        private const double Keep = 18.15, BringIn = 19;

        private readonly int firstMs, everyMs, flightMs, damage, effectMs;
        private readonly float radius;

        private class BombState { public int Cool; public int Burst; }

        public SplendorBombs(int firstMs, int everyMs, int flightMs, double radius, int damage, int effectMs)
        {
            this.firstMs = firstMs;
            this.everyMs = everyMs;
            this.flightMs = flightMs;
            this.radius = (float)radius;
            this.damage = damage;
            this.effectMs = effectMs;
        }

        public IEnumerable<int> ProjectileIds { get { yield return 56; } }

        public static void Spot(int burst, int i, out double dx, out double dy)
        {
            double x = Spots[2 * i], y = Spots[2 * i + 1];
            switch (burst % 4)
            {
                case 1: dx = -x; dy = -y; break;
                case 2: dx = y; dy = x; break;
                case 3: dx = -y; dy = -x; break;
                default: dx = x; dy = y; break;
            }
        }

        public static int SpotCount { get { return Spots.Length / 2; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new BombState { Cool = Cooldown.OnEntry(firstMs, time) };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as BombState;
            if (s == null || !Cooldown.Elapse(ref s.Cool, time)) return;
            s.Cool = Cooldown.Rearm(s.Cool, everyMs, time);
            var w = host.Owner;
            if (w == null || host.HasConditionEffect(ConditionEffects.Stunned)) return;
            int burst = s.Burst++;
            ushort rock;
            w.Manager.GameData.IdToObjectType.TryGetValue(Rocks[burst % 4], out rock);
            float cx, cy;
            OryxSanctuary.RoomCentre(w, out cx, out cy);
            var from = new Position { X = host.X, Y = host.Y };
            ProjectileDesc desc = host.ObjectDesc.ProjectileById(56);
            if (desc != null) SanctuaryShots.Fire(host, desc, Math.PI / 2, 1, 0, time);
            for (int i = 0; i < SpotCount; i++)
            {
                double dx, dy;
                Spot(burst, i, out dx, out dy);
                double x = from.X + dx, y = from.Y + dy, r = Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                if (r > BringIn) continue;
                if (r > Keep)
                {
                    x += (cx - x) / r;
                    y += (cy - y) / r;
                }
                var at = new Position { X = (float)x, Y = (float)y };
                w.BroadcastPacket(new ShowEffectPacket
                {
                    EffectType = EffectType.BeachBall,
                    Color = new ARGB(rock),
                    TargetId = host.Id,
                    PosA = at,
                    PosB = from,
                    Duration = flightMs / 1000f
                }, null);
                w.Timers.Add(new WorldTimer(flightMs - 1, (world, t) =>
                {
                    if (world == null || world.Players == null) return;
                    SanctuaryBlast.Burst(world, at, radius, damage, ConditionEffectIndex.Sick, effectMs, host);
                }));
            }
        }
    }

    internal class StrikeVolley : Behavior, IShootsProjectiles
    {
        private readonly int id, coolDown, coolDownOffset, count;
        private readonly double gap;
        private const double Side = 1, Turn = 15 * Math.PI / 180;

        public StrikeVolley(int id, int coolDown, int coolDownOffset, int count = 1, double gap = 0)
        {
            this.id = id;
            this.coolDown = coolDown;
            this.coolDownOffset = coolDownOffset;
            this.count = count;
            this.gap = gap * Math.PI / 180;
        }

        public IEnumerable<int> ProjectileIds { get { yield return id; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = Cooldown.OnEntry(coolDownOffset, time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state;
            if (!Cooldown.Elapse(ref cool, time)) { state = cool; return; }
            state = Cooldown.Rearm(cool, coolDown, time);
            if (host.Owner == null || host.HasConditionEffect(ConditionEffects.Stunned)) return;
            ProjectileDesc desc = host.ObjectDesc.ProjectileById(id);
            if (desc == null) return;
            float cx, cy;
            OryxSanctuary.RoomCentre(host.Owner, out cx, out cy);
            int dmg = Enemy.ScaleShot(host, Random.Next(desc.MinDamage, desc.MaxDamage + 1));
            ShotStart.Fire(host, desc, o =>
            {
                double aim = Math.Atan2(cy - o.Y, cx - o.X);
                double px = Math.Cos(aim + Math.PI / 2), py = Math.Sin(aim + Math.PI / 2);
                Fire(host, desc, dmg, o.X, o.Y, aim, count, gap, time);
                Fire(host, desc, dmg, o.X + Side * px, o.Y + Side * py, aim - Turn, count, gap, time);
                Fire(host, desc, dmg, o.X - Side * px, o.Y - Side * py, aim + Turn, count, gap, time);
            });
        }

        private static void Fire(Entity host, ProjectileDesc desc, int dmg, double x, double y, double middle, int count, double gap, RealmTime time)
        {
            var pos = new Position { X = (float)x, Y = (float)y };
            double first = middle - gap * (count - 1) / 2;
            byte prjId = 0;
            for (int i = 0; i < count; i++)
            {
                Projectile prj = host.CreateProjectile(desc, host.ObjectType, dmg, time.tickTimes, pos, (float)(first + gap * i));
                host.Owner.EnterWorld(prj);
                if (i == 0) prjId = prj.ProjectileId;
            }
            host.Owner.BroadcastPacket(new MultiShootPacket
            {
                BulletId = prjId, OwnerId = host.Id, Position = pos, Angle = (float)first, Damage = (short)dmg,
                BulletType = (byte)desc.BulletType, AngleIncrement = (float)gap, NumShots = (byte)count,
            }, null);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
