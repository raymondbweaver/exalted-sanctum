using wServer.realm;

namespace wServer.logic.behaviors
{
    internal class Order : Behavior
    {

        private readonly ushort children;
        private readonly double range;
        private readonly string targetStateName;
        private State targetState;

        public Order(double range, string children, string targetState)
        {
            this.range = range;
            this.children = BehaviorDb.InitGameData.IdToObjectType[children];
            targetStateName = targetState;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (targetState == null)
                targetState = host.Manager.Behaviors.Definitions[children].Item1.Find(targetStateName);
            foreach (Entity i in host.GetNearestEntities(range, children))
                if (!i.CurrentState.Is(targetState) && Obeys(i, host, range))
                {
                    i.ExitState(time);
                    i.SwitchTo(targetState);
                }
        }

        internal static bool Obeys(Entity child, Entity host, double range)
        {
            double mine = child.DistSqr(host);
            foreach (Entity other in child.GetNearestEntities(range, host.ObjectType))
                if (other != host && other != child && BehaviorMath.Outranks(child.DistSqr(other), other.Id, mine, host.Id))
                    return false;
            return true;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
