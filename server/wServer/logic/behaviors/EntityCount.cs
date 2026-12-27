using wServer.realm;
using System.Linq;

namespace wServer.logic.behaviors
{
    internal abstract class EntityCount : ConditionalBehavior
    {

        private readonly ushort target;
        private readonly double dist;
        protected readonly int Amount;

        protected EntityCount(string target, double dist, int amount)
        {
            this.target = BehaviorDb.InitGameData.IdToObjectType[target];
            this.dist = dist;
            Amount = amount;
        }

        protected int Near(Entity host)
        {
            return host.GetNearestEntities(dist, target).Count();
        }
    }

    internal class EntityCountLessThan : EntityCount
    {
        public EntityCountLessThan(string target, double dist, int amount)
            : base(target, dist, amount)
        {
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            Result = Near(host) < Amount;
        }
    }

    internal class EntityCountGreaterThan : EntityCount
    {
        public EntityCountGreaterThan(string target, double dist, int amount)
            : base(target, dist, amount)
        {
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            Result = Near(host) > Amount;
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
