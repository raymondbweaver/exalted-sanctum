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

        private static State FindState(State state, string name)
        {
            if (state.Name == name) return state;
            State ret;
            foreach (State i in state.States)
            {
                if ((ret = FindState(i, name)) != null)
                    return ret;
            }
            return null;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (targetState == null)
                targetState = FindState(host.Manager.Behaviors.Definitions[children].Item1, targetStateName);
            foreach (Entity i in host.GetNearestEntities(range, children))
                if (!i.CurrentState.Is(targetState) && Obeys(i, host))
                {
                    i.ExitState(time);
                    i.SwitchTo(targetState);
                }
        }

        private bool Obeys(Entity child, Entity host)
        {
            double mine = child.DistSqr(host);
            foreach (Entity other in child.GetNearestEntities(range, host.ObjectType))
                if (other != host && other != child && BehaviorMath.Outranks(child.DistSqr(other), other.Id, mine, host.Id))
                    return false;
            return true;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
