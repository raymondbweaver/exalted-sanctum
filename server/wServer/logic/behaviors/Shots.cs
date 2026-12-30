using System;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{
    internal static class Shots
    {
        public static double Cos(double degrees) { return Math.Cos(degrees * Math.PI / 180); }
        public static double Sin(double degrees) { return Math.Sin(degrees * Math.PI / 180); }

        internal static void Fan(Entity host, RealmTime time, int id, double centre, int count = 1, double gap = 0, bool turning = false)
        {
            At(host, time, id, host.X, host.Y, centre, count, gap, turning);
        }

        internal static void First(Entity host, RealmTime time, int id, double first, int count = 1, double gap = 0, bool turning = false)
        {
            At(host, time, id, host.X, host.Y, first + gap * (count - 1) / 2, count, gap, turning);
        }

        internal static double Aimed(Entity host, RealmTime time, int id, int count = 1, double gap = 0, double range = 20, double offset = 0)
        {
            double angle = Aim(host, range) + offset;
            if (!double.IsNaN(angle)) Fan(host, time, id, angle, count, gap);
            return angle;
        }

        internal static double Angle(Entity from, Entity to) { return Math.Atan2(to.Y - from.Y, to.X - from.X) * 180 / Math.PI; }

        internal static double Angle(Entity from, Position to) { return Math.Atan2(to.Y - from.Y, to.X - from.X) * 180 / Math.PI; }

        internal static double Angle(Position from, Entity to) { return Math.Atan2(to.Y - from.Y, to.X - from.X) * 180 / Math.PI; }

        internal static double Aim(Entity host, double range)
        {
            var p = host.GetNearestEntity(range, null);
            return p == null ? double.NaN : Angle(host, p);
        }

        internal static void At(Entity host, RealmTime time, int id, double x, double y, double centre, int count = 1, double gap = 0,
            bool turning = false, bool afterMove = false)
        {
            ProjectileDesc desc = host.ObjectDesc.ProjectileById(id);
            if (desc == null || host.Owner == null) return;
            int dmg = Enemy.ScaleShot(host, wServer.logic.Behavior.Random.Next(desc.MinDamage, desc.MaxDamage));
            double rad = centre * Math.PI / 180, step = gap * Math.PI / 180;
            double start = rad - step * (count - 1) / 2;
            Action<Position> fire = at =>
            {
                double from = start;
                int shots = DazedVolley.Cut(host, count, step, turning, ref from);
                byte first = 0;
                for (int i = 0; i < shots; i++)
                {
                    Projectile prj = host.CreateProjectile(desc, host.ObjectType, dmg, time.tickTimes, at, (float) (from + step * i));
                    host.Owner.EnterWorld(prj);
                    if (i == 0) first = prj.ProjectileId;
                }
                host.Owner.BroadcastPacket(new MultiShootPacket
                {
                    BulletId = first, OwnerId = host.Id, Position = at, Angle = (float) from, Damage = (short) dmg,
                    BulletType = (byte) desc.BulletType, AngleIncrement = (float) step, NumShots = (byte) shots
                }, null);
            };
            if (afterMove) ShotStart.Fire(host, true, fire);
            else ShotStart.Fire(host, desc, x, y, fire);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
