using System;
using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.realm.commands
{
    internal class FightReturnCommand : Command
    {
        public FightReturnCommand() : base("fightreturn", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!(player.Owner is GameWorld) || (player.Owner as GameWorld).Overseer == null)
            {
                player.SendError("Only in a Realm.");
                return false;
            }
            string arg = (args ?? "").Trim();
            if (arg != "")
            {
                player.SendError("Usage: /fightreturn");
                return false;
            }
            player.SendInfo(RealmSetpieces.ReturnLine(player.Owner));
            return true;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
