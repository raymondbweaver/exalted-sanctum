using wServer.logic.transitions;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.logic.behaviors
{
    internal class IwStart : Behavior
    {
        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner as InnerWorkings;
            object speaker;
            if (w == null || !host.StateStorage.TryGetValue(ChatTransition.SpeakerKey, out speaker) || !(speaker is Player)) return;
            w.TryStart();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
