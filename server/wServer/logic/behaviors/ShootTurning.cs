using System;
using System.Collections.Generic;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{
    internal class ShootTurning : CycleBehavior, IShootsProjectiles
    {
        private readonly double radius;
        private readonly int count;
        private readonly double shootAngle;
        private readonly int projectileIndex;
        private readonly double startAngle;
        private readonly double turn;
        private readonly bool scatter;
        private readonly int coolDownOffset;
        private readonly Cooldown coolDown;
        private readonly bool unseen;
        private readonly double aimCone;
        private readonly int abreast;
        private readonly bool randomEach;
        private readonly double[] lanes;
        private readonly double jitter;
        private readonly bool aimed;

        private sealed class TurnState
        {
            public int Cool;
            public double Angle;
        }

        public ShootTurning(double radius, int count = 1, double? shootAngle = null, int projectileIndex = 0, double startAngle = 0,
            double turn = 0, bool scatter = false, int coolDownOffset = 0, Cooldown coolDown = new Cooldown(), bool unseen = false,
            double aimCone = 0, int abreast = 1, bool randomEach = false, double[] lanes = null, bool aimed = false, double jitter = 0)
        {
            this.jitter = jitter * Math.PI / 180;
            this.lanes = lanes;
            this.aimed = aimed;
            this.randomEach = randomEach;
            this.aimCone = aimCone * Math.PI / 180;
            this.abreast = Math.Max(1, abreast);
            this.radius = radius;
            this.count = count;
            this.shootAngle = count == 1 ? 0 : (shootAngle ?? 360.0 / count) * Math.PI / 180;
            this.projectileIndex = projectileIndex;
            this.startAngle = startAngle * Math.PI / 180;
            this.turn = turn * Math.PI / 180;
            this.scatter = scatter;
            this.coolDownOffset = coolDownOffset;
            this.coolDown = coolDown.Normalize();
            this.unseen = unseen;
        }

        public IEnumerable<int> ProjectileIds { get { yield return projectileIndex; } }

        private bool Turning { get { return turn != 0 && !randomEach; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new TurnState { Cool = Cooldown.OnEntry(coolDownOffset, time), Angle = startAngle };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var ts = state as TurnState;
            if (ts == null) return;
            Status = CycleStatus.InProgress;
            if (!Cooldown.Elapse(ref ts.Cool, time))
                return;
            if (host.HasConditionEffect(ConditionEffects.Stunned) || !unseen && host.GetNearestEntity(radius, null) == null)
            {
                ts.Cool = 200;
                return;
            }
            ProjectileDesc desc = host.ObjectDesc.ProjectileById(projectileIndex);
            if (desc == null) return;
            int dmg = Enemy.ScaleShot(host, Random.Next(desc.MinDamage, desc.MaxDamage));
            if (randomEach) ts.Angle = Random.NextDouble() * 2 * Math.PI;
            double turnAngle = ts.Angle + (jitter > 0 ? (Random.NextDouble() * 2 - 1) * jitter : 0);
            Entity target = aimCone > 0 || aimed ? host.GetNearestEntity(radius, null) : null;
            ShotStart.Fire(host, desc, count, shootAngle, pos => Emit(host, time, desc, dmg, pos, turnAngle, target));
            if (!scatter) ts.Angle += turn;
            ts.Cool = Cooldown.Rearm(ts.Cool, coolDown.Next(Random), time);
            Status = CycleStatus.Completed;
        }

        private void Emit(Entity host, RealmTime time, ProjectileDesc desc, int dmg, Position pos, double angle, Entity target)
        {
            if (lanes != null)
            {
                double a = aimed && target != null ? Math.Atan2(target.Y - pos.Y, target.X - pos.X) : angle;
                float sx = (float)-Math.Sin(a), sy = (float)Math.Cos(a);
                foreach (double off in lanes)
                    Single(host, time, desc, dmg, new Position { X = pos.X + sx * (float)off, Y = pos.Y + sy * (float)off }, (float)a);
                return;
            }
            if (scatter)
            {
                double aim = target != null ? Math.Atan2(target.Y - pos.Y, target.X - pos.X) : 0;
                for (int i = 0, shots = DazedVolley.Shots(host, count); i < shots; i++)
                {
                    float a = aimCone > 0 && target != null
                        ? (float)(aim + (Random.NextDouble() * 2 - 1) * aimCone)
                        : (float)(Random.NextDouble() * 2 * Math.PI);
                    Single(host, time, desc, dmg, pos, a);
                }
            }
            else if (abreast > 1)
            {
                double first = angle - shootAngle * (count - 1) / 2;
                int shots = DazedVolley.Cut(host, count, shootAngle, turn != 0, ref first);
                for (int i = 0; i < shots; i++)
                {
                    double a = first + shootAngle * i;
                    float sx = (float)-Math.Sin(a), sy = (float)Math.Cos(a);
                    for (int lane = 0; lane < abreast; lane++)
                    {
                        float off = lane - (abreast - 1) / 2f;
                        Single(host, time, desc, dmg, new Position { X = pos.X + sx * off, Y = pos.Y + sy * off }, (float)a);
                    }
                }
            }
            else
                DazedVolley.Send(host, desc, dmg, time, pos, angle - shootAngle * (count - 1) / 2, shootAngle, count, Turning);
        }

        private static void Single(Entity host, RealmTime time, ProjectileDesc desc, int dmg, Position pos, float a)
        {
            Projectile prj = host.CreateProjectile(desc, host.ObjectType, dmg, time.tickTimes, pos, a);
            host.Owner.EnterWorld(prj);
            host.Owner.BroadcastPacket(new MultiShootPacket
            {
                BulletId = prj.ProjectileId, OwnerId = host.Id, Position = pos, Angle = a, Damage = (short)dmg,
                BulletType = (byte)desc.BulletType, AngleIncrement = 0, NumShots = 1,
            }, null);
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
