using wServer.realm.entities;

namespace wServer.realm.commands
{
    internal class QuestResetCommand : Command
    {
        public QuestResetCommand() : base("questreset", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            player.ResetDailyQuests(string.Equals((args ?? "").Trim(), "all", System.StringComparison.OrdinalIgnoreCase));
            return true;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
