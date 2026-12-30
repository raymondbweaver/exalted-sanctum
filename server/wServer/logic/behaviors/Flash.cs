using wServer.networking.svrPackets;
using wServer.realm;

namespace wServer.logic.behaviors
{
    internal class Flash : Behavior
    {

        private readonly uint color;
        private readonly float flashPeriod;
        private readonly int flashRepeats;

        public Flash(uint color, double flashPeriod, int flashRepeats)
        {
            this.color = color;
            this.flashPeriod = (float) flashPeriod;
            this.flashRepeats = flashRepeats;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            Fx.Flash(host, flashPeriod, flashRepeats, 0xff000000 | color);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
