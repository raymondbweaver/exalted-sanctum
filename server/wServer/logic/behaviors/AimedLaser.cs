using System;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{
    internal class AimedLaser : Behavior
    {
        private readonly double range;
        private readonly int warnId, hurtId, delayMs;
        private readonly Cooldown coolDown;
        private readonly double[] offsets;

        private sealed class LaserState
        {
            public int Cool;
            public int Hurt = -1;
            public double Angle;
        }

        public AimedLaser(double range, int warnId, int hurtId, int delayMs, Cooldown coolDown = new Cooldown(), params double[] offsetsDeg)
        {
            this.range = range;
            this.warnId = warnId;
            this.hurtId = hurtId;
            this.delayMs = delayMs;
            this.coolDown = coolDown;
            offsets = offsetsDeg.Length == 0 ? new[] { 0.0 } : offsetsDeg;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new LaserState();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as LaserState;
            if (s == null || host.Owner == null) return;
            if (s.Hurt >= 0)
            {
                s.Hurt -= time.thisTickTimes;
                if (s.Hurt <= 0)
                {
                    s.Hurt = -1;
                    Fire(host, time, hurtId, s.Angle);
                }
            }
            if (s.Cool == int.MaxValue) return;
            s.Cool -= time.thisTickTimes;
            if (s.Cool > 0) return;
            Entity player = host.GetNearestEntity(range, null);
            s.Angle = player != null ? Math.Atan2(player.Y - host.Y, player.X - host.X) : Random.NextDouble() * 2 * Math.PI;
            Fire(host, time, warnId, s.Angle);
            s.Hurt = delayMs;
            s.Cool = coolDown.CoolDown > 0 ? coolDown.Next(Random) : int.MaxValue;
        }

        private void Fire(Entity host, RealmTime time, int id, double angle)
        {
            ProjectileDesc desc = host.ObjectDesc.ProjectileById(id);
            if (desc == null) return;
            int dmg = Enemy.ScaleShot(host, Random.Next(desc.MinDamage, desc.MaxDamage));
            var pos = new Position { X = host.X, Y = host.Y };
            foreach (double off in offsets)
            {
                float a = (float)(angle + off * Math.PI / 180);
                Projectile prj = host.CreateProjectile(desc, host.ObjectType, dmg, time.tickTimes, pos, a);
                host.Owner.EnterWorld(prj);
                host.Owner.BroadcastPacket(new MultiShootPacket
                {
                    BulletId = prj.ProjectileId,
                    OwnerId = host.Id,
                    Position = pos,
                    Angle = a,
                    Damage = (short)dmg,
                    BulletType = (byte)desc.BulletType,
                    AngleIncrement = 0,
                    NumShots = 1,
                }, null);
            }
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
