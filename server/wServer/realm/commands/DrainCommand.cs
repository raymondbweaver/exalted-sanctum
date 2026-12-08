using System;
using wServer.realm.entities;

namespace wServer.realm.commands
{
    internal class DrainCommand : Command
    {
        public DrainCommand() : base("drain", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            args = (args ?? "").Trim();
            if (args.Equals("cancel", StringComparison.OrdinalIgnoreCase))
            {
                player.SendInfo(player.Manager.Drain.Cancel(player.Name));
                return true;
            }
            int seconds = WorldDrain.DefaultSeconds;
            if (args.Length > 0 && (!int.TryParse(args, out seconds) || seconds < 1 || seconds > 3600))
            {
                player.SendHelp("Usage: /drain [seconds, 1 to 3600, default " + WorldDrain.DefaultSeconds + "] or /drain cancel");
                return false;
            }
            player.SendInfo(player.Manager.Drain.Start(seconds, player.Name));
            return true;
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
