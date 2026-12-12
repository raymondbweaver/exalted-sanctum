using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.behaviors
{
    public class DamageWindow : Behavior
    {
        private readonly int windowMs;

        private sealed class WindowState
        {
            public long OpenedAt = -1;
        }

        public DamageWindow(int windowMs)
        {
            this.windowMs = windowMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new WindowState();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var st = state as WindowState ?? (WindowState)(state = new WindowState());
            var en = host as Enemy;
            if (en == null || en.Owner == null || en.HP <= 0) return;
            if (st.OpenedAt < 0)
            {
                if (en.HP < en.MaxHP) st.OpenedAt = time.tickTimes;
                return;
            }
            if (time.tickTimes - st.OpenedAt < windowMs) return;
            en.HP = en.MaxHP;
            en.UpdateCount++;
            st.OpenedAt = -1;
        }
    }
}
// Last modified by raymond at 1:04 AM EST December 12th, 2026
