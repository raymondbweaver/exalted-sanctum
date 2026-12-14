using System;
using System.Collections.Generic;
using wServer.realm;
using db;

namespace wServer.logic.behaviors
{
    internal class ShootToward : Behavior, IShootsProjectiles
    {
        private readonly ushort target;
        private readonly double range;
        private readonly int projectileIndex;
        private readonly int count;
        private readonly double gap;
        private readonly bool bothWays;
        private readonly bool away;
        private readonly int coolDownOffset;
        private readonly Cooldown coolDown;

        public ShootToward(string target, double range, int projectileIndex = 0, int count = 1, double gap = 0, bool bothWays = false,
            Cooldown coolDown = new Cooldown(), int coolDownOffset = 0, bool away = false)
        {
            this.target = BehaviorDb.InitGameData.IdToObjectType[target];
            this.range = range;
            this.projectileIndex = projectileIndex;
            this.count = count;
            this.gap = gap;
            this.bothWays = bothWays;
            this.away = away;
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
            int cool = (int) state - time.thisTickTimes;
            if (cool > 0)
            {
                state = cool;
                return;
            }
            Entity at = host.GetNearestEntity(range, target);
            if (host.HasConditionEffect(ConditionEffects.Stunned) || at == null)
            {
                state = 0;
                return;
            }
            if (!away)
                ShootVolleys.Fire(host, time, p => Math.Atan2(at.Y - p.Y, at.X - p.X), projectileIndex, count, gap);
            if (bothWays || away)
                ShootVolleys.Fire(host, time, p => Math.Atan2(at.Y - p.Y, at.X - p.X) + Math.PI, projectileIndex, count, gap);
            state = cool + coolDown.Next(Random);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
