using wServer.realm;

namespace wServer.logic.transitions
{
    internal class EntityNotExistsTransition : Transition
    {

        private readonly double dist;
        private readonly ushort target;
        private readonly bool sameOne;

        public EntityNotExistsTransition(string target, double dist, string targetState, bool sameOne = false)
            : base(targetState)
        {
            this.dist = dist;
            this.target = BehaviorDb.InitGameData.IdToObjectType[target];
            this.sameOne = sameOne;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            if (!sameOne) return host.GetNearestEntity(dist, target) == null;
            var first = state as Entity;
            if (first != null) return first.Owner != host.Owner;
            first = host.GetNearestEntity(dist, target);
            state = first;
            return first == null;
        }
    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
