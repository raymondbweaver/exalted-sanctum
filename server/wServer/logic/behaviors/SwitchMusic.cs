using wServer.realm;

namespace wServer.logic.behaviors
{
    internal class SwitchMusic : CycleBehavior
    {

        private readonly string[] music;

        public SwitchMusic(params string[] music)
        {
            this.music = music;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = null;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (state != null) return;

            host.Owner.SwitchMusic(music);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
