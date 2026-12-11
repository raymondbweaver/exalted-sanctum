using System.Collections.Generic;
using wServer.realm.entities;

namespace wServer.realm.commands
{
    internal class EventCommand : Command
    {
        public const string NoEvents = "No dungeon has an event running.";

        public EventCommand() : base("event") { }

        internal static List<string> Running(RealmManager manager) { return new List<string>(); }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var running = Running(player.Manager);
            player.SendInfo(running.Count == 0 ? NoEvents : "Events running in: " + string.Join(", ", running));
            return true;
        }
    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
