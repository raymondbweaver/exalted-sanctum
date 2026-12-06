using wServer.networking.svrPackets;
using wServer.realm;

namespace wServer.logic.behaviors
{
    internal class PlaySound : Behavior
    {

        private readonly byte soundId;

        public PlaySound(int soundId = 0)
        {
            this.soundId = (byte)soundId;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            host.Owner?.BroadcastPacket(new PlaySoundPacket { OwnerId = host.Id, SoundId = soundId }, null);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
