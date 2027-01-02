using System;
using System.Collections.Generic;
using wServer.realm.entities;
using db;

namespace wServer.realm
{
    public partial class Entity
    {
        internal const int ShotKeepMs = 5000;
        private struct RetiredShot { public Projectile Shot; public long At; public World World; }
        private static readonly Queue<RetiredShot> retiredShots = new Queue<RetiredShot>();

        internal static void RetireShot(Projectile shot, World world)
        {
            long now = Environment.TickCount64;
            lock (retiredShots)
            {
                retiredShots.Enqueue(new RetiredShot { Shot = shot, At = now, World = world });
                while (retiredShots.Count > 0 && now - retiredShots.Peek().At >= ShotKeepMs)
                {
                    var old = retiredShots.Dequeue().Shot;
                    var owner = old.ProjectileOwner == null ? null : old.ProjectileOwner.Self;
                    if (owner != null) owner.ReleaseShot(old);
                }
            }
        }

        internal static void ForgetRetiredShots(World world)
        {
            lock (retiredShots)
                for (int n = retiredShots.Count; n > 0; n--)
                {
                    var old = retiredShots.Dequeue();
                    if (old.World != world) { retiredShots.Enqueue(old); continue; }
                    old.Shot.ProjectileOwner?.Self?.ReleaseShot(old.Shot);
                }
        }

        protected virtual void ReleaseShot(Projectile shot)
        {
            if (projectiles != null && projectiles[shot.ProjectileId] == shot) projectiles[shot.ProjectileId] = null;
        }

        internal virtual float ShotSpeedMult { get { return 1f; } }
        internal virtual float ShotLifeMult { get { return 1f; } }

        public Projectile CreateProjectile(ProjectileDesc desc, ushort container, int dmg, long time, Position pos,
            float angle, int slotId = -1)
        {
            var ret = new Projectile(Manager, desc)
            {
                ProjectileOwner = this,
                ProjectileId = projectileId++,
                SlotId = slotId,
                Container = container,
                Damage = dmg,
                BeginTime = time,
                BeginPos = pos,
                Angle = angle,
                X = pos.X,
                Y = pos.Y
            };
            if (ShotSpeedMult.CompareTo(1f) != 0 || ShotLifeMult.CompareTo(1f) != 0)
                ret.Boost(ShotSpeedMult, ShotLifeMult);
            if (projectiles == null) projectiles = new Projectile[256];
            if (projectiles[ret.ProjectileId] != null)
                projectiles[ret.ProjectileId].Destroy(true);
            projectiles[ret.ProjectileId] = ret;
            return ret;
        }

        public virtual bool HitByProjectile(Projectile projectile, RealmTime time)
        {
            if (ObjectDesc == null)
                return true;
            return ObjectDesc.Enemy || ObjectDesc.Player;
        }

        public virtual void ProjectileHit(Projectile projectile, Entity target)
        {
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
