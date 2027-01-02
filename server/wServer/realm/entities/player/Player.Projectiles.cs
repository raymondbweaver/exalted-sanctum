using db;
using System;

namespace wServer.realm.entities
{
    public partial class Player
    {
        internal Projectile PlayerShootProjectile(
            byte id, ProjectileDesc desc, ushort objType,
            long time, Position position, float angle, int roll, ItemData data, int slotId = -1)
        {
            projectileId = id;
            return CreateProjectile(desc, objType,
                statsMgr.GetShotDamage(roll),
                time, position, angle, slotId);
        }

        private float[] shotTokens;
        private int[] shotTokensAt;
        private ushort shotWeapon;
        private int refusedShots;
        private long refusedSince;

        internal bool TakeShot(Item item, int kind, int now)
        {
            var budget = item.Budget;
            if (shotTokens == null || shotWeapon != item.ObjectType || shotTokens.Length != budget.Fired.Length)
            {
                shotWeapon = item.ObjectType;
                shotTokens = new float[budget.Fired.Length];
                shotTokensAt = new int[budget.Fired.Length];
                for (int k = 0; k < shotTokens.Length; k++) { shotTokens[k] = float.MaxValue; shotTokensAt[k] = now; }
            }
            float rate = budget.Rate(kind, statsMgr.GetDex(), statsMgr.GetStats(7)) * 1.1f;
            float cap = budget.Burst[kind] + rate * 0.5f + 1;
            shotTokens[kind] = Math.Min(cap, shotTokens[kind] + rate * Math.Max(0, now - shotTokensAt[kind]) / 1000f);
            shotTokensAt[kind] = now;
            if (shotTokens[kind] < 1) return false;
            shotTokens[kind] -= 1;
            return true;
        }

        private const int ShotLagMarginMs = 200;
        private const int ShotLagCapMs = 1500;
        private int moveAppliedMs = -1;
        private int countedRefusals;

        internal void MoveApplied(int arrivedMs) { moveAppliedMs = arrivedMs; }

        internal float ShotStartSlack(int arrivedMs)
        {
            int since = moveAppliedMs < 0 ? ShotLagCapMs : Math.Min(ShotLagCapMs, Math.Max(0, arrivedMs - moveAppliedMs));
            var map = new WorldMoveMap(Owner);
            int tx = (int)X, ty = (int)Y;
            float perMs = WalkSpeedPerMs(walkClock.ElapsedMilliseconds) * Math.Max(1f, map.GroundSpeed(tx, ty)) + map.PushPerMs(tx, ty);
            float slack = 1f + perMs * (since + ShotLagMarginMs);
            if (dashEnd != null) slack += (float)Math.Sqrt((dashEnd.Value.X - X) * (dashEnd.Value.X - X) + (dashEnd.Value.Y - Y) * (dashEnd.Value.Y - Y));
            return slack;
        }

        internal void RefuseShot(string why, bool counts = true, int bulletId = -1)
        {
            long now = Environment.TickCount64;
            if (now - refusedSince > 10000)
            {
                if (refusedShots > 0) log.InfoFormat("{0}: {1} shots refused in 10 s", Name, refusedShots);
                log.InfoFormat("Shot refused for {0}: {1}", Name, why);
                refusedSince = now; refusedShots = 0; countedRefusals = 0;
            }
            refusedShots++;
            var shots = ((IProjectileOwner)this).Projectiles;
            if (bulletId >= 0 && shots[bulletId] != null) { shots[bulletId].Destroy(true); shots[bulletId] = null; }
            if (counts && ++countedRefusals == 100)
            {
                log.WarnFormat("{0} dropped: 100 shots refused in 10 s, the last {1}", Name, why);
                client.Disconnect("shot check: too many refused shots");
            }
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
