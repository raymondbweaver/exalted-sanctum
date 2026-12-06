using wServer.networking.svrPackets;
using wServer.realm;

namespace wServer.logic.behaviors
{
    internal class FlashRepeat : Behavior
    {
        private readonly uint color;
        private readonly float flashPeriod;
        private readonly int flashRepeats;
        private readonly int every;
        private readonly int offset;

        public FlashRepeat(uint color, double flashPeriod, int flashRepeats, int every, int offset = 0)
        {
            this.color = color;
            this.flashPeriod = (float) flashPeriod;
            this.flashRepeats = flashRepeats;
            this.every = every;
            this.offset = offset;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = Cooldown.OnEntry(offset, time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int) state - time.thisTickTimes;
            if (cool <= 0)
            {
                host.Owner.BroadcastPacket(new ShowEffectPacket
                {
                    EffectType = EffectType.Flashing,
                    PosA = new Position {X = flashPeriod, Y = flashRepeats},
                    TargetId = host.Id,
                    Color = new ARGB(0xff000000 | color)
                }, null);
                cool += every;
            }
            state = cool;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
