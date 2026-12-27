using System;
using wServer.realm;
using wServer.realm.entities;
using static wServer.logic.behaviors.AllyWaits;
using db;

namespace wServer.logic.behaviors
{
    internal class AllySculpture : AllyAttack
    {
        private const float ChiselReach = 2, FollowSpeed = 15, FollowGap = 0.5f, RoughSpread = 16, FineSpread = 4;
        private const int VolleyMS = 200, Broken = 4;
        private static readonly string[] Styles = { "Unbroken", "Break1", "Break2", "Break3", "Broken" };
        private readonly int stepMS;

        public AllySculpture(int stepMS)
        {
            this.stepMS = stepMS;
        }

        private sealed class Ice : Timer
        {
            public int Step, Chiselled;
        }

        protected override void Act(Creep creep, RealmTime time, ref object state)
        {
            var t = state as Ice;
            if (t == null)
            {
                state = t = new Ice();
                creep.SetPresentationStyle(Styles[0], time);
            }
            bool near = t.Step < Broken && creep.GetNearestEntity(ChiselReach, true) != null;
            if (near && (t.Chiselled += time.thisTickTimes) >= stepMS)
            {
                t.Chiselled -= stepMS;
                creep.SetPresentationStyle(Styles[++t.Step], time);
            }
            if (t.Step == Broken) Follow(creep, time);
            t.Next = Math.Max(0, t.Next - time.thisTickTimes);
            if (t.Next > 0 || (t.Step < Broken && !near)) return;
            int shards = 2;
            if (t.Step < Broken)
            {
                int roll = Random.Next(100);
                shards = roll < 17 ? 0 : roll < 54 ? 1 : roll < 84 ? 2 : 3;
            }
            var first = creep.Projectile(0);
            var target = first == null ? null : creep.GetNearestEntity(Creep.Range(first), false, Hittable) as Enemy;
            if (target == null) return;
            t.Next = Wait(VolleyMS);
            float aim = (float)Math.Atan2(target.Y - creep.Y, target.X - creep.X), spread = t.Step < Broken ? RoughSpread : FineSpread;
            for (int i = 0; i < shards; i++)
            {
                var shot = creep.Projectile(Random.Next(3)) ?? first;
                float off = (float)(Random.NextDouble() * 2 - 1) * spread * (float)Math.PI / 180;
                creep.Fire(time, shot.BulletType, aim + off, shot.MinDamage + creep.BonusFor(shot.BulletType));
            }
        }

        private static void Follow(Creep creep, RealmTime time)
        {
            float dx = creep.Master.X - creep.X, dy = creep.Master.Y - creep.Y, dist = (float)Math.Sqrt(dx * dx + dy * dy);
            if (dist <= FollowGap) return;
            float step = Math.Min(dist - FollowGap, FollowSpeed * time.thisTickTimes / 1000f);
            creep.Move(creep.X + dx / dist * step, creep.Y + dy / dist * step);
            creep.UpdateCount++;
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
