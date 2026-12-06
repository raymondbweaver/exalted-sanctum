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
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Flashing,
                PosA = new Position {X = flashPeriod, Y = flashRepeats},
                TargetId = host.Id,
                Color = new ARGB(0xff000000 | color)
            }, null);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
