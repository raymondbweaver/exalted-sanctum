using wServer.realm;

namespace wServer.logic.behaviors
{
    internal class Prioritize : Behavior
    {

        private readonly CycleBehavior[] children;

        public Prioritize(params CycleBehavior[] children)
        {
            this.children = children;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = -1;
            foreach (CycleBehavior i in children)
                i.OnStateEntry(host, time);
        }

        private class Hold { public int Child = -1; public long At; }
        private readonly object holdKey = new object();

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int index;
            if (state == null) index = -1;
            else index = (int) state;

            var hold = host.StateStorage.TryGetValue(holdKey, out object h) ? (Hold) h : null;
            int skip = -1;
            if (hold != null && hold.Child >= 0 && !BehaviorMath.Repick(time.tickTimes, hold.At, LogicTicker.ExaltTickMs))
            {
                float hx = host.X, hy = host.Y;
                var c = children[hold.Child];
                c.Tick(host, time);
                if (host.X != hx || host.Y != hy)
                {
                    state = c.Status == CycleStatus.InProgress ? hold.Child : -1;
                    return;
                }
                skip = hold.Child;
                if (index == skip) index = -1;
            }
            if (hold == null) host.StateStorage[holdKey] = hold = new Hold();
            hold.Child = -1;

            if (index < 0)
            {
                index = -1;
                for (int i = 0; i < children.Length; i++)
                {
                    if (i == skip) continue;
                    float x0 = host.X, y0 = host.Y;
                    children[i].Tick(host, time);
                    if (hold.Child < 0 && (host.X != x0 || host.Y != y0)) { hold.Child = i; hold.At = time.tickTimes; }
                    if (children[i].Status == CycleStatus.InProgress)
                    {
                        index = i;
                        break;
                    }
                }
            }
            else
            {
                float x = host.X, y = host.Y;
                children[index].Tick(host, time);
                if (host.X != x || host.Y != y) { hold.Child = index; hold.At = time.tickTimes; }
                if (children[index].Status == CycleStatus.Completed ||
                    children[index].Status == CycleStatus.NotStarted)
                {
                    int done = index;
                    index = -1;
                    if (host.X == x && host.Y == y)
                        for (int i = 0; i < children.Length; i++)
                        {
                            if (i == done || i == skip) continue;
                            float x1 = host.X, y1 = host.Y;
                            children[i].Tick(host, time);
                            if (hold.Child < 0 && (host.X != x1 || host.Y != y1)) { hold.Child = i; hold.At = time.tickTimes; }
                            if (children[i].Status == CycleStatus.InProgress)
                            {
                                index = i;
                                break;
                            }
                        }
                }
            }

            state = Boxed(index);
        }
    }
}
// Last modified by raymond at 6:56 AM EST December 7th, 2026
