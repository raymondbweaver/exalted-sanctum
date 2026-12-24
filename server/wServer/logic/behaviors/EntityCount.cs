using wServer.realm;
using System.Linq;

namespace wServer.logic.behaviors
{
    internal class EntityCountLessThan : ConditionalBehavior
    {

        private readonly ushort target;
        private readonly int amount;
        private readonly double dist;

        public EntityCountLessThan(string target, double dist, int amount)
        {
            this.target = BehaviorDb.InitGameData.IdToObjectType[target];
            this.dist = dist;
            this.amount = amount;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            Result = host.GetNearestEntities(dist, target).Count() < amount;
        }
    }

    internal class EntityCountGreaterThan : ConditionalBehavior
    {

        private readonly ushort target;
        private readonly int amount;
        private readonly double dist;

        public EntityCountGreaterThan(string target, double dist, int amount)
        {
            this.target = BehaviorDb.InitGameData.IdToObjectType[target];
            this.dist = dist;
            this.amount = amount;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            Result = host.GetNearestEntities(dist, target).Count() > amount;
        }

    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
