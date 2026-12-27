using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{
    internal class ShootVolleys : Behavior, IShootsProjectiles
    {
        public struct Volley
        {
            public readonly int Projectile, Count;
            public readonly double Gap, AngleOffset;

            public Volley(int projectile, int count = 1, double gap = 0, double angleOffset = 0)
            {
                Projectile = projectile;
                Count = count;
                Gap = gap;
                AngleOffset = angleOffset;
            }
        }

        private readonly double radius;
        private readonly Volley[] volleys;
        private readonly int coolDownOffset;
        private readonly Cooldown coolDown;
        private readonly int leadMs;
        private readonly bool beat;

        public ShootVolleys(double radius, Volley[] volleys, Cooldown coolDown, int coolDownOffset = 0, int leadMs = 0, bool beat = false)
        {
            this.leadMs = leadMs;
            this.beat = beat;
            this.radius = radius;
            this.volleys = volleys;
            this.coolDown = coolDown.Normalize();
            this.coolDownOffset = coolDownOffset;
        }

        public IEnumerable<int> ProjectileIds { get { return volleys.Select(v => v.Projectile); } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = Cooldown.OnEntry(beat ? Random.Next(coolDown.Next(Random)) : coolDownOffset, time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int) state - time.thisTickTimes;
            if (cool > 0)
            {
                state = cool;
                return;
            }
            Entity player = host.GetNearestEntity(radius, null);
            if (host.HasConditionEffect(ConditionEffects.Stunned) || player == null)
            {
                state = beat ? cool + coolDown.Next(Random) : 0;
                return;
            }
            foreach (Volley v in volleys)
            {
                double offset = v.AngleOffset*Math.PI/180;
                Fire(host, time, p => CaptureAim.Ahead(p, player, leadMs) + offset, v.Projectile, v.Count, v.Gap);
            }
            state = cool + coolDown.Next(Random);
        }

        internal static void Fire(Entity host, RealmTime time, Position pos, double angle, int projectile, int count, double gap,
            bool turning = false)
        {
            ProjectileDesc desc = host.ObjectDesc.ProjectileById(projectile);
            if (desc == null) return;
            ShotStart.Fire(host, desc, pos.X, pos.Y, p => Emit(host, time, desc, p, angle, count, gap, turning));
        }

        internal static void Fire(Entity host, RealmTime time, Func<Position, double> aim, int projectile, int count, double gap,
            bool turning = false)
        {
            ProjectileDesc desc = host.ObjectDesc.ProjectileById(projectile);
            if (desc == null) return;
            ShotStart.Fire(host, desc, count, gap * Math.PI / 180, p => Emit(host, time, desc, p, aim(p), count, gap, turning));
        }

        private static void Emit(Entity host, RealmTime time, ProjectileDesc desc, Position pos, double angle, int count, double gap, bool turning)
        {
            int dmg = host is Character
                ? (host as Character).Random.Next(desc.MinDamage, desc.MaxDamage)
                : Random.Next(desc.MinDamage, desc.MaxDamage);
            dmg = Enemy.ScaleShot(host, dmg);
            double step = count == 1 ? 0 : gap*Math.PI/180;
            double start = angle - step*(count - 1)/2;
            int shots = DazedVolley.Cut(host, count, step, turning, ref start);
            byte first = 0;
            for (int i = 0; i < shots; i++)
            {
                Projectile prj = host.CreateProjectile(desc, host.ObjectType, dmg, time.tickTimes, pos, (float) (start + step*i));
                host.Owner.EnterWorld(prj);
                if (i == 0) first = prj.ProjectileId;
            }
            host.Owner.BroadcastPacket(new MultiShootPacket
            {
                BulletId = first,
                OwnerId = host.Id,
                Position = pos,
                Angle = (float) start,
                Damage = (short) dmg,
                BulletType = (byte) desc.BulletType,
                AngleIncrement = (float) step,
                NumShots = (byte) shots,
            }, null);
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
