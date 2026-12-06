using wServer.realm;

namespace wServer.logic.behaviors
{
    internal class SetStyle : Behavior
    {

        private readonly string style;

        public SetStyle(string style)
        {
            this.style = style;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            host.SetPresentationStyle(style, time);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
