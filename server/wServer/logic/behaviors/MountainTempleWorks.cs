using wServer.realm;
using wServer.realm.worlds;

namespace wServer.logic.behaviors
{
    internal class SealTempleHall : Behavior
    {
        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            (host.Owner as MountainTemple)?.Seal();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class CandleFlicker : Behavior
    {
        private const int StepMs = 200;
        private static readonly int[] Sizes = { 210, 210, 210, 210, 220, 220, 230, 240, 250, 265 };

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int left = (state as int? ?? 0) - time.thisTickTimes;
            if (left <= 0)
            {
                left = StepMs;
                int size = Sizes[Random.Next(Sizes.Length)];
                if (host.Size != size)
                {
                    host.Size = size;
                    host.UpdateCount++;
                }
            }
            state = left;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
