using wServer.realm.entities;
using wServer.realm.worlds;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class EventSpotsCommand : Command
    {
        public EventSpotsCommand() : base("eventspots", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var oryx = (player.Owner as GameWorld)?.Overseer;
            if (oryx == null)
            {
                player.SendError("Only in a Realm.");
                return false;
            }
            string arg = (args ?? "").Trim().ToLowerInvariant();
            if (arg != "" && arg != "all")
            {
                player.SendError("Usage: /eventspots [all]");
                return false;
            }
            foreach (string line in oryx.SpotLines(arg == "all")) player.SendInfo(line);
            return true;
        }
    }
}
#endif
// Last modified by raymond at 11:41 AM EST December 8th, 2026
