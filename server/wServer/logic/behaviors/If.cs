using wServer.realm;

namespace wServer.logic.behaviors
{
    internal class If : CycleBehavior
    {

        private readonly ConditionalBehavior condition;
        private readonly Behavior[] behaviors;

        public If(ConditionalBehavior condition, params Behavior[] behaviors)
        {
            this.condition = condition;
            this.behaviors = behaviors;
        }

        protected internal override void Resolve(State parent)
        {
            condition.Resolve(parent);
            foreach (var b in behaviors) b.Resolve(parent);
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            condition.OnStateEntry(host, time);
            state = false;
        }

        protected override void OnStateExit(Entity host, RealmTime time, ref object state)
        {
            if (state is bool && (bool) state)
                foreach (var b in behaviors) b.OnStateExit(host, time);
            condition.OnStateExit(host, time);
            state = false;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            condition.Tick(host, time);
            bool was = state is bool && (bool) state;
            bool now = condition.Result;
            if (now && !was)
                foreach (var b in behaviors) b.OnStateEntry(host, time);
            else if (!now && was)
                foreach (var b in behaviors) b.OnStateExit(host, time);
            state = now;
            Status = now ? CycleStatus.InProgress : CycleStatus.NotStarted;
            if (now)
                foreach (var b in behaviors) b.Tick(host, time);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
